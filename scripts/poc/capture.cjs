'use strict';

// PoC only: capture the locally running Razor home page without external requests.
const fs = require('node:fs/promises');
const path = require('node:path');
const { chromium } = require('playwright');

const origin = 'http://127.0.0.1:5250';
const output = path.resolve(process.env.POC_OUTPUT || 'poc-output');
const viewports = [
  { width: 320, height: 800 },
  { width: 390, height: 844 },
  { width: 575, height: 900 },
  { width: 576, height: 900 },
  { width: 768, height: 1024 },
  { width: 991, height: 900 },
  { width: 992, height: 900 },
  { width: 1440, height: 900 },
  { width: 1512, height: 982 },
];

async function capture(browser, viewport) {
  const context = await browser.newContext({
    viewport,
    deviceScaleFactor: 1,
    serviceWorkers: 'block',
    locale: 'ja-JP',
  });
  const result = {
    viewport,
    blockedExternalOrigins: [],
    localErrors: [],
    consoleErrors: [],
    pageErrors: [],
  };
  const blocked = new Set();
  try {
    // Registered before navigation; only loopback GET/HEAD may reach a server.
    await context.route('**/*', async (route) => {
      const request = route.request();
      const url = new URL(request.url());
      if (url.origin === origin && ['GET', 'HEAD'].includes(request.method())) {
        await route.continue();
      } else {
        if (url.origin !== origin) {
          blocked.add(url.origin);
          // Supply an empty local response: no request is sent to the destination.
          await route.fulfill({ status: 204, body: '' });
        } else {
          result.localErrors.push('Blocked non-read-only request: ' + request.method());
          await route.abort('blockedbyclient');
        }
      }
    });
    await context.routeWebSocket('**/*', (socket) => {
      socket.close();
      result.localErrors.push('Unexpected WebSocket blocked');
    });
    const page = await context.newPage();
    page.on('pageerror', error => result.pageErrors.push(error.message));
    page.on('console', message => {
      if (message.type() === 'error') {
        result.consoleErrors.push(message.text());
      }
    });
    page.on('response', response => {
      const url = new URL(response.url());
      if (url.origin === origin && response.status() >= 400) {
        result.localErrors.push(response.status() + ' ' + url.pathname);
      }
    });
    page.on('requestfailed', request => {
      const url = new URL(request.url());
      if (url.origin === origin) {
        result.localErrors.push(request.failure()?.errorText + ' ' + url.pathname);
      }
    });

    const response = await page.goto(origin + '/', { waitUntil: 'load', timeout: 30000 });
    if (!response || response.status() !== 200 || new URL(page.url()).origin !== origin) {
      throw new Error('Home page did not return a local HTTP 200');
    }
    await page.locator('.top-page').waitFor({ state: 'visible' });
    const initialHtml = await response.text();
    if (!response.headers()['x-robots-tag']?.includes('noindex') || !initialHtml.includes('noindex,nofollow,noarchive') || initialHtml.includes('rel="canonical"')) {
      throw new Error('PoC indexing protections missing');
    }
    if (initialHtml.includes('googletagmanager.com') || initialHtml.includes('feature-card__tracking-pixel')) {
      throw new Error('External tracking markup was emitted in Poc');
    }
    const illustrationSelectors = [
      ['img.top-hero__image', 1, [1586, 1020]],
      ['.top-worry-item__icon img', 4, [160, 156]],
      ['img.feature-card__image', 6, [240, 200]],
    ];
    if (await page.locator('.top-image-slot').count()) {
      throw new Error('Illustration placeholder still present');
    }
    for (const [selector, count, dimensions] of illustrationSelectors) {
      const items = page.locator(selector);
      if (await items.count() !== count) {
        throw new Error('Incorrect illustration count: ' + selector);
      }
      const images = await items.evaluateAll(async (nodes, dimensions) => {
        return Promise.all(nodes.map(async img => {
          img.loading = 'eager';
          await img.decode();
          return {
            valid: new URL(img.currentSrc || img.src, location.href).origin === location.origin &&
              img.naturalWidth === dimensions[0] && img.naturalHeight === dimensions[1] &&
              img.getAttribute('alt') !== null && img.offsetWidth > 0 && img.offsetHeight > 0,
            alt: img.getAttribute('alt'),
          };
        }));
      }, dimensions);
      if (images.some(img => !img.valid || (count === 1 ? !img.alt : img.alt !== ''))) {
        throw new Error('Invalid illustration source, dimensions, or alternative text: ' + selector);
      }
    }
    if (await page.locator('.feature-card h3:visible').count() !== 6 ||
        await page.locator('.feature-card__text:visible').count() !== 6 ||
        await page.locator('.top-worry-item__text:visible').count() !== 4) {
      throw new Error('Expected real HTML feature titles, descriptions and worry text');
    }
    result.originalIllustrationsAndNativeText = 'passed';
    const ids = await page.locator('#features .feature-card').evaluateAll(cards => cards.map(card => card.id));
    if (ids.join(',') !== 'life-plan,expense-check,housework,wedding,articles,fp-consultation') {
      throw new Error('Unexpected feature IDs or order: ' + ids.join(','));
    }
    for (const id of ['expense-check', 'housework', 'wedding']) {
      if (await page.locator('#' + id + ' a').count()) {
        throw new Error('Unreleased feature has an active link: ' + id);
      }
    }
    if (await page.locator('.app-footer__links > li').count() !== 6 ||
        await page.locator('.app-footer__links a').count() !== 3) {
      throw new Error('Footer feature availability differs from the dummy FP scenario');
    }
    const fpHref = await page.locator('#fp-consultation a').getAttribute('href');
    const fpRel = await page.locator('#fp-consultation a').getAttribute('rel');
    if (fpHref !== 'https://example.invalid/fp?ref=poc' ||
        !fpRel?.split(/\s+/).includes('noopener') ||
        await page.locator('#fp-consultation .feature-card__pr').count() !== 1) {
      throw new Error('Dummy FP link contract changed');
    }
    const nav = page.locator('#appHeaderMenu');
    const toggle = page.locator('.app-header__nav .navbar-toggler');
    const anchors = await nav.locator('a').evaluateAll(links => links.map(link => new URL(link.href).hash));
    if (!anchors.includes('#features') || !anchors.includes('#fp-consultation')) {
      throw new Error('Internal feature navigation missing');
    }
    if (viewport.width < 992) {
      await nav.waitFor({ state: 'hidden', timeout: 5000 });
      await toggle.click();
      // Bootstrap ignores a second toggle while the opening transition is active.
      await page.locator('#appHeaderMenu.collapse.show').waitFor({ state: 'visible', timeout: 5000 });
      if (await toggle.getAttribute('aria-expanded') !== 'true' ||
          !(await nav.locator('[data-cta-position="header"]').isVisible())) {
        throw new Error('Mobile menu did not expose CTA and expanded state');
      }
      await toggle.click();
      await nav.waitFor({ state: 'hidden', timeout: 5000 });
    } else if (!(await nav.isVisible()) || await toggle.isVisible()) {
      throw new Error('Desktop navigation is not visible');
    }
    const headings = await page.locator('.top-page > section').evaluateAll(sections =>
      sections.map(section => section.getAttribute('aria-labelledby')));
    if (headings.join(',') !== 'hero-heading,about-heading,worries-heading,features-heading,trust-heading,voice-heading,faq-heading,bottom-cta-heading') {
      throw new Error('Unexpected section order: ' + headings.join(','));
    }
    const columns = await page.locator('.top-features__grid').evaluate(grid =>
      getComputedStyle(grid).gridTemplateColumns.split(' ').length);
    const expectedColumns = viewport.width >= 992 ? 3 : viewport.width >= 576 ? 2 : 1;
    if (columns !== expectedColumns) {
      throw new Error('Unexpected feature columns: ' + columns);
    }
    const ctas = await page.locator('[data-cta-position]').evaluateAll(links =>
      links.map(link => ({ position: link.dataset.ctaPosition, href: link.getAttribute('href') })));
    const hero = ctas.find(cta => cta.position === 'hero');
    if (!hero?.href || ['header', 'feature', 'bottom'].some(position =>
        !ctas.some(cta => cta.position === position && cta.href === hero.href))) {
      throw new Error('Life plan CTA routes differ');
    }
    const faq = page.locator('.top-faq__item');
    const opened = page.locator('.top-faq__item[open]');
    if (await faq.count() !== 5 || await opened.count() !== 0) {
      throw new Error('FAQ initial state or number changed');
    }
    await faq.nth(0).locator('summary').click();
    await faq.nth(1).locator('summary').press('Enter');
    if (await opened.count() !== 2 || !(await faq.nth(0).locator('.top-faq__answer').isVisible())) {
      throw new Error('FAQ did not independently expand via mouse and keyboard');
    }
    if ([390, 1440, 1512].includes(viewport.width)) {
      await page.locator('.top-faq').screenshot({
        path: path.join(output, 'faq-expanded-' + viewport.width + 'px.png'),
        animations: 'disabled',
      });
    }
    await faq.nth(0).locator('summary').click();
    await faq.nth(1).locator('summary').press('Space');
    if (await opened.count() !== 0) {
      throw new Error('FAQ did not collapse via mouse and keyboard');
    }
    await page.evaluate(() => document.activeElement?.blur());
    result.sectionLayoutAndFaq = 'passed';
    result.featureColumns = columns;
    result.navigationAndTracking = 'passed';
    await page.evaluate(async () => {
      await document.fonts.ready;
      // Bring lazy images into view before capturing the full page.
      const step = Math.max(1, window.innerHeight);
      for (let y = 0; y < document.documentElement.scrollHeight; y += step) {
        window.scrollTo(0, y);
        await new Promise(resolve => setTimeout(resolve, 60));
      }
      window.scrollTo(0, 0);
      const localImages = [...document.images].filter(img =>
        new URL(img.currentSrc || img.src, location.href).origin === location.origin);
      await Promise.allSettled(localImages.map(img => img.decode()));
    });
    const metrics = await page.evaluate(() => ({
      clientWidth: document.documentElement.clientWidth,
      scrollWidth: document.documentElement.scrollWidth,
      localImageFailures: [...document.images]
        .filter(img => new URL(img.currentSrc || img.src, location.href).origin === location.origin)
        .filter(img => !img.complete || img.naturalWidth === 0)
        .map(img => new URL(img.currentSrc || img.src).pathname),
    }));
    Object.assign(result, metrics);
    result.horizontalOverflow = metrics.scrollWidth > metrics.clientWidth + 1;
    const filename = 'home-' + viewport.width + 'px.png';
    await page.screenshot({ path: path.join(output, filename), fullPage: true, animations: 'disabled' });
    result.screenshot = filename;
  } catch (error) {
    result.captureError = error.message;
  } finally {
    result.blockedExternalOrigins = [...blocked].sort();
    await context.close();
  }
  return result;
}

async function main() {
  await fs.mkdir(output, { recursive: true });
  const browser = await chromium.launch();
  const results = [];
  try {
    for (const viewport of viewports) {
      results.push(await capture(browser, viewport));
    }
  } finally {
    await browser.close();
  }

  await fs.writeFile(path.join(output, 'report.json'), JSON.stringify({
    commit: process.env.GITHUB_SHA || 'local',
    note: 'Chromium viewport simulation only; external requests intercepted, no real phone or release acceptance test.',
    results,
  }, null, 2) + '\n');
  console.log(JSON.stringify(results, null, 2));
  if (results.some(r => r.captureError || r.localErrors.length ||
      r.pageErrors.length || r.consoleErrors.length || r.localImageFailures?.length ||
      r.blockedExternalOrigins.length || r.horizontalOverflow)) {
    process.exitCode = 1;
  }
  // This only checks the technical PoC top page; not design fidelity or full release acceptance.
}

main().catch(error => {
  console.error(error);
  process.exitCode = 1;
});

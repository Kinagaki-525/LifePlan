# トップページ改修 詳細設計書

- 状態: v0.2（詳細設計、独立レビュー・再レビュー完了、実装前）
- 正本: [要件定義書 v0.4](feature-spec.md)、[基本設計 v0.2.1](implementation-plan.md)、[未確定事項](open-issues.md)
- 検証: [詳細テスト計画](verification-plan.md)
- ベース: develop `803288568591d4b4bb9f1901b8c0bf87291e19f1`（確認時点で変更なし）。設計文書ブランチ `docs/top-page-requirements`。
- Figma: [TOP_PC_ver.2](https://www.figma.com/design/uULQ3UvpBi1o2x5EIQYiXT/LifePlanApp_UI?node-id=103-819)
- 目的: 実装担当者が責務、画面部品、条件分岐、CSS、テスト、変更順を迷わず追える粒度にする。仕様の追加・変更を独断で確定しない。

## 1. 差分と変更単位

| 単位 | 変更するもの | 引き続き維持するもの |
| --- | --- | --- |
| A | site.css の操作・文字用トークン、共通操作部品、各ページの色の参照、共通ガイドライン（色確定後） | ブランド色、本文・計算値・記事API・フォーム・表/グラフ構造、iOSの16px対策 |
| B1 | AffiliateLinkViewModelFactory の設定URL/rel検証と既存AffiliateLinkServiceの設定バインド例外の局所対策、計測許可の表示用VMとFactory、Program.csと設定 | IAffiliateLinkService、広告事業者の正規URL全体と既定rel、PR、外部リンク契約 |
| B2 | 6機能の共通VM/Factory、HomeControllerとHomeIndexVM、共通ナビ・FooterFeatures、アンカー | MVCルート、既存SEOの形式、トップ以外のヘッダーCTA非表示条件、記事のactive判定 |
| C | Home/Index、3つのPartial、Figma画像、home.css、FAQ/ABOUT/FEATURE/VOICE/下部CTA | 説明とセクション順、Figmaの主要視覚意図、既存機能の公開状態 |
| D | 追加単体テスト、画面・回帰・性能検証、PRレビュー記録 | 既存のCI/CD、新規ステージング・DB・APIなし。本番反映は別承認 |

本文・見た目に関わる確定待ち事項は7章で管理する。未確認の実績、感想、無料範囲を仮の本番表示データとして入れない。

## 2. 画面用データ・処理の詳細

### 2.1 型・責務一覧

| パス（LifePlan/配下） | 型・メソッド | 責務・変更 |
| --- | --- | --- |
| ViewModels/Shared/SiteFeatureViewModel.cs | sealed class SiteFeatureViewModel | カードとフッター共通の1機能の表示データ |
| Application/Factories/SiteFeatureViewModelFactory.cs | static class、Create(bool fpLinkAvailable): IReadOnlyList&lt;SiteFeatureViewModel&gt; | 6件を固定順で生成。表示データのみ。I/Oなし |
| ViewModels/Home/HomeIndexViewModel.cs | Features: IReadOnlyList&lt;SiteFeatureViewModel&gt; { get; init; } | 既存FpConsultationLinkを保持し、Featuresを追加 |
| Controllers/HomeController.cs | Index(): IActionResult | 既存サービスで1回FPリンク取得→同じ結果でFeatures生成→View |
| ViewComponents/FooterFeaturesViewComponent.cs | FooterFeaturesViewComponent : ViewComponent、Invoke(): IViewComponentResult | コンストラクターでIAffiliateLinkServiceを受け、FP有無と共通FactoryでフッターのVMを生成 |
| Application/Factories/AffiliateLinkViewModelFactory.cs | Create(AffiliateLinkOptions): AffiliateLinkViewModel? | 既存の広告設定の安全性・既定値補完。公開シグネチャは不変 |
| Application/Services/AffiliateLinkService.cs | GetFpConsultationLink(): AffiliateLinkViewModel? | IOptions.Valueの取得時のバインド失敗を限定的に処理。既存interfaceとコンストラクターの契約は維持。FP以外のページに失敗を波及させない |
| ViewModels/Shared/ExternalTrackingViewModel.cs | sealed class ExternalTrackingViewModel、IsEnabled: bool { get; init; } | LayoutとトップのPartialに渡す共通表示フラグ |
| Application/Factories/ExternalTrackingViewModelFactory.cs | static Create(bool isProduction, string? configuredEnabled): ExternalTrackingViewModel | 環境と生の設定値から許可フラグを純粋に生成 |
| Program.cs | DI登録 | 起動時に上のFactoryで生成した変更不能な表示VMをSingletonとして登録。Viewから設定を直接参照させない |

基本設計で仮称とした ExternalTrackingPolicy は、ホスト依存をApplicationに持ち込まず、実際は表示用VM＋純粋Factoryに具体化する。独立サービスの追加ではないためService interfaceを新設しない。設定反映は再起動時に評価される。Controllers/ViewComponentsは既存IAffiliateLinkServiceを利用し、Infrastructureを直接参照しない。Factoryで扱うURL検証は公開設定を既存表示VMへ変換する際の安全側の形式確認であり、FormのValidator・Domainの業務判断を移さない。

### 2.2 SiteFeatureViewModelの契約

| プロパティ | 型 | 制約 |
| --- | --- | --- |
| Id | string | 6つの固定ID。ページ内カードに一意のidとして使用する |
| Title | string | 現行の公開機能名。Figmaの「シュミレーション」は「シミュレーション」に訂正 |
| Description | string | Figmaの機能説明。公開状態や無料表記との矛盾は7章 |
| ImagePath | string | ~/images/home/ 配下の確定アセット（外部URL不可） |
| Controller | string? | 利用可能な内部ナビのController名 |
| Action | string? | 利用可能な内部ナビのAction名 |
| Fragment | string? | FP案内のときのみ fp-consultation（#なし） |
| IsAvailable | bool | 利用可能か。非公開3件はfalse、FPのみ既存リンク有無から判定 |

全プロパティはget/initまたは変更不能な同等表現。Factoryは毎回独立した読み取り専用の6件を返し、可変なstatic配列を共有しない。HomeIndexViewModel.Featuresの初期値はArray.Empty（既存インスタンス生成の互換性のため）。フロント側で公開状態の推測・設定参照をしない。

| 順 | ID | タイトル | 説明（Figma準拠、確定前の文言は7章） | 画像（例） | 内部Controller/Action/Fragment | 状態 |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | life-plan | ライフプランシミュレーション | 収入・支出・イベントを入力して将来を可視化 | feature-life-plan.svg | LifePlan / Index / null | true |
| 2 | expense-check | 毎月の支出チェック | 毎月の収支を記録してムダを見つけよう | feature-expense.svg | null / null / null | false |
| 3 | housework | 家事分担管理シート | 家事の負担をふたりで公平に管理 | feature-housework.svg | null / null / null | false |
| 4 | wedding | 結婚式準備リスト | 式場選びから当日までを漏れなく管理 | feature-wedding.svg | null / null / null | false |
| 5 | articles | お役立ち記事 | お金の知識をわかりやすく解説 | feature-articles.svg | Articles / Index / null | true |
| 6 | fp-consultation | FP相談 | お金のプロに無料で相談できる（無料範囲は確認待ち） | feature-fp.svg | 利用可: Home / Index / fp-consultation、不可: 全null | fpLinkAvailable |

表のController/Action/Fragmentは内部ナビ専用。FPカードの外部広告href・rel・ピクセル・PRは従来どおりHomeIndexViewModel.FpConsultationLinkから取得し、この共通VMへ複製しない。準備中のカードのFigma本文は提供予定機能の説明として使い、必ず準備中状態と併記する。

### 2.3 データの流れ・呼び出し契約

```text
GET Home/Index
  HomeController
    IAffiliateLinkService.GetFpConsultationLink()  // 1回取得
      AffiliateLinkViewModelFactory.Create(options.FpConsultation)
    SiteFeatureViewModelFactory.Create(fpLink != null)
    HomeIndexViewModel { FpConsultationLink = fpLink, Features = features }
    Index.cshtml → _FeatureCards.cshtml (HomeIndexViewModel)

共通 _Layout.cshtml（すべての通常HTML画面）
  FooterFeaturesViewComponent.Invoke()
    IAffiliateLinkService.GetFpConsultationLink()
    SiteFeatureViewModelFactory.Create(fpLink != null)
    Components/FooterFeatures/Default.cshtml (IReadOnlyList<SiteFeatureViewModel>)
```

Homeでカード/フッターの取得が2回になるが、現行ServiceはIOptionsから設定を読むだけ（広告先・APIへ通信なし）。同じDIスコープ・既存設定を利用する。誤った一時データや広告値をキャッシュしない。エラー画面も含む共通Layoutで動くよう、null/不正なURLは例外でなく利用不可として扱う。FP非利用時も6カード/6項目の表示を維持し、FPだけ準備中、他の5件の状態、告知、法的リンクを維持する。

**設定バインド例外の波及防止:** 現行AffiliateLinkServiceのコンストラクターはIOptions.Valueを直ちに取得している。AffiliateLinkOptions.IsSponsoredはbool?のため例えば不正な文字列を設定すると、Factoryに入る前にOptionsのバインドが失敗し得る。フッターからの解決を追加すると既存のシミュレーター、記事、問い合わせ、エラー画面にも波及する。既存ServiceのコンストラクターではIOptionsオブジェクトだけを保持し、GetFpConsultationLink内で.Valueを取り出す処理だけをtry/catchする。設定の型変換等によるInvalidOperationException（OptionsValidationExceptionが発生する場合も同様）を安全側のnullに変換し、FpConsultation設定そのものがnullでもnullを返す。Factoryを呼び出す処理・他機能の例外を一括して握り潰さない。設定値やURL、バインド例外オブジェクト全体をログへ出力しない。必要な診断は値を含まない定型情報に限定。現在のService interface、Options型、正常時のFactory委譲・戻り値を維持する。UT-ASとUI-06/REG-05で検証する。

### 2.4 広告リンク形式検証とrel

`AffiliateLinkViewModelFactory.Create` の内部処理（擬似コード、既存の型・プロパティ名を維持）:

```text
url = TryGetWellFormedHttpsUrl(link.Url)
if url is null: return null
pixel = TryGetWellFormedHttpsUrl(link.TrackingPixelUrl)
rel = NormalizeRel(link.Rel)
return AffiliateLinkViewModel { Url=url, TrackingPixelUrl=pixel,
                               Rel=rel, IsSponsored=link.IsSponsored ?? true }
```

TryGetWellFormedHttpsUrl(string? raw): string?
1. null/空白→null。Trimした候補を保持する。
2. 生の内部空白・制御文字・バックスラッシュを拒否。Uri.TryCreate(candidate, UriKind.Absolute, out uri)が成功し、SchemeがHTTPS（大文字小文字無視）、Hostが空でなく有効、UserInfoが空、IsWellFormedOriginalString()が真であること。不正なパーセントエスケープ等を拒否する。
3. 条件を満たす場合、Uriの再構成文字列ではなくTrimした元のURLを返す。正規エンコード・クエリの順序・広告のパラメーターを保持。DNS/HTTP到達性チェックは行わない。無効値をログへ出さない。

NormalizeRel(string? raw): string
- null/空白は既定 `sponsored nofollow noopener noreferrer`。
- 設定がある場合はHTMLの空白で分割、大文字小文字を無視してopenerを除去、noopenerを必須にする。既存の広告関連トークン（sponsored/nofollow/noreferrer等）を削除せず、重複を取り除いて空白区切りで返す。明示値の安全補正による事業者互換性はOI-11に従い公開前に確認する。対象の既存VMプロパティは変更しない。

| URL | Pixel URL | IsSponsored | カード | PR | Pixel | フッター |
| --- | --- | --- | --- | --- | --- | --- |
| 有効 | 有効 | true/未設定 | 外部リンク（別タブ、rel） | 表示 | 計測許可時だけ1回 | アンカーリンク |
| 有効 | 有効 | false | 同上 | なし | 計測許可時だけ1回 | アンカーリンク |
| 有効 | 空/無効 | true/false/未設定 | 同上 | 設定に従う | 0回 | アンカーリンク |
| 空/無効 | 任意 | 任意 | Coming Soon...（準備中、非リンク） | なし | 0回 | 準備中・非リンク |

### 2.5 外部計測の許可と環境設定

```text
isEnabled = isProduction && bool.TryParse(configuredEnabled, out enabled) && enabled
```

- Program.csで `ExternalTrackingViewModelFactory.Create(builder.Environment.IsProduction(), builder.Configuration["Tracking:Enabled"])` の結果をAddSingletonで登録。Layoutと_FeatureCardsに同一表示VMを@injectする。型の名前空間はLifePlan.ViewModels.Shared、FactoryはLifePlan.Application.Factories（using追加）。
- appsettings.json の追加設定 `"Tracking": { "Enabled": false }`。DevelopmentではAffiliateLinks:FpConsultationのUrl、TrackingPixelUrlの既定を空にする（既存の発行済み本番URLは変更しない）。secretや環境変数で上書きされるため検証時は明示したダミー設定を使う。
- 本番Azure Web Appにのみ `Tracking__Enabled=true` を権限者が設定し、Production環境名と有効なFP設定を確認。これら未確認のままmasterへマージしない（OI-11/12）。今回Azure設定の操作はしない。フラグが無効でも有効な広告リンク・PRの表示は維持し、自動送信されるタグ/ピクセルだけ抑止する。

| 項目 | 許可false | 許可true（Productionかつ明示trueのみ） |
| --- | --- | --- |
| LayoutのGTM script | 初期HTMLも実行時追加DOMもなし | 初期HTMLに既存IDを使うインラインローダー1個、JS有効時の動的読込処理を維持 |
| LayoutのGTM noscript | HTML/JS無効時DOMともなし | 初期HTMLに既存noscriptマークアップ1個、JS無効時にiframe1個 |
| FPピクセル | DOMなし | 有効な広告・有効なピクセル時、トップに1個 |
| カード/フッターの可用性 | FP VMから判定 | 同じ |
| CTA位置属性 | 出力 | 同じ（タグを新規送信しない） |

現行_Layout.cshtmlではGTMコメントとscriptの間に `@await RenderSectionAsync("Styles", required: false)` がある。計測許可のifはインラインローダーとbodyのGTM noscriptだけをそれぞれ囲い、RenderSectionAsync("Styles")は必ず条件外・既存のhead内で1回実行する。Scriptsセクション、importmap、Bootstrap/site.css、LifePlan.styles.css、ページ固有CSS、既存script/メタを計測フラグで抑止しない。計測無効・有効の双方で非計測用HTML/CSSの契約が同じであることをUI-08/09で確認する。

## 3. Razorの画面詳細

### 3.1 ページの構造

```text
Views/Shared/_Layout.cshtml
  header.app-header (共通)
  div.app-shell > main
    Views/Home/Index.cshtml
      p.top-affiliate-notice
      section.top-hero
      section.top-about
      section.top-worries
      partial _FeatureCards
        section#features.top-features
          ul.top-features__grid → li > article#各ID.feature-card
      partial _TrustSections
        section.top-trust (FEATURE)
        section.top-voice (VOICE)
      partial _Faq
        section.top-faq → 5 × details > summary + answer
      section.top-bottom-cta
  footer.app-footer
    Component.InvokeAsync("FooterFeatures")
    既存の法的リンク
```

Indexの@model HomeIndexViewModel、ViewData/JSON-LD、Styles@sectionは現行と同様。_FeatureCardsは同VMを明示してpartial tag helperで呼ぶ。_TrustSectionsと_Faqは静的な承認済み内容のため、単独でデータ取得しない。実装時に内容が少なければIndex内に置くことも許容する。_ViewImports.cshtmlへの追加は望ましい範囲に限定し、共有VMの@modelは完全修飾名または既存規約に合わせたusing、@injectも同様。

| セクション | 見出し/ID・内容 | 実装 |
| --- | --- | --- |
| 広告告知 | 既存アフィリエイト利用告知 | 常時HTMLテキスト表示、右寄せ、スマホで折り返し |
| Hero | h1 ふたりの未来を、お金の不安なく歩もう。 | テキスト、装飾区切り、Figmaのリード「婚約～子育てまでのお金を 一緒に考えるアプリ」、無料開始リンク、Hero画像。CTA先行のDOM順。brはPCの自然な改行の補助、狭幅は折返し可 |
| ABOUT | h2#about-heading ふたりの家計とは？、ラベルABOUT | Figmaの説明パネル（2段落）と2つのメリット枠。無料/最短5分はOI-04承認後のみ |
| お悩み | h2#worries-heading こんなお悩みありませんか？ | ul/liで4件、結婚式・子ども・夫婦のお金・老後、各イラスト＋テキスト。既存相当の文言 |
| 機能一覧 | section#features、h2#features-heading 本アプリでできること | 6件を順にforeach。article id=feature.Id。画像、h3、説明、CTAか状態、FP PR |
| FEATURE | h2#trust-heading 3つのこだわり、ラベルFEATURE | 3枠（FP資格者監修・夫婦が作成・アンケート）のデザイン。承認済み事実のみ、未確認の内容は公開せず要望元と決める |
| VOICE | h2#voice-heading 使ってみた感想、ラベルVOICE | 導入文、3カード想定。承認済みの感想/属性/掲載許諾、評価・タグは実データと許諾がある場合だけ。ダミー氏名、星、仮レビューを入れない |
| FAQ | h2#faq-heading よくある質問、ラベルFAQ | 元の5質問と承認済み回答をHTMLにし、details 5個 |
| 下部CTA | h2#bottom-cta-heading まずは無料で、ふたりのライフプランを作ってみよう | 補足文（登録不要・5分等、承認後）、ライフプラン開始リンク |

各sectionは必要なaria-labelledbyで関連付け、主要h1は1件。ABOUT/FEATURE/VOICE/FAQ等の英字ラベルはFigmaの視覚要素としてheading直前に表示し、同じ意味を繰り返す場合はaria-hiddenにできる。ロゴ・画像以外の重要情報はHTMLテキスト、ページの表示を画像に置き換えない。

### 3.2 ヘッダー/フッター/CTAのDOM契約

| 要素 | DOM/ルート | 識別・状態 |
| --- | --- | --- |
| ヘッダー | .navbar.navbar-expand-lg、ボタン.navbar-toggler + .navbar-collapse.collapse#appHeaderMenu | aria-controls="appHeaderMenu"、data-bs-target="#appHeaderMenu"、data-bs-toggle="collapse"、aria-expanded="false"（Bootstrap管理）、aria-label="メニュー" |
| ヘッダーロゴ | a app-brand、Home/Index | 既存ロゴ・ブランド文言 |
| 機能一覧 | a、Home/Index、asp-fragment="features" | トップ外からも /#features。固定ヘッダー新設なし |
| 記事 | a、Articles/Index | 現行isArticlesPageによるactive/aria-current="page"を維持（選択状態を色だけで示さない） |
| FP相談 | a、Home/Index、asp-fragment="fp-consultation" | FP有無にかかわらず案内へ遷移。広告クリック扱いにしない |
| ヘッダーCTA | a、LifePlan/Index | isTopPageのみ、data-cta-position="header" |
| Hero CTA | a、LifePlan/Index | data-cta-position="hero"、既存の明確なaria-label |
| 機能カードの開始CTA | a、LifePlan/Index | data-cta-position="feature"、aria-labelは機能名を含める |
| 下部CTA | a、LifePlan/Index | data-cta-position="bottom" |
| フッター | ul.app-footer__links、li×6。利用可の場合のみTag Helperで動的なasp-controller/action/fragment | LifePlanへのリンクのみdata-cta-position="footer"、FP内部アンカーには付与しない。未公開はspan（準備中） |
| 法的リンク | Home/Privacy、Contact/Index | 既存の著作権表示・リンクのURL/文言を維持 |

FooterFeatures/Default.cshtmlは `@model IReadOnlyList<LifePlan.ViewModels.Shared.SiteFeatureViewModel>`。IsAvailable=falseならa/href、role=button、tabindexを生成せず、spanでタイトル＋「（準備中）」を表示する。IsAvailable=trueのときはController/Actionが必ず非null。Tag Helperで内部リンクを作成する（Fragment=null時はフラグメントなし）。機能カードのFP分岐はIDと既存FP VMを確認し、利用可の場合のみ外部href/target="_blank"/rel、PR、条件付きpixelを出力。カードは見かけ上の無効ボタンを操作可能にしない。Coming Soon...の視覚文言を維持する場合も、一般のspanのaria-labelだけに頼らず「準備中」を表示または適切なvisually-hiddenテキストで伝える。pixelは既存class、alt=""、1×1。広告計測なのでloading="lazy"等は付けず、許可false時はimgタグ自体を出さない。

スマホでヘッダーメニューを閉じた時はリンク・CTAがフォーカス順に入らないこと。JS無効時は `<noscript>` 内のスタイルで狭幅でも #appHeaderMenu を表示し、機能しないトグルは非表示にする。トグルの表示/非表示の二重実装を避ける。Bootstrapのbundleは既存のまま、追加JSなし。575.98px以下の既存CTA display:noneを除去。B2で旧画面にもsection#features/FPカード#fp-consultationを付与し、Cで同IDを維持する。

### 3.3 FAQの詳細

- 5問の質問はFigmaと要件5.3を基準に固定順。初期は全て閉、同時に複数開ける。detailsにnameを指定した排他的開閉やopen初期属性は不要。
- summaryは「Q」の装飾バッジ（aria-hidden）、質問、展開記号（aria-hidden）を含む。標準summaryのmarkerを非表示にする場合は+ / −をCSSで表示し、details[open]で切替。独自のrole/aria-expandedやハンドラーは付けない。summary全体がタップ対象、フォーカス可視、長い文は折返し可能。
- 回答はp（必要なら複数段落）で実HTML。FAQPage/Review等の構造化データは追加しない。

| 順 | 質問（Figma） | 確定条件/回答の範囲 |
| --- | --- | --- |
| 1 | 無料で使えますか？ | 無料利用可能な公開ライフプランを説明。支出チェックを利用可能と書かない（OI-04/06） |
| 2 | 結婚前でも使えますか？ | 婚約・同棲中の利用対象、ライフプラン内の結婚式費用入力を明示、専用ツールと誤認させない |
| 3 | ライフプランシミュレーションとは何ですか？ | 収入支出・ライフイベント等の将来試算、結果は保証ではなく話し合いの参考 |
| 4 | 将来のお金が不安な場合、何から始めればよいですか？ | ライフプランを概算から作る導線 |
| 5 | スマートフォンでも使えますか？ | 実際のPC/タブレット/スマホ対応範囲 |

文章の最終コピーは要望元の確認後に実装する（OI-06）。閉状態でもFAQ本文はサーバーのHTMLに含まれ、JavaScriptなしで利用できること。

## 4. CSS・レスポンシブ実装詳細

### 4.1 site.css（共通）

以下の色は基本設計の候補を具体的に割り当てた実装案。最終確定は要望元との確認・実際の背景と状態の比の検証後。ブランド色を機械的に全置換しない。

| CSS変数 | 変更前 → 実装案 | 適用 |
| --- | --- | --- |
| --ui-color-primary | #4CAF7D → 不変 | ブランドロゴ、装飾、罫線、淡緑背景の基調 |
| --ui-color-primary-dark | #3E9869 → 原則維持 | 既存の装飾用途のみ。操作/文字への残存参照を用途で見直す |
| --ui-color-primary-action | 追加 #2F7D52 | 背景が緑の主要アクションと白/クリーム文字の組合せ、白文字を持つラベル |
| --ui-color-primary-action-hover | 追加 #256B44 | 主操作hover/focus |
| --ui-color-primary-text | 追加 #256B44 | 白/クリーム/淡緑面上の緑の文字、リンク、選択状態 |
| --ui-color-muted | #888888 → #626262 | 補足文字、準備中、PR、広告告知。#E0E0E0上4.62:1の計算例 |
| --ui-color-accent | #FF7D6B → 不変 | 装飾 |
| --ui-color-accent-text | 追加 #A43A2F | 参考情報等のアクセント文字 |
| --ui-color-focus | #258CFB → #1565C0 候補 | 既存の白＋青リング。影のクリップ・背景で視認性を確認 |

共通部品の割当:
- .app-button--primary: action背景、既存クリーム文字。:hover/:focusにaction-hover、:focus-visibleで明瞭なリング。無効状態は従来動作を維持。
- .app-button--outline: actionの境界、primary-textの文字、背景クリーム。hover/focusの前景/背景比を確認。
- .app-header__links .nav-link:hover/:focus/.active: primary-text、activeに下線等の非色のみの手掛かり。スマホ開メニューのリンク/切替ボタンは目安44 CSS px、CTAは既存48px以上。
- .app-header__container のブランドとボタンを狭幅で折り返し可能にし、メニュー閉状態をCSSで無理にdisplay:flexにしない。展開/縮小アニメーション中にpaddingを直接collapse要素へ付与せず、子の余白で調整。
- .app-footer: 背景#E0E0E0、補足/リンクはmutedまたはprimary-text、hover/focusは文字の識別が可能。PCのみデザインの320px程度をmin-heightの参考にし、全画面共通側で管理。モバイルは高さautoとする。
- 明示focus-visibleを共有ボタン・リンク・トグル・summary・既存タブ/操作に適切に適用。フォームの既存16px対策やキャッシュフロー表のフォーカス処理を上書きしない。必要な操作境界は背景と識別できるように測定（3:1目安）。
- rootのフォントサイズ、既存フォーム用・チャート用・表固定用トークンは不変。共通ドキュメントのトークン例は実際の色確定後に更新。これは今回の共通UI統一に限定し、デザインシステム再構築は行わない。

### 4.2 各ページの対象セレクタ

既存ファイルを確認済み。置換はセレクタ単位。候補色の比は基本設計4.1。実装前に全参照を検索し、下表にない利用箇所を理由なく変更しない。

| ファイル | 対象セレクタ | 変更 |
| --- | --- | --- |
| articles.css | .article-category-filter__item hover/focus/--active、a.article-label hover/focus、.article-pagination__item hover/focus/--active | action背景＋既存白文字、hover/focusと現在位置の識別 |
| articles.css | .article-label、.article-sidebar-cta__button、.article-sidebar-categories__item / .article-recent-list__item hover/focus、.article-breadcrumb__link、.article-detail__back、.article-detail-points__title、.article-detail__body a | 文字をprimary-text、リンク識別とフォーカス。装飾線はprimary維持 |
| articles.css | .article-sidebar-cta、.article-detail__body a.btn-primary とhover/focus | action/action-hover背景、白文字、CTA構造・内部URLは変更なし |
| life-plan.css | .life-plan-tabs__item[aria-selected="true"]、.life-plan-input-card__label、.life-plan-result-frame__label、.life-plan-reference__title、.life-plan-assumptions__label | action背景＋白文字。readonlyタブの既存上書き、サイズ、切替は維持 |
| life-plan.css | .life-plan-control:focus、.life-plan-reference__trigger、.life-plan-alert--success | focusの境界/リング、accent-text、成功文のprimary-text。カード枠とグラフ系列色は変更なし |
| contact.css | .form-control::placeholder / :focus、.form-check label a、.form-check input[type="checkbox"] | muted、focus、primary-text、accent-colorはaction候補。入力・エラー・POSTを維持。関連セレクタのスコープを確認 |
| privacy.css | .privacy-wrap a とhover/focus | primary-text、リンク識別、文書内容不変 |
| _Layout.cshtml.css | .btn-primary等のCSS isolation由来 | 適用される対象が今回の共通UIと競合した場合のみ解消。テンプレート掃除を目的に変更しない |

補足文字は既存muted参照を活用し、実背景で4.5:1を確認する。選択中タブ/カテゴリ・リンク状態は色だけで伝えない（既存ARIAの正しさ、下線/枠/文字の強調）。フォームのvalidation用の危険色・入力契約・グラフの系列色を新しいトークンへ一括置換しない。

### 4.3 home.css（ページ固有）

現行topページ幅1512px、内側1200pxを使用している。Figmaは機能カード380×240px、3列の横幅合計1280px、FAQ幅1200px、ABOUT約1300px、Hero挿絵793×529pxである。固定高さ・固定座標は採らない。次は既存幅/余白トークンを使った初期値であり、Figma比較で軽微な調整を許容する。

| 対象/BEM | PC 992px以上 | 576–991px | 320–575px |
| --- | --- | --- | --- |
| .top-page / 各__inner | max-width wide1512、内側top幅の候補1280（現行1200からトップ用途のみ変更。FAQはpage幅1200）、内側左右padding | 幅100%、左右余白16–24px | 左右16–24px、min-width:0 |
| .top-hero__inner、__content、__image | wide幅内grid minmax(0,1fr) minmax(0,1.1fr)、左中央、右画像。タイトル48px/1.5。自然な高さ | 1列、タイトル28px、説明とCTA→画像 | 同左、画像最大親幅 |
| .top-hero__divider / __cta | 区切り130×4px候補。CTA幅240px/min-height56px | max-width:100%、CTA幅240px/min-height56px | 文言が長い場合高さ伸長 |
| .top-about__panel、__benefits | 緑約20%淡色パネル、テキスト＋2枠。テキスト主領域、枠各約200px（余裕がない992px付近は折り返し） | 先に説明、メリット枠2列が収まれば2列 | 説明と枠を縦積み |
| .top-worries__grid / .top-worry-item | 2列、横gap約64px・縦24px、アイコン約80×80pxとクリーム色文言帯。アイコン/文言は自然フローで重なりを表現 | 1列 | 1列、テキストが折返し。固定高さ禁止 |
| .top-features__grid / .feature-card | 3列、gap約32–70pxを幅に応じて調整、min-height240px参考（伸長可） | 原則2列（幅・文字拡大で収まらなければ1列） | 1列 |
| .feature-card__image / __title / __button / __coming / __pr | 画像枠120×120px程度、タイトル20px、説明14px以上、CTA/状態は幅140–160px・min-height48px。PRは同カード内の末尾右寄せ等、文言に重ならない | 同一構造、ボタンの折返し可 | 同左、固定高なし |
| .top-trust__grid / .top-voice__grid | 3列、カードのmin-heightは必要な場合のみ。VOICE Figma350×300px参考 | 1列を基本 | 1列 |
| .top-faq__list / .top-faq__item / .top-faq__question / .top-faq__answer | 1200px幅、質問行は余白を含むmin-heightを設定、回答の高さauto | 幅100% | Qバッジ・質問・+/-のflex/grid、質問min-width:0、44px以上の操作領域 |
| .top-bottom-cta | 中央揃え、Heroと同CTA幅/高さ | 同左 | 補足文も折返し |
| セクションタイトル | 既存32px（左寄せタイプABOUT/FEATURE/VOICE/FAQと中央タイプ悩み/機能） | 24px | 24px |

- top固有トークンの変更候補: --ui-top-content-width=1280px（他画面が参照していないことを確認）、--ui-top-divider-width=130px、--ui-top-divider-height=4px。Hero/下部CTA共通の幅240pxとmin-height56pxはtop固有用途として必要なら定義。既存の--ui-top-cta-width=160pxは機能カード用に残す。既存の--ui-top-font-size-*、--ui-space-*、--ui-radius-sm、--ui-shadow-smを優先。Figmaの背景帯と大きな間隔は共通スペーススケールで近づける（自然な高さ、過度の空白は避ける）。
- 新規classはすべてtop/feature-card BEM配下。home.cssの共通.app-footer上書きをsite.cssへ集約する。グローバルなh1、img、button等は上書きしない。
- 機能カードは同じ列でCTA下端を揃えるためgrid/flexの残り空間を利用できるが、タイトルや説明を省略しない。PRはカードタイトル・CTAと衝突しないフローで配置。準備中の状態は薄灰背景と可読文字、ボタンに似た装飾であっても非操作。
- FEATUREの緑帯には既存primaryを維持し、30%白レイヤーの淡緑カードを使う。元の白文字は背景とコントラスト不足になるため、本文・ラベルは濃色（#333333候補）へ変更する。計算例: #333333 / #4CAF7D ≒4.65:1、#333333 / #82C7A4 ≒6.41:1。Figmaとの色差は意図的なアクセシビリティ修正として実画面でレビュー。ABOUTの淡緑パネル/白メリット枠は文字色primary-textかtextを使用。VOICE/FAQの補足・ラベルもmuted/primary-textを使用する。
- レスポンシブ境界は既存Bootstrap lg=992px、sm=576px、rootフォントは既存768px。狭幅でページ自体のoverflow-xを隠して不具合をごまかさない。シミュレーターのキャッシュフロー表だけは既存の意図した横スクロールを維持。

## 5. Figma素材・アセット詳細

Figmaのデザイン正本から、権利確認済みの元素材をノード単位で書き出す。全体のスクリーンショットをアプリ画面や画像素材として使用しない。エクスポート名は意味のある固定名にし、公開URLの変更を最小化する。

| ノードID | 出力先（wwwroot/images/home/） | 参照寸法・利用 |
| --- | --- | --- |
| 103:1271 | hero.svg（検証してWebPを選ぶ場合hero.webp） | 793×529の元比率。WebPの場合は2倍程度の解像度も検討。Hero右側、初期読込 |
| 103:840 | worry-wedding.svg | 80×80、結婚式 |
| 103:872 | worry-children.svg | 80×80、子ども |
| 103:914 | worry-couple.svg | 80×80、夫婦 |
| 103:946 | worry-retirement.svg | 80×80、老後 |
| 103:1031 | feature-life-plan.svg | 120×120 |
| 103:1057 + 103:1106 | feature-expense.svg | 2つの元絵の既存の重なりを維持した許諾済み合成アセット1枚を優先する。1枚に書き出せない場合は、元2素材を個別に使用する必要があるので、実装C開始前に表示データの契約（例: 画像パスの読み取り専用リスト、単一画像の機能は1件、支出チェックのみ2件）、パスと局所的な合成構成、SF-07/UI-01/PERF-01を詳細設計へ確定してから実装する。Razorに場当たり的な別経路・仮素材を直書きしない |
| 103:1117 | feature-housework.svg | 120×120 |
| 103:1164 | feature-wedding.svg | 120×120 |
| 103:1187 | feature-articles.svg | 120×120 |
| 103:1210 | feature-fp.svg | 120×120 |

- 実寸・viewBox・透過背景・クリッピングをエクスポート後確認する。SVGは静的imgで参照し、script、イベント属性、外部URL参照を含む素材は使用しない。安全な原本や許諾済みのラスタへ切り替え、別の絵への置換は要望元確認。Hero以外の画面配置用画像はloading="lazy"。HTMLのwidth/heightは書き出し後の正しい比率を使用し、CSSは親の枠とmax-width:100%、height:auto等で比率を保つ。配置に応じたローカル静的画像のバージョン付与を採用する。
- 文言と同内容を示すHero・機能/悩みのイラストは原則alt=""（装飾）。伝えるべき独立した意味がある場合のみ短い日本語altを付ける。画像失敗でも見出し・説明・リンクは有効。
- Figmaの全体スクリーンショットとメタデータ、Heroテキスト、ABOUT、悩み、FEATURE、VOICE、下部CTA、フッターの個別コンテキストを確認済み。ヘッダー・機能一覧・FAQ等の個別コンテキストは接続の利用上限により再取得できなかった。全体画面/ノード寸法・基本設計で詳細設計を作成したが、アセット自体は未書き出し。実装C開始前に利用権・高精度コンテキストと実素材の取得を確認し、取得不能なら該当素材の提供を依頼する（OI-07）。無断の代替画像や仮素材を本番掲載しない。

## 6. 変更ファイル一覧・作業タスク

タスクは完成した実装差分とテストを追跡する単位。Spec Kitを使う場合は本書・要件正本・検証計画を参照するspecsの作業成果物とし、内容の二重管理をしない。タスクの完了は実際の検証結果によって判断する。

| ID | 変更対象 | 作業 / 依存 / 完了条件 |
| --- | --- | --- |
| DD-01 | branch / 既存コード / 見た目の基準 | 最新developを取得・設計文書を含めて実装ブランチを作成。別ラインの開発基盤変更と競合確認。旧版を安全な検証設定で記録 |
| DD-02 | site.css、articles.css、life-plan.css、contact.css、privacy.css、必要時 _Layout.cshtml.css | A: 色役割の分離・共通操作を変更、不要な全面置換を防ぐ。候補の合意、T-08/09、ガイドラインは実装値確定後 |
| DD-03 | AffiliateLinkViewModelFactory、AffiliateLinkService、対応テスト | B1: URL・rel・PR/pixel、設定バインド例外の局所対処、既存契約保持。UT-AF/AS |
| DD-04 | ExternalTrackingViewModel、ExternalTrackingViewModelFactory、Program.cs、appsettings.json / Development.json、対応テスト、LayoutのGTM条件、現行Indexのpixel条件 | B1: 既定無効の表示フラグ・広告テスト安全経路、Stylesを条件外に保持。UT-TR、T-06。実環境変更なし |
| DD-05 | SiteFeatureViewModel、SiteFeatureViewModelFactory、HomeIndexViewModel、HomeController、対応テスト | B2: 6機能順・公開状態・ルートの共通化。UT-SF。DD-03 |
| DD-06 | ViewComponents/FooterFeaturesViewComponent、Views/Shared/Components/FooterFeatures/Default.cshtml、_Layout.cshtml、site.css、旧IndexのID/CTA属性 | B2: ナビ/開閉/フッター、旧トップにもアンカー、モバイルCTA。DD-05、T-03/04/06 |
| DD-07 | wwwroot/images/home/ とアセット参照 | C: Figma権利確認・書き出し・静的保存。OI-07 |
| DD-08 | Home/Index、_FeatureCards、_TrustSections、_Faq、home.css | C: 主要セクション・CTA・公開状態・SEO、Figma比較。DD-02～07、OI-01～06（承認前に未確定コピーを公開しない） |
| DD-09 | docs/common/ui-implementation-guidelines.md | A/C: 確定した色の用途とトークン例のみ更新 |
| DD-10 | LifePlan.Tests/Application/Factories/、LifePlan.Tests/Application/Services/、画面確認・レビュー | D: 追加の期待値付き単体・全既存テスト、PC/SP/画面回帰、Figma/性能、独立レビュー。T-01～13を記録 |
| DD-11 | PR説明・リリース前チェック | OI-01～12、正式コピー/アセット/本番広告設定/計測許可の確認、master/CD別承認。今回の設計コミットではPR/本番操作なし |

設計上の変更候補にないDomain、Mapper・Validator/Normalizer、計算ロジック・入力項目、DB/API、外部メール送信、CI/CD、依存パッケージは変更しない。追加UI用JS・E2E基盤も今回必須としない。独立した開発基盤改善に取り込める自動UIテスト候補は、別ラインと重複を避けて提案する。

## 7. 残る確定事項と着手条件

| 未確定 | 実装での取り扱い |
| --- | --- |
| OI-01～04、06 | FEATURE、VOICE、5分・無料・登録要否、FP無料範囲、FAQ最終文言。確認前は実績の仮表示禁止。セクションの構造・CSSは先行作業可。非表示等の重要差は要望元了承後に要件正本へ記録 |
| OI-05、10 | 新版スマホFigmaなし。上記レスポンシブ配置と操作/文字用候補色は開発案として画面で確認、重要差は要望元確認 |
| OI-07 | 元素材の権利・形式・書き出し。詳細コンテキスト再取得と書き出し可否が確認できるまでアセットの実装完了扱いにしない |
| OI-08 | GTM既存イベントと指標。CTA属性を安定化するのみ。イベント追加/公開は今回の自動効果として主張しない |
| OI-09 | ナビ/フッターの機能表示データ、アンカー契約は上記で具体化 |
| OI-11、12 | AzureのFP正規URL/rel、Production環境とTracking__Enabled=true。確認せずリリースしない |

詳細設計上、機能要件・公開状態への新規変更はない。実績や無料表記の確認結果で要件に変更が必要な場合は、ユーザー了承後に正本を更新する。実装開始は詳細設計確認後とし、A/Bは素材や未確認コピーの確定を待たずに作業できる。Cの本番利用は確認事項の解消・素材取得が条件。設計段階の判断（トークン候補、計測VMのクラス名/配置など）は、既存規約と公開仕様を満たす範囲で実装時修正可。検証計画は別紙。

## 8. 独立レビュー結果と改訂履歴

独立レビュアーがコミット `58c02a92c07c01be80d5647d9f21ff6aa75f7079` の本書v0.1、詳細テスト計画v0.1を要件、基本設計、既存Razor/C#、テスト、リポジトリ規約と照合した。判定: 下記の高・中の指摘を反映すれば実装着手可能。既存の固定機能順、公開状態、内部ルート、責務分離および範囲は妥当。Figma実素材と利用許諾、公開コピー、Azureの設定は未確認であり、引き続きリリース条件。

| ID | 重要度 | 指摘 | v0.2での対処と検証 |
| --- | --- | --- | --- |
| DDR-01 | 高 | 共通フッターが既存Serviceを解決するため、不正な設定型（IsSponsored=非bool等）のOptionsバインド例外が他ページに波及し得る | ServiceのValue取得を限定的に保護しFPだけ利用不可へ。2.3、DD-03、UT-AS、UI-06/REG-05 |
| DDR-02 | 中 | _Layout.cshtmlのGTMローダー前にRenderSectionAsync("Styles")があり、計測抑止時のCSS欠落/Razor例外を誘発し得る | Stylesセクションは条件外で常に1回、GTMとpixelだけ条件出力。2.5、DD-04、UI-08/09 |
| DDR-03 | 中 | 非Productionで明示trueの統合確認と、JS有効/無効で異なるGTM/noscript DOMの判定が不明確 | 初期HTML、動的script、JS無効時のiframeを分け、環境ごとの明示true/false等を確認。2.5、UI-08/09 |
| DDR-04 | 低 | 正常広告・IsSponsored=true/未指定のPR表示、広告告知・URL保持の画面確認が不足 | UI-06の肯定/否定両側の期待値を具体化 |
| DDR-05 | 低 | AC-11の正常な静的資材のロード/予期しないJSエラーがないことの明示不足 | UI-02/08/09/PERF-01、REGで一般合格条件を確認。意図的な外部通信遮断のエラーと区別 |
| DDR-06 | 低 | 元2素材を用いる支出チェックの代替書き出し時にImagePath1本の契約と不整合が生じ得る | 合成1枚を優先。別々に利用する必要がある場合はアセット着手前の契約・構成・テスト確定を条件化。5、OI-07 |

| 版 | 内容 |
| --- | --- |
| v0.1 | 詳細設計、11作業タスク、検証計画の初版。 |
| v0.2 | 独立レビュー6件の反映。既存機能へ波及する設定不良と計測条件によるCSS欠落を局所対処し、正常・異常時の検証と画像データ契約を明確化。画面の要件、Figmaの主要意図は変更しない。 |

設計への指摘反映のみ完了。独立レビュー時点と本改訂時点でビルド、実行テスト、画像取得、ソースコード修正・Azure操作・PR/デプロイは未実施。

### 8.1 独立再レビュー

別の独立レビュアーが、改訂コミット `92e6fbb28432d841383af550e67bbb500921ceba` の本書v0.2と詳細テスト計画v0.2を、要件定義v0.4、基本設計v0.2.1、develop `803288568591d4b4bb9f1901b8c0bf87291e19f1` の既存コードと照合した。

- **判定: 合格（設計上は実装着手可能、本番リリースは未承認）。** DDR-01～06はすべて設計・検証条件に反映済み。新たな重大・中程度の指摘なし。
- 現行AffiliateLinkServiceのOptions評価、HomeController、共通LayoutのStyles/ScriptsとGTM、既存カードのPR/pixel出力、狭幅時のCTAを照合。改訂した責務・例外処理・回帰テストの設計は妥当。
- PC・タブレット・モバイルは同一RazorとレスポンシブCSSで構成し、表示順、ナビゲーション、操作領域、横スクロール防止を設計・検証計画に具体化済み。
- 実装時の確認事項: UI-08/09ではGTM専用noscriptをナビゲーション等のJS無効時の代替表示と区別し、外部通信を遮断した隔離環境で実施する。
- 未確定事項（7章）は継続。正式コピー・実績・掲載許諾、Figma素材・利用権、スマホ配置と候補色の実画面確認、本番Azure環境名・計測フラグ・FP広告互換性を解消し、実装後のビルド、単体テスト、画面・回帰・性能・実機検証を完了するまで本番反映しない。

本記録は設計の再レビュー結果であり、実装・ビルド・テスト実行・実素材取得・Azure操作は行っていない。機能要件と設計内容の変更はない。

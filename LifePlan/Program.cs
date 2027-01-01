using LifePlan.Application.Factories;
using LifePlan.Application.Interfaces;
using LifePlan.Application.Options;
using LifePlan.Application.Services;
using LifePlan.Extensions;
using LifePlan.Infrastructure.Options;
using LifePlan.Infrastructure.Repositories;
using LifePlan.Infrastructure.Services;
using Microsoft.AspNetCore.Rewrite;

var builder = WebApplication.CreateBuilder(args);
var isPoc = builder.Environment.IsEnvironment("Poc");

if (isPoc)
{
    // The review app never uses production service settings, even if configuration is copied by mistake.
    builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Tracking:Enabled"] = "false",
        ["AffiliateLinks:FpConsultation:Url"] = "https://example.invalid/fp?ref=poc",
        ["AffiliateLinks:FpConsultation:TrackingPixelUrl"] = "",
        ["AffiliateLinks:FpConsultation:IsSponsored"] = "true",
        ["AffiliateLinks:FpConsultation:Rel"] = "sponsored nofollow noopener noreferrer",
        ["MicroCms:ServiceDomain"] = "",
        ["MicroCms:ApiKey"] = "",
        ["Smtp:Host"] = "127.0.0.1",
        ["Smtp:User"] = "",
        ["Smtp:Password"] = "",
        ["Smtp:ToAddress"] = ""
    });
}

// Add services to the container.
builder.Services.AddControllersWithViews(options => options.ConfigureLifePlanModelBindingMessages());
builder.Services.AddSingleton(ExternalTrackingViewModelFactory.Create(
    builder.Environment.IsProduction(), builder.Configuration["Tracking:Enabled"]));
builder.Services.Configure<AffiliateLinksOptions>(builder.Configuration.GetSection(AffiliateLinksOptions.SectionName));
builder.Services.Configure<MicroCmsOptions>(builder.Configuration.GetSection(MicroCmsOptions.SectionName));
builder.Services.Configure<SmtpSettings>(builder.Configuration.GetSection(SmtpSettings.SectionName));
builder.Services.AddScoped<IAffiliateLinkService, AffiliateLinkService>();
builder.Services.AddScoped<ILifePlanPageService, LifePlanPageService>();
builder.Services.AddScoped<IArticlePageService, ArticlePageService>();
builder.Services.AddScoped<IArticleHtmlSanitizer, ArticleHtmlSanitizer>();
builder.Services.AddScoped<IContactPageService, ContactPageService>();
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddHttpClient<IArticleRepository, MicroCmsArticleRepository>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// ルートドメインへのアクセスは www 付きの URL へ統一する。
app.UseRewriter(new RewriteOptions().AddRedirectToWwwPermanent("futari-kakei.com"));
app.UseHttpsRedirection();
app.UseRouting();

if (isPoc)
{
    // UI review only. Prevent writes, CMS/SMTP calls, and search indexing.
    app.Use(async (context, next) =>
    {
        context.Response.Headers["X-Robots-Tag"] = "noindex, nofollow, noarchive";
        context.Response.Headers["Cache-Control"] = "no-store";
        context.Response.Headers["Content-Security-Policy"] =
            "connect-src 'self'; img-src 'self' data:; script-src 'self' 'unsafe-inline'; " +
            "style-src 'self' 'unsafe-inline'; font-src 'self' data:; frame-src 'none'; " +
            "form-action 'self'; base-uri 'self'; object-src 'none'";
        var action = context.GetEndpoint()?.Metadata
            .GetMetadata<Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor>();
        var readOnly = HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method);
        if (!readOnly || (action != null && action.ControllerName is not ("Home" or "LifePlan")))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsync("PoC: この操作は画面確認の対象外です。");
            return;
        }

        await next();
    });
}

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

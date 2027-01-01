using LifePlan.Application.Factories;
using LifePlan.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LifePlan.ViewComponents
{
    public sealed class FooterFeaturesViewComponent : ViewComponent
    {
        private readonly IAffiliateLinkService affiliateLinkService;

        public FooterFeaturesViewComponent(IAffiliateLinkService affiliateLinkService)
        {
            this.affiliateLinkService = affiliateLinkService;
        }

        public IViewComponentResult Invoke()
        {
            var fpLink = affiliateLinkService.GetFpConsultationLink();
            return View(SiteFeatureViewModelFactory.Create(fpLink is not null));
        }
    }
}

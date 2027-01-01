using LifePlan.ViewModels.Affiliates;
using LifePlan.ViewModels.Shared;

namespace LifePlan.ViewModels.Home
{
    public class HomeIndexViewModel
    {
        public AffiliateLinkViewModel? FpConsultationLink { get; init; }
        public IReadOnlyList<SiteFeatureViewModel> Features { get; init; } = Array.Empty<SiteFeatureViewModel>();
    }
}

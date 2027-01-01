using LifePlan.ViewModels.Shared;

namespace LifePlan.Application.Factories
{
    public static class ExternalTrackingViewModelFactory
    {
        public static ExternalTrackingViewModel Create(bool isProduction, string? configuredEnabled)
        {
            return new ExternalTrackingViewModel
            {
                IsEnabled = isProduction && bool.TryParse(configuredEnabled, out var enabled) && enabled
            };
        }
    }
}

using LifePlan.Application.Factories;
using LifePlan.Application.Interfaces;
using LifePlan.Application.Options;
using LifePlan.ViewModels.Affiliates;
using Microsoft.Extensions.Options;

namespace LifePlan.Application.Services
{
    public class AffiliateLinkService : IAffiliateLinkService
    {
        private readonly IOptions<AffiliateLinksOptions> options;

        public AffiliateLinkService(IOptions<AffiliateLinksOptions> options)
        {
            this.options = options;
        }

        public AffiliateLinkViewModel? GetFpConsultationLink()
        {
            AffiliateLinksOptions configured;
            try
            {
                configured = options.Value;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
            catch (OptionsValidationException)
            {
                return null;
            }

            return configured.FpConsultation is { } link
                ? AffiliateLinkViewModelFactory.Create(link)
                : null;
        }
    }
}

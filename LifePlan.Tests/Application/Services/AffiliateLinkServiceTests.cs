using LifePlan.Application.Options;
using LifePlan.Application.Services;
using Microsoft.Extensions.Options;

namespace LifePlan.Tests.Application.Services
{
    public class AffiliateLinkServiceTests
    {
        [Fact]
        public void GetFpConsultationLink_DoesNotResolveOptionsUntilCalled()
        {
            var options = new ThrowingOptions(new InvalidOperationException("Test bind failure"));
            var service = new AffiliateLinkService(options);

            Assert.Equal(0, options.ReadCount);
            Assert.Null(service.GetFpConsultationLink());
            Assert.Equal(1, options.ReadCount);
        }

        [Fact]
        public void GetFpConsultationLink_ReturnsNullForOptionsValidationFailure()
        {
            var error = new OptionsValidationException(
                "Test", typeof(AffiliateLinksOptions), new[] { "Test validation failure" });
            var service = new AffiliateLinkService(new ThrowingOptions(error));
            Assert.Null(service.GetFpConsultationLink());
        }

        [Fact]
        public void GetFpConsultationLink_ReturnsNullForMissingNestedOptions()
        {
            var service = new AffiliateLinkService(Options.Create(
                new AffiliateLinksOptions { FpConsultation = null! }));
            Assert.Null(service.GetFpConsultationLink());
        }

        [Fact]
        public void GetFpConsultationLink_UsesValidConfiguredLink()
        {
            var service = new AffiliateLinkService(Options.Create(new AffiliateLinksOptions
            {
                FpConsultation = new AffiliateLinkOptions { Url = "https://example.invalid/fp" }
            }));
            Assert.Equal("https://example.invalid/fp", service.GetFpConsultationLink()?.Url);
        }

        [Fact]
        public void GetFpConsultationLink_DoesNotSwallowUnexpectedException()
        {
            var service = new AffiliateLinkService(new ThrowingOptions(new ArgumentException("Test unexpected")));
            Assert.Throws<ArgumentException>(() => service.GetFpConsultationLink());
        }

        private sealed class ThrowingOptions(Exception error) : IOptions<AffiliateLinksOptions>
        {
            public int ReadCount { get; private set; }

            public AffiliateLinksOptions Value
            {
                get
                {
                    ReadCount++;
                    throw error;
                }
            }
        }
    }
}

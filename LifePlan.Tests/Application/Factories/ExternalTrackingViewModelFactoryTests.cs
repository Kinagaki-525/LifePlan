using LifePlan.Application.Factories;

namespace LifePlan.Tests.Application.Factories
{
    public class ExternalTrackingViewModelFactoryTests
    {
        [Theory]
        [InlineData(true, "true", true)]
        [InlineData(true, "TRUE", true)]
        [InlineData(true, "false", false)]
        [InlineData(true, null, false)]
        [InlineData(true, "invalid", false)]
        [InlineData(true, "", false)]
        [InlineData(false, "true", false)]
        [InlineData(false, "false", false)]
        [InlineData(false, null, false)]
        [InlineData(false, "invalid", false)]
        public void Create_EnablesOnlyExplicitProductionTrue(bool isProduction, string? configured, bool expected)
        {
            Assert.Equal(expected, ExternalTrackingViewModelFactory.Create(isProduction, configured).IsEnabled);
        }
    }
}

using LifePlan.Application.Factories;

namespace LifePlan.Tests.Application.Factories
{
    public class SiteFeatureViewModelFactoryTests
    {
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Create_PreservesFixedOrderPublicationStatusAndRoutes(bool fpAvailable)
        {
            var features = SiteFeatureViewModelFactory.Create(fpAvailable);
            Assert.Equal(new[] { "life-plan", "expense-check", "housework", "wedding", "articles", "fp-consultation" },
                features.Select(feature => feature.Id));
            Assert.Equal(new[] { true, false, false, false, true, fpAvailable },
                features.Select(feature => feature.IsAvailable));

            Assert.Equal("LifePlan", features[0].Controller);
            Assert.Equal("Index", features[0].Action);
            Assert.Equal("Articles", features[4].Controller);
            Assert.Equal("Index", features[4].Action);
            Assert.Equal(fpAvailable ? "Home" : null, features[5].Controller);
            Assert.Equal(fpAvailable ? "Index" : null, features[5].Action);
            Assert.Equal(fpAvailable ? "fp-consultation" : null, features[5].Fragment);

            Assert.All(features.Where(feature => !feature.IsAvailable), feature =>
            {
                Assert.Null(feature.Controller);
                Assert.Null(feature.Action);
                Assert.Null(feature.Fragment);
            });
            Assert.Equal(new[]
            {
                "~/images/home/feature-life-plan.png",
                "~/images/home/feature-expense.png",
                "~/images/home/feature-housework.png",
                "~/images/home/feature-wedding.png",
                "~/images/home/feature-articles.png",
                "~/images/home/feature-fp.png"
            }, features.Select(feature => feature.ImagePath));
            Assert.NotSame(features, SiteFeatureViewModelFactory.Create(fpAvailable));
        }
    }
}

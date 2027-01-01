using LifePlan.Application.Factories;
using LifePlan.Application.Options;

namespace LifePlan.Tests.Application.Factories
{
    public class AffiliateLinkViewModelFactoryTests
    {
        [Fact]
        public void Create_ReturnsConfiguredLink()
        {
            var link = AffiliateLinkViewModelFactory.Create(new AffiliateLinkOptions
            {
                Url = " https://example.com/fp ",
                TrackingPixelUrl = " https://example.com/pixel.gif ",
                Rel = " sponsored nofollow noopener noreferrer ",
                IsSponsored = true
            });

            Assert.NotNull(link);
            Assert.Equal("https://example.com/fp", link.Url);
            Assert.Equal("https://example.com/pixel.gif", link.TrackingPixelUrl);
            Assert.Equal("sponsored nofollow noopener noreferrer", link.Rel);
            Assert.True(link.IsSponsored);
            Assert.True(link.HasTrackingPixel);
        }

        [Fact]
        public void Create_ReturnsNullWhenUrlIsMissing()
        {
            var link = AffiliateLinkViewModelFactory.Create(new AffiliateLinkOptions
            {
                Url = " ",
                TrackingPixelUrl = "https://example.com/pixel.gif",
                Rel = "sponsored nofollow noopener noreferrer",
                IsSponsored = true
            });

            Assert.Null(link);
        }

        [Fact]
        public void Create_UsesDefaultRelWhenRelIsMissing()
        {
            var link = AffiliateLinkViewModelFactory.Create(new AffiliateLinkOptions
            {
                Url = "https://example.com/fp"
            });

            Assert.NotNull(link);
            Assert.Equal("sponsored nofollow noopener noreferrer", link.Rel);
        }

        [Fact]
        public void Create_UsesSponsoredByDefaultWhenIsSponsoredIsMissing()
        {
            var link = AffiliateLinkViewModelFactory.Create(new AffiliateLinkOptions
            {
                Url = "https://example.com/fp"
            });

            Assert.NotNull(link);
            Assert.True(link.IsSponsored);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("http://example.invalid/fp")]
        [InlineData("//example.invalid/fp")]
        [InlineData("javascript:alert(1)")]
        [InlineData("https://")]
        [InlineData("https://example.invalid/a b")]
        [InlineData("https://example.invalid/a\rb")]
        [InlineData("https://example.invalid\\x")]
        [InlineData("https://user@example.invalid/")]
        [InlineData("https://example.invalid/%ZZ")]
        public void Create_RejectsUnsafeOrMalformedUrl(string? url)
        {
            Assert.Null(AffiliateLinkViewModelFactory.Create(new AffiliateLinkOptions { Url = url }));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("http://example.invalid/pixel")]
        [InlineData("https://example.invalid/%ZZ")]
        public void Create_OmitsInvalidPixelAndPreservesLink(string? pixel)
        {
            const string url = "https://example.invalid/fp?ref=test&x=%2F&y=a%2Bb";
            var link = AffiliateLinkViewModelFactory.Create(new AffiliateLinkOptions
            {
                Url = " " + url + " ",
                TrackingPixelUrl = pixel,
                IsSponsored = false,
                Rel = "sponsored OPENER nofollow\tNOFOLLOW noreferrer"
            });
            Assert.NotNull(link);
            Assert.Equal(url, link.Url);
            Assert.Null(link.TrackingPixelUrl);
            Assert.False(link.HasTrackingPixel);
            Assert.False(link.IsSponsored);
            Assert.Equal("sponsored nofollow noreferrer noopener", link.Rel);
        }
    }
}

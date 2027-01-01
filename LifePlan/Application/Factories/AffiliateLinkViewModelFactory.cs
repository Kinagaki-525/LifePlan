using LifePlan.Application.Options;
using LifePlan.ViewModels.Affiliates;

namespace LifePlan.Application.Factories
{
    public static class AffiliateLinkViewModelFactory
    {
        private const string DefaultRel = "sponsored nofollow noopener noreferrer";
        private static readonly char[] HtmlWhitespace = [' ', '\t', '\n', '\r', '\f'];

        public static AffiliateLinkViewModel? Create(AffiliateLinkOptions link)
        {
            var url = TryGetWellFormedHttpsUrl(link.Url);
            if (url is null)
            {
                return null;
            }

            return new AffiliateLinkViewModel
            {
                Url = url,
                TrackingPixelUrl = TryGetWellFormedHttpsUrl(link.TrackingPixelUrl),
                Rel = NormalizeRel(link.Rel),
                IsSponsored = link.IsSponsored ?? true
            };
        }

        private static string? TryGetWellFormedHttpsUrl(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            var candidate = raw.Trim();
            if (candidate.Any(c => char.IsWhiteSpace(c) || char.IsControl(c) || c == '\\') ||
                !Uri.TryCreate(candidate, UriKind.Absolute, out var uri) ||
                !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrEmpty(uri.Host) ||
                uri.HostNameType == UriHostNameType.Unknown ||
                !string.IsNullOrEmpty(uri.UserInfo) ||
                !uri.IsWellFormedOriginalString())
            {
                return null;
            }

            // Keep the original encoded query and parameter order intact.
            return candidate;
        }

        private static string NormalizeRel(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return DefaultRel;
            }

            var tokens = raw.Split(HtmlWhitespace, StringSplitOptions.RemoveEmptyEntries)
                .Where(token => !string.Equals(token, "opener", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (!tokens.Contains("noopener", StringComparer.OrdinalIgnoreCase))
            {
                tokens.Add("noopener");
            }

            return string.Join(" ", tokens);
        }
    }
}

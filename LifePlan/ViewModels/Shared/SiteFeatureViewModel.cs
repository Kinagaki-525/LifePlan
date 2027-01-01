namespace LifePlan.ViewModels.Shared
{
    public sealed class SiteFeatureViewModel
    {
        public required string Id { get; init; }
        public required string Title { get; init; }
        public required string Description { get; init; }
        public required string ImagePath { get; init; }
        public string? Controller { get; init; }
        public string? Action { get; init; }
        public string? Fragment { get; init; }
        public bool IsAvailable { get; init; }
    }
}

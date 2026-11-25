using Microsoft.AspNetCore.Components;

namespace JEO3.Site.Components.Navigation
{
    public sealed class ToolRailItem
    {
        public string Key { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public RenderFragment? IconContent { get; init; }
        public string? IconClass { get; init; }
        public string? BadgeText { get; init; }
        public bool IsActive { get; set; }
        public bool IsDividerAfter { get; init; }
    }
}
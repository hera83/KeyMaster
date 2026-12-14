namespace keymaster.Infrastructure.Navigation;

/// <summary>En sektion i sidebaren (Arbejdsområde, Drift eller System).</summary>
public record NavigationSection(string Title, NavigationItem[] Items);

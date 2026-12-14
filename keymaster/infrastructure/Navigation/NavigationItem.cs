namespace keymaster.Infrastructure.Navigation;

/// <summary>Et menupunkt. Policy null betyder alle indloggede. Controllers er de controllere, der gør punktet aktivt.</summary>
public record NavigationItem(string Title, string Controller, string Action, string Icon, string? Policy, string[] Controllers);

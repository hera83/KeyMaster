namespace keymaster.Infrastructure.Audit;

/// <summary>
/// Handlingerne i revisionsloggen: en fast kode (gemmes) og en dansk tekst (vises).
/// Nye handlinger tilføjes her i det step, der laver funktionen.
/// </summary>
public static class AuditActions
{
    public const string Login = "account.login";
    public const string Logout = "account.logout";
    public const string PasswordChanged = "account.password_changed";

    public const string UserCreated = "user.created";
    public const string UserUpdated = "user.updated";
    public const string UserPasswordReset = "user.password_reset";
    public const string UserDeleted = "user.deleted";

    private static readonly Dictionary<string, string> Names = new()
    {
        [Login] = "Login",
        [Logout] = "Log ud",
        [PasswordChanged] = "Adgangskode skiftet",
        [UserCreated] = "Bruger oprettet",
        [UserUpdated] = "Bruger rettet",
        [UserPasswordReset] = "Ny adgangskode sat",
        [UserDeleted] = "Bruger slettet"
    };

    /// <summary>Alle handlinger med deres tekst, sorteret efter teksten (til filteret).</summary>
    public static IReadOnlyList<(string Code, string Name)> All { get; } =
        [.. Names.Select(x => (x.Key, x.Value)).OrderBy(x => x.Value, StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("da-DK"), false))];

    public static string DisplayName(string code) => Names.GetValueOrDefault(code, code);
}

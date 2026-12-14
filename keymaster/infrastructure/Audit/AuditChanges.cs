namespace keymaster.Infrastructure.Audit;

/// <summary>Teksten til revisionsloggens felt Ændringer. Skriv aldrig secrets i felterne (adgangskoder nævnes kun som "ændret").</summary>
public static class AuditChanges
{
    private const string Empty = "(tom)";

    /// <summary>Kun de felter, der er ændret: "Rolle: Læseadgang → Drift; Aktiv: Ja → Nej". Null, hvis intet er ændret.</summary>
    public static string? Describe(params (string Field, string? Before, string? After)[] fields)
    {
        var changed = fields
            .Where(x => !string.Equals(x.Before ?? string.Empty, x.After ?? string.Empty, StringComparison.Ordinal))
            .Select(x => $"{x.Field}: {Show(x.Before)} → {Show(x.After)}")
            .ToList();
        return changed.Count == 0 ? null : string.Join("; ", changed);
    }

    /// <summary>Værdierne ved oprettelse: "Rolle: Drift; Visningsnavn: Drift Et".</summary>
    public static string Values(params (string Field, string? Value)[] fields) =>
        string.Join("; ", fields.Select(x => $"{x.Field}: {Show(x.Value)}"));

    public static string YesNo(bool value) => value ? "Ja" : "Nej";

    private static string Show(string? value) => string.IsNullOrEmpty(value) ? Empty : value;
}

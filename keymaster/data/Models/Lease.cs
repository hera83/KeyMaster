namespace keymaster.Data.Models;

/// <summary>
/// En lease: kun én ejer ad gangen må udføre arbejdet med navnet (fx synkronisering af én service), også på tværs af instanser.
/// En udløbet lease kan overtages. Navnet er unikt.
/// </summary>
public class Lease : EntityBase
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Ejerens id. Hver kørsel bruger sit eget.</summary>
    public string Owner { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }
}

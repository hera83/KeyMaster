using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace keymaster.Services.KeyController;

/// <summary>
/// En rå API-nøgle fra Create eller Rollover. Den kan kun læses med <see cref="Reveal"/> og vises én gang til brugeren.
/// ToString giver "[REDIGERET]", typen har ingen public properties (så Serilog og andre ikke kan udpakke den),
/// og den kan læses fra JSON, men aldrig skrives som JSON.
/// </summary>
[DebuggerDisplay("[REDIGERET]")]
[JsonConverter(typeof(KeySecretJsonConverter))]
public sealed class KeySecret
{
    public const string Redacted = "[REDIGERET]";

    private readonly string value;

    public KeySecret(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        this.value = value;
    }

    /// <summary>Klarteksten. Brug den kun til engangsvisningen og aldrig i logs, revisionslog, TempData eller exceptions.</summary>
    public string Reveal() => value;

    public override string ToString() => Redacted;
}

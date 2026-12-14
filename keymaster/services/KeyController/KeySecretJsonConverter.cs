using System.Text.Json;
using System.Text.Json.Serialization;

namespace keymaster.Services.KeyController;

/// <summary>Læser en rå nøgle fra servicens svar. Skrivning kaster, så nøglen aldrig ender i JSON fra KeyMaster.</summary>
public sealed class KeySecretJsonConverter : JsonConverter<KeySecret>
{
    public override KeySecret? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType switch
        {
            JsonTokenType.Null => null,
            JsonTokenType.String when reader.GetString() is { Length: > 0 } value => new KeySecret(value),
            _ => throw new JsonException("Feltet key skal være en tekst.")
        };

    public override void Write(Utf8JsonWriter writer, KeySecret value, JsonSerializerOptions options) =>
        throw new InvalidOperationException("En rå API-nøgle kan ikke skrives som JSON.");
}

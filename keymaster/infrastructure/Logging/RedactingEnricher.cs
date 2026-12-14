using keymaster.Extensions;
using Serilog.Core;
using Serilog.Events;

namespace keymaster.Infrastructure.Logging;

/// <summary>
/// Redigerer secrets i alle tekstværdier i log-hændelser (også i lister og objekter), før de skrives til konsollen og log.db.
/// Den renderede besked bygges af værdierne og bliver derfor også redigeret. Exception-tekster ændres ikke:
/// services må aldrig lægge secrets i exception-beskeder (services.md regel 16).
/// </summary>
public class RedactingEnricher : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        foreach (var (name, value) in logEvent.Properties.ToList())
        {
            var redacted = Redact(value);
            if (!ReferenceEquals(redacted, value))
            {
                logEvent.AddOrUpdateProperty(new LogEventProperty(name, redacted));
            }
        }
    }

    private static LogEventPropertyValue Redact(LogEventPropertyValue value)
    {
        switch (value)
        {
            case ScalarValue { Value: string text }:
                var redacted = SecretRedactor.Redact(text);
                return string.Equals(redacted, text, StringComparison.Ordinal) ? value : new ScalarValue(redacted);

            case SequenceValue sequence:
                var elements = sequence.Elements.Select(Redact).ToList();
                return elements.SequenceEqual(sequence.Elements) ? value : new SequenceValue(elements);

            case StructureValue structure:
                var properties = structure.Properties.Select(x => new LogEventProperty(x.Name, Redact(x.Value))).ToList();
                return properties.Select(x => x.Value).SequenceEqual(structure.Properties.Select(x => x.Value))
                    ? value
                    : new StructureValue(properties, structure.TypeTag);

            case DictionaryValue dictionary:
                var entries = dictionary.Elements.Select(x => new KeyValuePair<ScalarValue, LogEventPropertyValue>(x.Key, Redact(x.Value))).ToList();
                return entries.Select(x => x.Value).SequenceEqual(dictionary.Elements.Select(x => x.Value))
                    ? value
                    : new DictionaryValue(entries);

            default:
                return value;
        }
    }
}

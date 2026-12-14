using System.Globalization;
using System.Text;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Audit;
using keymaster.Infrastructure.Time;
using keymaster.Repositories.AuditEntries.Dtos;

namespace keymaster.ViewModels.Audit;

public static class AuditViewModelMapper
{
    public const int PageSize = 50;

    /// <summary>Det største antal linjer i Eksportér CSV.</summary>
    public const int ExportMaxRows = 50_000;

    private static readonly string[] CsvHeader =
    [
        "Tidspunkt", "Tidspunkt (UTC)", "Handling", "Handlingskode", "Resultat", "Aktør", "Aktør-id", "Objekttype", "Objekt",
        "Objekt-id", "Service", "Miljø", "Begrundelse", "Ændringer", "Korrelations-id", "Id"
    ];

    /// <summary>Filtret fra siden. Datoerne er lokale datoer i visningstidszonen, og "til" er til og med dagen.</summary>
    public static SearchAuditEntriesDto ToSearchAuditEntriesDto(
        string? text, string? kind, AuditResult? result, DateOnly? from, DateOnly? to, int page, DisplayTimeZone timeZone) => new()
    {
        Text = string.IsNullOrWhiteSpace(text) ? null : text.Trim(),
        Action = string.IsNullOrWhiteSpace(kind) ? null : kind.Trim(),
        Result = result,
        FromUtc = from is null ? null : timeZone.ToUtc(from.Value.ToDateTime(TimeOnly.MinValue)),
        ToUtc = to is null ? null : timeZone.ToUtc(to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue)),
        Page = page,
        PageSize = PageSize
    };

    public static IndexAuditViewModel ToIndexAuditViewModel(
        this AuditEntrySearchResultDto result, string? text, string? kind, AuditResult? resultFilter, DateOnly? from, DateOnly? to) => new()
    {
        Text = text,
        Kind = kind,
        Result = resultFilter,
        From = from,
        To = to,
        KindOptions = AuditActions.All
            .Select(x => new AuditOptionViewModel { Value = x.Code, Text = x.Name, Selected = x.Code == kind })
            .ToList(),
        ResultOptions = Enum.GetValues<AuditResult>()
            .Select(x => new AuditOptionViewModel { Value = x.ToString(), Text = x.GetDisplayName(), Selected = x == resultFilter })
            .ToList(),
        Items = result.Items.Select(x => new AuditEntryListItemViewModel
        {
            Id = x.Id,
            OccurredAt = x.OccurredAt,
            ActionName = AuditActions.DisplayName(x.Action),
            TargetText = TargetText(x),
            ActorName = x.ActorName,
            ResultName = x.Result.GetDisplayName(),
            ResultTone = Tone(x.Result),
            Reason = x.Reason
        }).ToList(),
        Page = result.Page,
        PageSize = result.PageSize,
        TotalCount = result.TotalCount
    };

    public static DetailsAuditViewModel ToDetailsAuditViewModel(this AuditEntryDto entry) => new()
    {
        Id = entry.Id,
        OccurredAt = entry.OccurredAt,
        ActionName = AuditActions.DisplayName(entry.Action),
        ActionCode = entry.Action,
        ResultName = entry.Result.GetDisplayName(),
        ResultTone = Tone(entry.Result),
        ActorName = entry.ActorName,
        ActorId = entry.ActorId?.ToString(),
        TargetText = TargetText(entry),
        TargetId = entry.TargetId,
        ServiceText = entry.ServiceName is null ? null : string.IsNullOrWhiteSpace(entry.Environment) ? entry.ServiceName : $"{entry.ServiceName} ({entry.Environment})",
        CorrelationId = entry.CorrelationId,
        Reason = entry.Reason,
        Changes = entry.Changes
    };

    /// <summary>
    /// Revisionsloggen som CSV (semikolon, alle felter i anførselstegn og formler gjort til tekst, se <see cref="CsvHelper"/>).
    /// Tidspunktet står både i visningstidszonen og i UTC.
    /// </summary>
    public static string ToCsv(this AuditEntrySearchResultDto result, DisplayTimeZone timeZone)
    {
        var builder = new StringBuilder();
        CsvHelper.AppendRow(builder, CsvHeader);
        foreach (var entry in result.Items)
        {
            CsvHelper.AppendRow(builder,
            [
                timeZone.Format(entry.OccurredAt, DisplayTimeZone.FullFormat),
                DisplayTimeZone.AsUtc(entry.OccurredAt).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
                AuditActions.DisplayName(entry.Action),
                entry.Action,
                entry.Result.GetDisplayName(),
                entry.ActorName,
                entry.ActorId?.ToString(),
                entry.TargetType,
                entry.TargetName,
                entry.TargetId,
                entry.ServiceName,
                entry.Environment,
                entry.Reason,
                entry.Changes,
                entry.CorrelationId,
                entry.Id.ToString()
            ]);
        }

        return builder.ToString();
    }

    /// <summary>Filnavnet, fx revisionslog-20261214-1530.csv (tidspunktet i visningstidszonen).</summary>
    public static string ToExportFileName(DateTime utcNow, DisplayTimeZone timeZone) =>
        $"revisionslog-{timeZone.Format(utcNow, "yyyyMMdd-HHmm")}.csv";

    /// <summary>Linjen i revisionsloggen om en eksport: antal linjer og filtret.</summary>
    public static AuditRecord ToExportedAuditRecord(
        string? text, string? kind, AuditResult? result, DateOnly? from, DateOnly? to, int exported, int total)
    {
        List<string> filter = [];
        if (!string.IsNullOrWhiteSpace(text))
        {
            filter.Add($"søg \"{text.Trim()}\"");
        }
        if (!string.IsNullOrWhiteSpace(kind))
        {
            filter.Add($"handling {AuditActions.DisplayName(kind.Trim())}");
        }
        if (result is not null)
        {
            filter.Add($"resultat {result.Value.GetDisplayName()}");
        }
        if (from is not null)
        {
            filter.Add($"fra {from.Value.ToString(DisplayTimeZone.DateFormat, CultureInfo.InvariantCulture)}");
        }
        if (to is not null)
        {
            filter.Add($"til og med {to.Value.ToString(DisplayTimeZone.DateFormat, CultureInfo.InvariantCulture)}");
        }

        var rows = exported == total
            ? $"{exported} {(exported == 1 ? "linje" : "linjer")}"
            : $"{exported} af {total} linjer (afkortet)";
        return new AuditRecord
        {
            Action = AuditActions.AuditExported,
            TargetType = AuditTargets.AuditLog,
            Changes = $"Eksport: {rows}. Filter: {(filter.Count == 0 ? "intet" : string.Join(", ", filter))}."
        };
    }

    private static string TargetText(AuditEntryDto entry)
    {
        var target = string.Join(": ", new[] { entry.TargetType, entry.TargetName }.Where(x => !string.IsNullOrWhiteSpace(x)));
        if (!string.IsNullOrWhiteSpace(entry.ServiceName))
        {
            target = string.IsNullOrEmpty(target) ? entry.ServiceName : $"{entry.ServiceName} / {target}";
        }

        return string.IsNullOrEmpty(target) ? "–" : target;
    }

    private static string Tone(AuditResult result) => result switch
    {
        AuditResult.Success => "green",
        AuditResult.Failure => "red",
        AuditResult.Denied => "amber",
        _ => "gray"
    };
}

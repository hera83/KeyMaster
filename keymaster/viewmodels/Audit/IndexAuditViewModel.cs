using keymaster.Data.Models;

namespace keymaster.ViewModels.Audit;

public class IndexAuditViewModel
{
    // Filtret, som det blev sendt (query-parametrene text, kind, result, from, to og page)
    public string? Text { get; set; }
    public string? Kind { get; set; }
    public AuditResult? Result { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }

    public bool HasFilter => !string.IsNullOrWhiteSpace(Text) || !string.IsNullOrWhiteSpace(Kind) || Result is not null || From is not null || To is not null;

    public List<AuditOptionViewModel> KindOptions { get; set; } = [];
    public List<AuditOptionViewModel> ResultOptions { get; set; } = [];

    public List<AuditEntryListItemViewModel> Items { get; set; } = [];
    public int Page { get; set; } = 1;
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
}

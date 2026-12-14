namespace keymaster.ViewModels.EmailTemplates;

public class EmailTemplateListItemViewModel
{
    public Guid Id { get; set; }
    public string TypeText { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public int Version { get; set; }
    public DateTime UpdatedAt { get; set; }
}

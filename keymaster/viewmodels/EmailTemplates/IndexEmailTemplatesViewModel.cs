namespace keymaster.ViewModels.EmailTemplates;

public class IndexEmailTemplatesViewModel
{
    public List<EmailTemplateListItemViewModel> Items { get; set; } = [];
    public bool IsAdmin { get; set; }
}

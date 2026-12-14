using keymaster.Extensions;
using keymaster.Managers.Mail;
using keymaster.Managers.Mail.Dtos;
using keymaster.Repositories.EmailTemplates.Dtos;

namespace keymaster.ViewModels.EmailTemplates;

public static class EmailTemplatesViewModelMapper
{
    public static IndexEmailTemplatesViewModel ToIndexEmailTemplatesViewModel(this List<EmailTemplateDto> templates, bool isAdmin) => new()
    {
        Items = [.. templates.Select(x => new EmailTemplateListItemViewModel
        {
            Id = x.Id,
            TypeText = x.Type.GetDisplayName(),
            Subject = x.Subject,
            Version = x.Version,
            UpdatedAt = x.UpdatedAt
        })],
        IsAdmin = isAdmin
    };

    public static EditEmailTemplatesViewModel ToEditEmailTemplatesViewModel(this EmailTemplateDto template) => new()
    {
        Id = template.Id,
        Subject = template.Subject,
        Body = template.Body,
        ConcurrencyStamp = template.ConcurrencyStamp
    };

    /// <summary>Felterne, der kun vises: navn, version, variabler og forhåndsvisningen.</summary>
    public static EditEmailTemplatesViewModel WithDisplay(this EditEmailTemplatesViewModel model, EmailTemplateDto template, RenderedEmailDto? preview)
    {
        model.TypeText = template.Type.GetDisplayName();
        model.Version = template.Version;
        model.UpdatedAt = template.UpdatedAt;
        model.Variables = [.. EmailTemplateCatalog.For(template.Type).Select(x => new EmailTemplateVariableViewModel
        {
            Name = "{{" + x.Name + "}}",
            Description = x.Description,
            Sample = x.Sample
        })];
        model.PreviewSubject = preview?.Subject;
        model.PreviewText = preview?.TextBody;
        return model;
    }

    public static UpdateEmailTemplateDto ToUpdateEmailTemplateDto(this EditEmailTemplatesViewModel model) => new()
    {
        Subject = model.Subject,
        Body = model.Body
    };
}

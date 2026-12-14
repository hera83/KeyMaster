using keymaster.Data.Models;

namespace keymaster.Repositories.EmailTemplates.Dtos;

public class EmailTemplateDto
{
    public Guid Id { get; set; }
    public EmailTemplateType Type { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public int Version { get; set; }
    public Guid ConcurrencyStamp { get; set; }
    public DateTime UpdatedAt { get; set; }
}

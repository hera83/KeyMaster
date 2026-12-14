using keymaster.Data.Models;

namespace keymaster.Managers.Mail.Dtos;

/// <summary>
/// En mail, der skal lægges i kø til en eller flere modtagere med den aktuelle skabelon for Type. Values er variablernes
/// værdier (aldrig hemmeligheder). LinkPath er stien til siden i KeyMaster, som variablen link peger på.
/// </summary>
public class EnqueueMailDto
{
    public EmailTemplateType Type { get; set; }
    public NotificationSource Source { get; set; }
    public List<string> Recipients { get; set; } = [];
    public Dictionary<string, string?> Values { get; set; } = [];
    public string? LinkPath { get; set; }
    public Guid? ServiceId { get; set; }
    public Guid? RelatedId { get; set; }
    public int? ExpiryRevision { get; set; }

    /// <summary>Nøglen, der gør mailen unik. Modtageren lægges til, så hver modtager højst får mailen én gang. Null: ingen dedup.</summary>
    public string? DedupKey { get; set; }

    /// <summary>Hvornår mailen tidligst må sendes. Null: nu.</summary>
    public DateTime? DueAt { get; set; }
}

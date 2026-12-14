using keymaster.Data.Models;
using keymaster.Repositories.NotificationJobs.Dtos;

namespace keymaster.Managers.Notifications.Dtos;

/// <summary>En nøgles påmindelser: hvilken regel der gælder, om nøglen kan få påmindelser, og trinnene.</summary>
public class KeyExpiryPlanDto
{
    public Guid KeyId { get; set; }
    public Guid ServiceId { get; set; }
    public DateTime? ExpiresAt { get; set; }

    /// <summary>Den regel, der gælder: nøglens egen, servicens eller den globale.</summary>
    public NotificationProfileScope RuleScope { get; set; }
    public bool RuleEnabled { get; set; }

    /// <summary>Hvorfor der ikke sendes påmindelser, eller null, når de sendes.</summary>
    public string? NoRemindersReason { get; set; }

    /// <summary>Synkroniseringen fejler, så udløbet er det sidst kendte, og driftsteamet får også påmindelserne.</summary>
    public bool KeysStale { get; set; }

    public List<KeyExpiryPlanStepDto> Steps { get; set; } = [];

    /// <summary>De seneste mails om nøglen (påmindelser og nøglehændelser), nyeste først, højst NotificationManager.KeyMailsShown.</summary>
    public List<NotificationJobDto> Mails { get; set; } = [];
}

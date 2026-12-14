using keymaster.Repositories.NotificationProfiles.Dtos;

namespace keymaster.Managers.Notifications.Dtos;

/// <summary>Siden Regler: den globale regel og de services og nøgler, der har deres egen.</summary>
public class NotificationRulesOverviewDto
{
    public NotificationProfileDto Global { get; set; } = new();

    /// <summary>Overskrivninger for services og nøgler, brugeren har adgang til, sorteret efter service og nøgle.</summary>
    public List<NotificationProfileDto> Overrides { get; set; } = [];
}

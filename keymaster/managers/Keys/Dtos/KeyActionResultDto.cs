using keymaster.Services.KeyController;

namespace keymaster.Managers.Keys.Dtos;

/// <summary>Resultatet af en handling på en nøgle. Message er redigeret og kan vises.</summary>
public class KeyActionResultDto
{
    public KeyActionStatus Status { get; set; }
    public string Message { get; set; } = string.Empty;

    /// <summary>Nøglens id i KeyMaster (RemoteKeys.Id), når den findes.</summary>
    public Guid? KeyId { get; set; }

    public Guid? ServiceId { get; set; }
    public string? KeyName { get; set; }

    /// <summary>Udfaldet af kaldet til KeyController, når der blev kaldt.</summary>
    public KeyControllerOutcome? Outcome { get; set; }

    /// <summary>
    /// Den rå nøgle efter Opret og Rotér, der skal vises én gang. Null for systemnøgler, hvis værdi kun gemmes i secret store.
    /// </summary>
    public KeySecret? Secret { get; set; }

    public bool IsSuccess => Status == KeyActionStatus.Succeeded;
}

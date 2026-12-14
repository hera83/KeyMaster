using keymaster.Services.KeyController;

namespace keymaster.Managers.KeySync.Dtos;

/// <summary>Resultatet af én synkronisering. Message er redigeret og kan vises.</summary>
public class KeySyncResultDto
{
    public KeySyncStatus Status { get; set; }

    /// <summary>Udfaldet af kaldet til KeyController, når der blev kaldt.</summary>
    public KeyControllerOutcome? Outcome { get; set; }

    public string Message { get; set; } = string.Empty;
    public Guid? SyncRunId { get; set; }
    public int KeyCount { get; set; }
    public int Added { get; set; }
    public int Updated { get; set; }
    public int Removed { get; set; }

    /// <summary>Handlinger med ukendt udfald, som synkroniseringen afstemte.</summary>
    public int Reconciled { get; set; }
}

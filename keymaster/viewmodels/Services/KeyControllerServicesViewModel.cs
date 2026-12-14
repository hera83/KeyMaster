namespace keymaster.ViewModels.Services;

/// <summary>Servicens side, fanen KeyController: forbindelse, Master Key, seneste test og synkronisering.</summary>
public class KeyControllerServicesViewModel
{
    public ServiceHeaderViewModel Header { get; set; } = new();
    public string? Url { get; set; }
    public string ContractText { get; set; } = string.Empty;
    public List<CapabilityViewModel> Capabilities { get; set; } = [];

    public string StatusText { get; set; } = string.Empty;
    public string StatusTone { get; set; } = "gray";
    public string StatusDescription { get; set; } = string.Empty;

    public DateTime? MasterKeyChangedAt { get; set; }
    public DateTime? MasterKeyValidatedAt { get; set; }

    /// <summary>Seneste test, eller null, hvis Master Key aldrig er testet.</summary>
    public ConnectionTestViewModel? Test { get; set; }

    /// <summary>Master Key er skiftet efter seneste test, så testen gælder den gamle værdi.</summary>
    public bool TestIsOutdated { get; set; }

    public DateTime? KeysSyncedAt { get; set; }
    public DateTime? KeysSyncAttemptedAt { get; set; }
    public bool IsStale { get; set; }
    public int KeyCount { get; set; }
    public int ActiveKeyCount { get; set; }
    public int RemovedKeyCount { get; set; }
    public string IntervalText { get; set; } = string.Empty;
    public List<SyncRunViewModel> RecentRuns { get; set; } = [];

    /// <summary>Administrator, og servicen er ikke arkiveret.</summary>
    public bool CanTest { get; set; }

    /// <summary>Administrator eller API-administrator, og servicen er aktiv.</summary>
    public bool CanSync { get; set; }

    /// <summary>Rollen må synkronisere, men servicen er ikke aktiv. Knappen vises deaktiveret med en forklaring.</summary>
    public string? SyncUnavailableReason { get; set; }

    public bool CanChangeMasterKey { get; set; }
}

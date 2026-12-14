using keymaster.Services.KeyController;

namespace keymaster.Managers.KeySync.Dtos;

/// <summary>Resultatet af en test af Master Key. Message er redigeret og kan vises.</summary>
public class MasterKeyTestResultDto
{
    public MasterKeyTestStatus Status { get; set; }
    public KeyControllerOutcome? Outcome { get; set; }
    public string Message { get; set; } = string.Empty;
    public int? KeyCount { get; set; }

    /// <summary>Servicen var en Kladde og blev aktiv.</summary>
    public bool Activated { get; set; }

    /// <summary>Den første synkronisering efter aktivering, ellers null.</summary>
    public KeySyncResultDto? Sync { get; set; }
}

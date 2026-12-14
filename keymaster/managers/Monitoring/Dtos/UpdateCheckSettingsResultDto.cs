namespace keymaster.Managers.Monitoring.Dtos;

public sealed class UpdateCheckSettingsResultDto
{
    public UpdateCheckSettingsResult Result { get; init; }

    /// <summary>Valideringsfejl (feltnavn og dansk tekst), når Result er Invalid.</summary>
    public List<(string Field, string Message)> Errors { get; init; } = [];
}

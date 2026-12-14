namespace keymaster.Managers.Monitoring.Dtos;

/// <summary>En forfalden kontrol og dens service (baggrundsjobbet kører en services kontroller efter hinanden).</summary>
public sealed record DueCheckDto(Guid CheckId, Guid ServiceId);

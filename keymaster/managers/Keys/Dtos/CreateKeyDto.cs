namespace keymaster.Managers.Keys.Dtos;

/// <summary>En ny nøgle på en service.</summary>
public class CreateKeyDto : KeyFieldsDto
{
    public Guid ServiceId { get; set; }
}

namespace keymaster.Services.KeyController.Dtos.Keys;

/// <summary>Body til Update. Overskriver alle felter, så kalderen skal sende de nuværende værdier for felter, der ikke ændres.</summary>
public class UpdateKeyRequestDto
{
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string? ContactName { get; set; }
    public string? ContactNote { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

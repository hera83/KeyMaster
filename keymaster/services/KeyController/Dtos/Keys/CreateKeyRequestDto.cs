namespace keymaster.Services.KeyController.Dtos.Keys;

/// <summary>Body til Create. Navnet er påkrævet (højst 200 tegn) i standarden.</summary>
public class CreateKeyRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string? ContactName { get; set; }
    public string? ContactNote { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

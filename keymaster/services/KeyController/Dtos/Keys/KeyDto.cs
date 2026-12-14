namespace keymaster.Services.KeyController.Dtos.Keys;

/// <summary>En nøgle, som KeyController viser den (GetAll, GetById og Update). Indeholder kun preview, aldrig nøglen.</summary>
public class KeyDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string KeyPreview { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string? ContactName { get; set; }
    public string? ContactNote { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? RolledOverAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

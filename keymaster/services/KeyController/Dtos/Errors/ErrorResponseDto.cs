namespace keymaster.Services.KeyController.Dtos.Errors;

/// <summary>Standardens fejlformat: ProblemDetails (RFC 9457).</summary>
public class ErrorResponseDto
{
    public string? Type { get; set; }
    public string? Title { get; set; }
    public int? Status { get; set; }
    public string? Detail { get; set; }
}

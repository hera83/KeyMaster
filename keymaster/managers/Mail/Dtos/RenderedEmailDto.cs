namespace keymaster.Managers.Mail.Dtos;

/// <summary>En færdigt renderet mail: emne uden linjeskift, tekstudgave og HTML-udgave lavet ud fra teksten.</summary>
public class RenderedEmailDto
{
    public string Subject { get; set; } = string.Empty;
    public string TextBody { get; set; } = string.Empty;
    public string HtmlBody { get; set; } = string.Empty;
}

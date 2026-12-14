namespace keymaster.Data.Models;

/// <summary>
/// En e-mailskabelon: emne og indhold som ren tekst med {{variabler}}. HTML-udgaven laves ud fra teksten ved afsendelse, så
/// skabelonen aldrig indeholder HTML. Version tælles op ved hver ændring og gemmes på hver mail, der er lavet med den.
/// </summary>
public class EmailTemplate : EntityBase
{
    public EmailTemplateType Type { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public int Version { get; set; } = 1;
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
}

using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Hvilken slags forbruger der bruger nøglerne. Gemmes som tekst.</summary>
public enum ConsumerType
{
    [Display(Name = "Applikation")]
    Application,

    [Display(Name = "Integration")]
    Integration,

    [Display(Name = "Person")]
    Person,

    [Display(Name = "AI-agent")]
    AiAgent
}

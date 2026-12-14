using System.ComponentModel.DataAnnotations;

namespace keymaster.Infrastructure.Outbound;

/// <summary>Validerer værten i en tilladt destination med DestinationPattern. Tom er gyldig: brug [Required].</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class DestinationPatternAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not string text || string.IsNullOrWhiteSpace(text))
        {
            return ValidationResult.Success;
        }

        return DestinationPattern.TryParse(text, out _, out var error)
            ? ValidationResult.Success
            : new ValidationResult(error, [validationContext.MemberName!]);
    }
}

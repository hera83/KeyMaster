using System.ComponentModel.DataAnnotations;

namespace keymaster.Infrastructure.Outbound;

/// <summary>Validerer en adresse til udgående kald med OutboundUrl (kun http/https, ingen brugernavn eller adgangskode). Tom er gyldig: brug [Required].</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class OutboundUrlAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not string text || string.IsNullOrWhiteSpace(text))
        {
            return ValidationResult.Success;
        }

        var error = OutboundUrl.Validate(text, out _);
        return error is null ? ValidationResult.Success : new ValidationResult(error, [validationContext.MemberName!]);
    }
}

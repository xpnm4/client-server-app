using System.ComponentModel.DataAnnotations;
using EventHub.Application.Validation;

namespace EventHub.Application.DTOs;

public sealed class RegisterRequest : IValidatableObject
{
    [Required, EmailAddress, MaxLength(320)]
    public string Email { get; init; } = string.Empty;

    [Required, Password]
    public string Password { get; init; } = string.Empty;

    [Required, MaxLength(100)]
    public string FirstName { get; init; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; init; } = string.Empty;

    public string? DisplayName { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DisplayName is not null && (string.IsNullOrWhiteSpace(DisplayName) || DisplayName.Trim().Length > 80))
            yield return new ValidationResult("DisplayName must contain 1 to 80 characters.", [nameof(DisplayName)]);
    }
}

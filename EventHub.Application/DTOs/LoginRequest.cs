using System.ComponentModel.DataAnnotations;
using EventHub.Application.Validation;

namespace EventHub.Application.DTOs;

public sealed class LoginRequest
{
    [Required, EmailAddress, MaxLength(320)]
    public string Email { get; init; } = string.Empty;

    [Required, Password]
    public string Password { get; init; } = string.Empty;
}

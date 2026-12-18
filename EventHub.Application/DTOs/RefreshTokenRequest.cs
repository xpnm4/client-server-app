using System.ComponentModel.DataAnnotations;

namespace EventHub.Application.DTOs;

public sealed class RefreshTokenRequest
{
    [Required, MaxLength(256)]
    public string RefreshToken { get; init; } = string.Empty;
}

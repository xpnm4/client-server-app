using System.ComponentModel.DataAnnotations;

namespace EventHub.Application.DTOs;

public sealed class CreateRegistrationRequest
{
    [Required, MaxLength(100)]
    public string AttendeeName { get; init; } = string.Empty;

    [Required, EmailAddress, MaxLength(320)]
    public string AttendeeEmail { get; init; } = string.Empty;
}

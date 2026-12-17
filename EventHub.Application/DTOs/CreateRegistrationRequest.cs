namespace EventHub.Application.DTOs;

public sealed class CreateRegistrationRequest
{
    public string AttendeeName { get; init; } = string.Empty;
    public string AttendeeEmail { get; init; } = string.Empty;
}

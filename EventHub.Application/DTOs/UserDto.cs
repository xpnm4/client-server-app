namespace EventHub.Application.DTOs;

public sealed record UserDto(Guid Id, string Email, string FirstName, string LastName, string DisplayName, IReadOnlyList<string> Roles);

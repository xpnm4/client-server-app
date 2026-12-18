namespace EventHub.Application.DTOs;

public sealed record CurrentUserDto(string Id, string Email, string[] Roles, string[] Authorities);

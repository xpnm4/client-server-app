namespace EventHub.Application.DTOs;

public sealed record TokenResponse(string AccessToken, int ExpiresIn);

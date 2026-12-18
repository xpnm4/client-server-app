namespace EventHub.Application.DTOs;

public sealed record TokenResponse(string AccessToken, string RefreshToken, int ExpiresIn);

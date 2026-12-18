namespace EventHub.Application.DTOs;

public sealed record AccessTokenResult(string AccessToken, int ExpiresIn);

namespace EventHub.Application.Exceptions;

public sealed class InvalidRefreshTokenException() : Exception("Invalid or expired refresh token.");

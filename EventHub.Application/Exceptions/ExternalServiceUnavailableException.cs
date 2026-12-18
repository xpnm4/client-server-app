namespace EventHub.Application.Exceptions;

public sealed class ExternalServiceUnavailableException(string message) : Exception(message);

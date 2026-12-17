namespace EventHub.Domain.Exceptions;

public sealed class ValidationException(string message) : Exception(message);

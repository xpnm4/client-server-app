namespace EventHub.Application.Exceptions;

public sealed class EventAlreadyStartedException(int eventId)
    : Exception($"Registration is closed: event '{eventId}' has already started.")
{
    public int EventId { get; } = eventId;
}

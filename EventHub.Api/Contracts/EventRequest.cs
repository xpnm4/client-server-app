namespace EventHub.Api.Contracts;

public sealed record EventRequest(string Title, string? Description, string Location, DateTimeOffset Date, int Capacity);

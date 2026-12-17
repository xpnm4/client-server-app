namespace EventHub.Application.DTOs;

public sealed record EventRequest(string Title, string? Description, string Location, DateTimeOffset Date, int Capacity, string Organizer, int CategoryId);

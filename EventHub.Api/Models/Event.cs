namespace EventHub.Api.Models;

public sealed record Event(int Id, string Title, string? Description, string Location, DateTimeOffset Date, int Capacity);

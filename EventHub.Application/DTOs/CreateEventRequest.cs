using System.ComponentModel.DataAnnotations;
using EventHub.Application.Validation;

namespace EventHub.Application.DTOs;

public sealed class CreateEventRequest
{
    [Required, MaxLength(200)]
    public string Title { get; init; } = string.Empty;

    [MaxLength(4_000)]
    public string? Description { get; init; }

    [Required, MaxLength(500)]
    public string Location { get; init; } = string.Empty;

    [FutureDate]
    public DateTimeOffset Date { get; init; }

    [Range(1, 10_000)]
    public int Capacity { get; init; }

    [Required, MaxLength(100)]
    public string Organizer { get; init; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int CategoryId { get; init; }
}

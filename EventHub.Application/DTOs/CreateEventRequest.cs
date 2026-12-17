using System.ComponentModel.DataAnnotations;
using EventHub.Application.Validation;

namespace EventHub.Application.DTOs;

/// <summary>Дані для створення або оновлення події.</summary>
public sealed class CreateEventRequest
{
    /// <summary>Назва події.</summary>
    /// <example>ASP.NET Core Meetup</example>
    [Required, MaxLength(200)]
    public string Title { get; init; } = string.Empty;

    /// <summary>Опис події, необов'язковий.</summary>
    /// <example>Зустріч про веб API</example>
    [MaxLength(4_000)]
    public string? Description { get; init; }

    /// <summary>Місце проведення.</summary>
    /// <example>Kyiv</example>
    [Required, MaxLength(500)]
    public string Location { get; init; } = string.Empty;

    /// <summary>Початок події в UTC, має бути в майбутньому.</summary>
    /// <example>2027-05-10T15:00:00Z</example>
    [FutureDate]
    public DateTimeOffset Date { get; init; }

    /// <summary>Кількість місць, від 1 до 10000.</summary>
    /// <example>50</example>
    [Range(1, 10_000)]
    public int Capacity { get; init; }

    /// <summary>Організатор.</summary>
    /// <example>Ivan</example>
    [Required, MaxLength(100)]
    public string Organizer { get; init; } = string.Empty;

    /// <summary>Ідентифікатор наявної категорії (1 — Meetups, 2 — Workshops).</summary>
    /// <example>1</example>
    [Range(1, int.MaxValue)]
    public int CategoryId { get; init; }
}

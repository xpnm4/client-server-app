namespace EventHub.Application.DTOs;

/// <summary>Сторінка результатів.</summary>
/// <param name="Items">Елементи поточної сторінки.</param>
/// <param name="TotalCount">Кількість елементів після фільтрів.</param>
/// <param name="Page">Номер сторінки, з 1.</param>
/// <param name="PageSize">Розмір сторінки.</param>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);

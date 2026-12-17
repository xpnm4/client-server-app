using System.ComponentModel.DataAnnotations;

namespace EventHub.Application.DTOs;

/// <summary>Параметри списку подій.</summary>
public sealed class EventQueryParameters : IValidatableObject
{
    /// <summary>Номер сторінки, з 1.</summary>
    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    /// <summary>Розмір сторінки, від 1 до 100.</summary>
    [Range(1, 100)]
    public int PageSize { get; init; } = 20;

    /// <summary>Фільтр за категорією.</summary>
    public int? CategoryId { get; init; }
    /// <summary>Події з цієї дати (включно).</summary>
    public DateOnly? DateFrom { get; init; }
    /// <summary>Події до цієї дати (включно).</summary>
    public DateOnly? DateTo { get; init; }

    /// <summary>Пошук у назві без урахування регістру.</summary>
    [MaxLength(100)]
    public string? Search { get; init; }

    /// <summary>Точний збіг місця без урахування регістру.</summary>
    [MaxLength(100)]
    public string? Location { get; init; }

    /// <summary>Поле сортування: date або title.</summary>
    [RegularExpression("^(date|title)$")]
    public string SortBy { get; init; } = "date";

    /// <summary>Напрям: asc або desc.</summary>
    [RegularExpression("^(asc|desc)$")]
    public string Order { get; init; } = "asc";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DateFrom > DateTo)
            yield return new ValidationResult("DateFrom must be earlier than or equal to DateTo.", [nameof(DateFrom), nameof(DateTo)]);
    }
}

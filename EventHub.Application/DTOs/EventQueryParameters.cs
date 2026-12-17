using System.ComponentModel.DataAnnotations;

namespace EventHub.Application.DTOs;

public sealed class EventQueryParameters : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;

    public int? CategoryId { get; init; }
    public DateOnly? DateFrom { get; init; }
    public DateOnly? DateTo { get; init; }

    [MaxLength(100)]
    public string? Search { get; init; }

    [MaxLength(100)]
    public string? Location { get; init; }

    [RegularExpression("^(date|title)$")]
    public string SortBy { get; init; } = "date";

    [RegularExpression("^(asc|desc)$")]
    public string Order { get; init; } = "asc";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DateFrom > DateTo)
            yield return new ValidationResult("DateFrom must be earlier than or equal to DateTo.", [nameof(DateFrom), nameof(DateTo)]);
    }
}

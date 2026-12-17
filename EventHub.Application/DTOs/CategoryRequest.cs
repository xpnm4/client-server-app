using System.ComponentModel.DataAnnotations;

namespace EventHub.Application.DTOs;

/// <summary>Дані для створення або перейменування категорії.</summary>
public sealed class CategoryRequest
{
    /// <summary>Унікальна назва категорії, до 100 символів.</summary>
    /// <example>Conferences</example>
    [Required, MaxLength(100)]
    public string Name { get; init; } = string.Empty;
}

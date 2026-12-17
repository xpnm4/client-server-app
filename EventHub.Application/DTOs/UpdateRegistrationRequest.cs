using System.ComponentModel.DataAnnotations;

namespace EventHub.Application.DTOs;

/// <summary>Дані для оновлення реєстрації.</summary>
public sealed class UpdateRegistrationRequest
{
    /// <summary>Ім'я відвідувача, до 100 символів.</summary>
    /// <example>Olena Koval</example>
    [Required, MaxLength(100)]
    public string AttendeeName { get; init; } = string.Empty;

    /// <summary>Новий стан реєстрації: pending, confirmed або cancelled.</summary>
    /// <example>confirmed</example>
    [Required, RegularExpression("^(pending|confirmed|cancelled)$")]
    public string Status { get; init; } = "pending";
}

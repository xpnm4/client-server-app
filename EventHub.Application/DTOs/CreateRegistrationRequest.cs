using System.ComponentModel.DataAnnotations;

namespace EventHub.Application.DTOs;

/// <summary>Дані для реєстрації відвідувача на подію.</summary>
public sealed class CreateRegistrationRequest
{
    /// <summary>Ім'я відвідувача. Пробіли на початку й у кінці прибираються.</summary>
    /// <example>Olena Koval</example>
    [Required, MaxLength(100)]
    public string AttendeeName { get; init; } = string.Empty;

    /// <summary>Email відвідувача. Зберігається в нижньому регістрі, один email на подію лише один раз.</summary>
    /// <example>olena@example.com</example>
    [Required, EmailAddress, MaxLength(320)]
    public string AttendeeEmail { get; init; } = string.Empty;
}

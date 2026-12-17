namespace EventHub.Application.DTOs;

/// <summary>Реєстрація відвідувача.</summary>
/// <param name="Id">Ідентифікатор реєстрації.</param>
/// <param name="EventId">Ідентифікатор події.</param>
/// <param name="AttendeeName">Ім'я відвідувача.</param>
/// <param name="AttendeeEmail">Email відвідувача в нижньому регістрі.</param>
/// <param name="Status">Стан: pending, confirmed або cancelled.</param>
/// <param name="RegisteredAt">Час реєстрації в UTC.</param>
public sealed record RegistrationDto(int Id, int EventId, string AttendeeName, string AttendeeEmail, string Status, DateTimeOffset RegisteredAt);

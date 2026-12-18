namespace EventHub.Application.DTOs;

/// <summary>Повна інформація про подію без особистих даних учасників.</summary>
/// <param name="Id">Ідентифікатор події.</param>
/// <param name="Title">Назва.</param>
/// <param name="Description">Опис, може бути відсутній.</param>
/// <param name="Location">Місце проведення.</param>
/// <param name="Latitude">Широта або null, якщо координати не знайдено.</param>
/// <param name="Longitude">Довгота або null, якщо координати не знайдено.</param>
/// <param name="Date">Початок події в UTC.</param>
/// <param name="Capacity">Кількість місць.</param>
/// <param name="Organizer">Організатор.</param>
/// <param name="CategoryId">Ідентифікатор категорії.</param>
/// <param name="CategoryName">Назва категорії.</param>
/// <param name="CreatedAt">Час створення в UTC.</param>
/// <param name="CoverImageUrl">Адреса обкладинки або null, якщо її немає.</param>
/// <param name="OrganizerId">ID акаунта організатора або null для старих подій.</param>
/// <param name="RegistrationCount">Кількість активних реєстрацій.</param>
public sealed record EventDetailDto(int Id, string Title, string? Description, string Location, double? Latitude, double? Longitude, DateTimeOffset Date, int Capacity, string Organizer, int CategoryId, string CategoryName, DateTimeOffset CreatedAt, string? CoverImageUrl, Guid? OrganizerId, int RegistrationCount);

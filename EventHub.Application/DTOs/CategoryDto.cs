namespace EventHub.Application.DTOs;

/// <summary>Категорія подій.</summary>
/// <param name="Id">Ідентифікатор категорії.</param>
/// <param name="Name">Назва категорії.</param>
/// <param name="EventCount">Кількість подій у категорії.</param>
public sealed record CategoryDto(int Id, string Name, int EventCount);

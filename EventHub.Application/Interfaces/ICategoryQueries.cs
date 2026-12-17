using EventHub.Application.DTOs;

namespace EventHub.Application.Interfaces;

public interface ICategoryQueries
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<CategoryDto?> GetByIdAsync(int id, CancellationToken cancellationToken);
}

using EventHub.Domain.Entities;

namespace EventHub.Domain.Interfaces;

public interface IEventRepository
{
    Task<Event?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task AddAsync(Event eventItem, CancellationToken cancellationToken);
    Task<bool> UpdateAsync(Event eventItem, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
    Task<bool> UpdateCoverAsync(int id, string? coverImagePath, CancellationToken cancellationToken);
    Task<bool> CategoryExistsAsync(int categoryId, CancellationToken cancellationToken);
}

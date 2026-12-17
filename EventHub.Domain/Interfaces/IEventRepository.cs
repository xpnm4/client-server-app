using EventHub.Domain.Entities;

namespace EventHub.Domain.Interfaces;

public interface IEventRepository
{
    Task<IReadOnlyList<Event>> GetAllAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<Event>> SearchAsync(string title, CancellationToken cancellationToken);
    Task<Event?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task AddAsync(Event eventItem, CancellationToken cancellationToken);
    Task<bool> UpdateAsync(Event eventItem, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
}

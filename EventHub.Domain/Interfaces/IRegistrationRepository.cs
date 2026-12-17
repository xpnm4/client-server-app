using EventHub.Domain.Entities;

namespace EventHub.Domain.Interfaces;

public interface IRegistrationRepository
{
    Task<bool> ExistsAsync(int eventId, string email, CancellationToken cancellationToken);
    Task<int> CountActiveByEventIdAsync(int eventId, CancellationToken cancellationToken);
    Task<Registration?> GetByIdAsync(int eventId, int id, CancellationToken cancellationToken);
    Task AddAsync(Registration registration, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
    Task DeleteAsync(Registration registration, CancellationToken cancellationToken);
}

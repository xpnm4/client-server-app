using EventHub.Domain.Entities;

namespace EventHub.Domain.Interfaces;

public interface IRegistrationRepository
{
    Task<bool> ExistsAsync(int eventId, string email, CancellationToken cancellationToken);
    Task<int> CountActiveByEventIdAsync(int eventId, CancellationToken cancellationToken);
    Task AddAsync(Registration registration, CancellationToken cancellationToken);
}

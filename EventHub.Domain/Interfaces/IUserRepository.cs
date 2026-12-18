using EventHub.Domain.Entities;

namespace EventHub.Domain.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task SetOrganizerAsync(Guid id, bool granted, CancellationToken cancellationToken = default);
    Task<bool> GrantAdminAsync(string normalizedEmail, CancellationToken cancellationToken = default);
}

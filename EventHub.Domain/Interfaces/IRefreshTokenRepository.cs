using EventHub.Domain.Entities;

namespace EventHub.Domain.Interfaces;

public interface IRefreshTokenRepository
{
    Task AddAsync(RefreshToken token, CancellationToken cancellationToken = default);
    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task RevokeAsync(string tokenHash, Guid userId, CancellationToken cancellationToken = default);
}

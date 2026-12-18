using System.Security.Cryptography;
using System.Text;
using EventHub.Application.DTOs;
using EventHub.Application.Exceptions;
using EventHub.Application.Interfaces;
using EventHub.Domain.Entities;
using EventHub.Domain.Exceptions;
using EventHub.Domain.Interfaces;

namespace EventHub.Application.Services;

public sealed class AuthService(IUserRepository userRepository, IJwtTokenService jwtTokenService, IRefreshTokenRepository refreshTokenRepository)
{
    private static readonly string DummyPasswordHash = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString("N"), workFactor: 12);

    public async Task<UserDto> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await userRepository.GetByEmailAsync(email, cancellationToken) is not null)
            throw new ConflictException("An account with this email already exists.");

        var user = new User
        {
            Email = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            DisplayName = request.DisplayName?.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: 12),
            Roles = [new() { Role = UserRole.Attendee }]
        };
        await userRepository.AddAsync(user, cancellationToken);
        return ToDto(user);
    }

    public async Task<TokenResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await userRepository.GetByEmailAsync(email, cancellationToken);
        var passwordMatches = BCrypt.Net.BCrypt.Verify(request.Password, user?.PasswordHash ?? DummyPasswordHash);
        if (user is null || !passwordMatches)
            throw new InvalidCredentialsException();

        var (rawToken, storedToken) = CreateRefreshToken(user.Id);
        var response = CreateTokenResponse(user, rawToken);
        await refreshTokenRepository.AddAsync(storedToken, cancellationToken);
        return response;
    }

    public async Task<TokenResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        var storedToken = await refreshTokenRepository.GetByHashAsync(HashToken(request.RefreshToken), cancellationToken);
        if (storedToken is null || storedToken.IsRevoked || storedToken.ExpiresAt <= DateTimeOffset.UtcNow)
            throw new InvalidRefreshTokenException();

        var (rawToken, replacement) = CreateRefreshToken(storedToken.UserId);
        var response = CreateTokenResponse(storedToken.User, rawToken);
        storedToken.IsRevoked = true;
        await refreshTokenRepository.AddAsync(replacement, cancellationToken);
        return response;
    }

    public Task LogoutAsync(Guid userId, RefreshTokenRequest request, CancellationToken cancellationToken = default) =>
        refreshTokenRepository.RevokeAsync(HashToken(request.RefreshToken), userId, cancellationToken);

    private TokenResponse CreateTokenResponse(User user, string refreshToken)
    {
        var access = jwtTokenService.GenerateAccessToken(user);
        return new TokenResponse(access.AccessToken, refreshToken, access.ExpiresIn);
    }

    private static (string RawToken, RefreshToken StoredToken) CreateRefreshToken(Guid userId)
    {
        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var now = DateTimeOffset.UtcNow;
        return (rawToken, new RefreshToken { TokenHash = HashToken(rawToken), UserId = userId, CreatedAt = now, ExpiresAt = now.AddDays(30) });
    }

    private static string HashToken(string rawToken) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));

    private static UserDto ToDto(User user) =>
        new(user.Id, user.Email, user.FirstName, user.LastName, user.DisplayName ?? $"{user.FirstName} {user.LastName}",
            user.Roles.Select(assignment => assignment.Role.ToString()).OrderBy(role => role).ToArray());
}

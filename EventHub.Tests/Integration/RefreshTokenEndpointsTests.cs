using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EventHub.Application.DTOs;
using EventHub.Tests.Integration.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
public sealed class RefreshTokenEndpointsTests(EventHubWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    private async Task<TokenResponse> LoginAsync(string email = "student16@test.com")
    {
        await Client.PostAsJsonAsync("/auth/register", new RegisterRequest { Email = email, Password = "Passw0rd123", FirstName = "Olena", LastName = "Koval" });
        var response = await Client.PostAsJsonAsync("/auth/login", new LoginRequest { Email = email, Password = "Passw0rd123" });
        return (await response.Content.ReadFromJsonAsync<TokenResponse>())!;
    }

    private Task<HttpResponseMessage> RefreshAsync(string token) =>
        Client.PostAsJsonAsync("/auth/refresh", new RefreshTokenRequest { RefreshToken = token });

    private async Task<HttpResponseMessage> LogoutAsync(string? accessToken, string refreshToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/auth/logout") { Content = JsonContent.Create(new RefreshTokenRequest { RefreshToken = refreshToken }) };
        if (accessToken is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return await Client.SendAsync(request);
    }

    [Fact]
    public async Task Login_ReturnsPair_AndStoresOnlyHash()
    {
        var pair = await LoginAsync();
        var stored = await Factory.ExecuteDbContextAsync(db => db.RefreshTokens.SingleAsync());

        Assert.Equal(900, pair.ExpiresIn);
        Assert.False(string.IsNullOrEmpty(pair.AccessToken));
        Assert.False(string.IsNullOrEmpty(pair.RefreshToken));
        Assert.Equal(64, stored.TokenHash.Length);
        Assert.NotEqual(pair.RefreshToken, stored.TokenHash);
        Assert.False(stored.IsRevoked);
    }

    [Fact]
    public async Task Refresh_RotatesPair_AndOldTokenIsRejected()
    {
        var first = await LoginAsync();
        var response = await RefreshAsync(first.RefreshToken);
        var second = await response.Content.ReadFromJsonAsync<TokenResponse>();
        var again = await RefreshAsync(first.RefreshToken);
        var meWithRefresh = await LogoutAsync(first.RefreshToken, second!.RefreshToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl!.ToString());
        Assert.NotEqual(first.RefreshToken, second.RefreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, again.StatusCode);
        Assert.Contains("Invalid or expired refresh token.", await again.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, meWithRefresh.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await RefreshAsync(second.RefreshToken)).StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("unknown-token")]
    public async Task Refresh_BadToken_IsRejected(string token)
    {
        var response = await RefreshAsync(token);
        Assert.Equal(token == "" ? HttpStatusCode.BadRequest : HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_ExpiredToken_IsRejected()
    {
        var pair = await LoginAsync();
        await Factory.ExecuteDbContextAsync(db => db.RefreshTokens.ExecuteUpdateAsync(s => s.SetProperty(t => t.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(-1))));
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(pair.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task Refresh_Concurrent_OnlyOneSucceeds()
    {
        var pair = await LoginAsync();
        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => RefreshAsync(pair.RefreshToken)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.All(responses.Where(r => r.StatusCode != HttpStatusCode.OK), r => Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode));
        Assert.Equal(1, await Factory.ExecuteDbContextAsync(db => db.RefreshTokens.CountAsync(t => !t.IsRevoked)));
    }

    [Fact]
    public async Task Logout_RevokesOnlyOwnSession()
    {
        var first = await LoginAsync();
        var second = await LoginAsync();
        var stranger = await LoginAsync("stranger@test.com");

        var noBearer = await LogoutAsync(null, first.RefreshToken);
        var foreign = await LogoutAsync(stranger.AccessToken, first.RefreshToken);
        var logout = await LogoutAsync(first.AccessToken, first.RefreshToken);
        var repeat = await LogoutAsync(first.AccessToken, first.RefreshToken);

        Assert.Equal(HttpStatusCode.Unauthorized, noBearer.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, foreign.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, repeat.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(first.RefreshToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await RefreshAsync(second.RefreshToken)).StatusCode);
    }
}

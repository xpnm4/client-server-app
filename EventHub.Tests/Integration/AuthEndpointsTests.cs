using System.Net;
using System.Net.Http.Json;
using EventHub.Application.DTOs;
using EventHub.Tests.Integration.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
public sealed class AuthEndpointsTests(EventHubWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    private static RegisterRequest NewUser(string email = "ivan@test.com", string password = "Passw0rd123", string? displayName = null) =>
        new() { Email = email, Password = password, FirstName = "Ivan", LastName = "Ponomarchuk", DisplayName = displayName };

    [Fact]
    public async Task Register_CreatesAttendeeWithHashedPassword()
    {
        var response = await Client.PostAsJsonAsync("/auth/register", NewUser());
        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        var hash = await Factory.ExecuteDbContextAsync(db => db.Users.Select(u => u.PasswordHash).SingleAsync());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(["Attendee"], user!.Roles);
        Assert.Equal("Ivan Ponomarchuk", user.DisplayName);
        Assert.StartsWith("$2", hash);
        Assert.DoesNotContain("Passw0rd123", hash);
    }

    [Fact]
    public async Task Register_WithDisplayName_SavesIt()
    {
        var response = await Client.PostAsJsonAsync("/auth/register", NewUser(displayName: "  Vanya  "));
        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        var blank = await Client.PostAsJsonAsync("/auth/register", NewUser("other@test.com", displayName: "   "));

        Assert.Equal("Vanya", user!.DisplayName);
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsConflict()
    {
        await Client.PostAsJsonAsync("/auth/register", NewUser());
        var response = await Client.PostAsJsonAsync("/auth/register", NewUser("IVAN@test.com"));
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("short1A")]
    [InlineData("alllowercase1")]
    [InlineData("NoDigitsHere")]
    public async Task Register_WeakPassword_ReturnsBadRequest(string password)
    {
        var response = await Client.PostAsJsonAsync("/auth/register", NewUser(password: password));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_ChecksPassword()
    {
        await Client.PostAsJsonAsync("/auth/register", NewUser());
        var ok = await Client.PostAsJsonAsync("/auth/login", new LoginRequest { Email = "ivan@test.com", Password = "Passw0rd123" });
        var token = await ok.Content.ReadFromJsonAsync<TokenResponse>();
        var wrong = await Client.PostAsJsonAsync("/auth/login", new LoginRequest { Email = "ivan@test.com", Password = "Wrong12345" });
        var unknown = await Client.PostAsJsonAsync("/auth/login", new LoginRequest { Email = "nobody@test.com", Password = "Passw0rd123" });

        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(900, token!.ExpiresIn);
        Assert.Equal("no-store", ok.Headers.CacheControl!.ToString());
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
    }
}

using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using EventHub.Application.DTOs;
using EventHub.Domain.Entities;
using EventHub.Tests.Integration.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace EventHub.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
public sealed class JwtEndpointsTests(EventHubWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    private static string MakeToken(DateTime? notBefore = null, DateTime? expires = null, string issuer = "eventhub",
        string secret = EventHubWebApplicationFactory.JwtSecret, string algorithm = SecurityAlgorithms.HmacSha256)
    {
        var now = DateTime.UtcNow;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var token = new JwtSecurityToken(issuer, null,
            [new Claim("sub", Guid.NewGuid().ToString()), new Claim("email", "fake@test.com"), new Claim("role", "Attendee")],
            notBefore ?? now.AddMinutes(-1), expires ?? now.AddMinutes(10), new SigningCredentials(key, algorithm));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private async Task<HttpResponseMessage> MeAsync(string? token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/auth/me");
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await Client.SendAsync(request);
    }

    [Fact]
    public async Task Login_ReturnsTokenWithClaims_AndMeReadsThem()
    {
        var token = await SignInAsync();
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        var me = await Client.GetFromJsonAsync<CurrentUserDto>("/auth/me");
        var userId = await Factory.ExecuteDbContextAsync(db => db.Users.Select(u => u.Id).SingleAsync());

        Assert.Equal("eventhub", jwt.Issuer);
        Assert.Empty(jwt.Audiences);
        Assert.Equal(userId.ToString(), jwt.Subject);
        Assert.Equal(["Attendee"], jwt.Claims.Where(c => c.Type == "role").Select(c => c.Value));
        Assert.DoesNotContain("Passw0rd123", jwt.Payload.SerializeToJson());
        Assert.DoesNotContain("$2", jwt.Payload.SerializeToJson());
        Assert.Equal(userId.ToString(), me!.Id);
        Assert.Equal(["Attendee"], me.Roles);
    }

    [Fact]
    public async Task ProtectedRoutes_WithoutToken_ReturnUnauthorized()
    {
        var eventId = await SeedEventAsync();
        var me = await MeAsync(null);
        var garbage = await MeAsync("not-a-token");
        var create = await Client.PostAsJsonAsync("/events", new { title = "No token" });
        var register = await Client.PostAsJsonAsync($"/events/{eventId}/registrations", new { attendeeName = "A", attendeeEmail = "a@test.com" });

        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
        Assert.Equal("Bearer", me.Headers.WwwAuthenticate.Single().Scheme);
        Assert.Equal("application/problem+json", me.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.Unauthorized, garbage.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, create.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, register.StatusCode);
        Assert.Equal(1, await Factory.ExecuteDbContextAsync(db => db.Events.CountAsync()));
        Assert.Equal(0, await Factory.ExecuteDbContextAsync(db => db.Registrations.CountAsync()));
    }

    [Fact]
    public async Task BadTokens_ReturnUnauthorized()
    {
        var now = DateTime.UtcNow;
        var valid = MakeToken();
        var parts = valid.Split('.');
        var payload = Base64UrlEncoder.Decode(parts[1]).Replace("Attendee", "Admin");
        var tampered = $"{parts[0]}.{Base64UrlEncoder.Encode(payload)}.{parts[2]}";
        var unsigned = $"{Base64UrlEncoder.Encode("{\"alg\":\"none\",\"typ\":\"JWT\"}")}.{parts[1]}.";

        string[] tokens =
        [
            MakeToken(notBefore: now.AddMinutes(-20), expires: now.AddMinutes(-5)),
            MakeToken(notBefore: now.AddMinutes(5), expires: now.AddMinutes(20)),
            tampered,
            MakeToken(secret: "another-secret-key-another-secret-key-123"),
            MakeToken(issuer: "someone-else"),
            MakeToken(algorithm: SecurityAlgorithms.HmacSha512),
            unsigned
        ];

        Assert.Equal(HttpStatusCode.OK, (await MeAsync(valid)).StatusCode);
        foreach (var token in tokens)
            Assert.Equal(HttpStatusCode.Unauthorized, (await MeAsync(token)).StatusCode);
    }

    [Fact]
    public async Task RoleChangedInDatabase_OldTokenKeepsOldClaims()
    {
        var oldToken = await SignInAsync();
        await Factory.ExecuteDbContextAsync(async db =>
        {
            var user = await db.Users.Include(u => u.Roles).SingleAsync();
            user.Roles.Add(new UserRoleAssignment { Role = UserRole.Organizer });
            await db.SaveChangesAsync();
        });
        var newToken = await SignInAsync();

        var oldMe = await (await MeAsync(oldToken)).Content.ReadFromJsonAsync<CurrentUserDto>();
        var newMe = await (await MeAsync(newToken)).Content.ReadFromJsonAsync<CurrentUserDto>();

        Assert.Equal(["Attendee"], oldMe!.Roles);
        Assert.Equal(["Attendee", "Organizer"], newMe!.Roles.Order());
    }

    [Fact]
    public async Task PublicRoutes_WorkWithoutToken()
    {
        var events = await Client.GetAsync("/events");
        var register = await Client.PostAsJsonAsync("/auth/register",
            new RegisterRequest { Email = "public@test.com", Password = "Passw0rd123", FirstName = "A", LastName = "B" });

        Assert.Equal(HttpStatusCode.OK, events.StatusCode);
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
    }
}

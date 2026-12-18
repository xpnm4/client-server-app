using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EventHub.Application.DTOs;
using EventHub.Domain.Entities;
using EventHub.Tests.Integration.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
public sealed class PermissionEndpointsTests(EventHubWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    private static CreateEventRequest NewEvent(string title = "Authorization workshop") => new()
    {
        Title = title,
        Location = "Kyiv",
        Date = DateTimeOffset.UtcNow.AddDays(10),
        Capacity = 20,
        Organizer = "Olena",
        CategoryId = 1
    };

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string? token, object? body = null)
    {
        Client.DefaultRequestHeaders.Authorization = null;
        using var request = new HttpRequestMessage(method, url);
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return await Client.SendAsync(request);
    }

    private async Task<Guid> UserIdAsync(string email) =>
        await Factory.ExecuteDbContextAsync(db => db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync());

    [Fact]
    public async Task Events_OnlyOwnerOrAdminCanChange()
    {
        var attendee = await SignInAsync("attendee@test.com");
        var olena = await SignInAsync("olena@test.com", roles: UserRole.Organizer);
        var andriy = await SignInAsync("andriy@test.com", roles: UserRole.Organizer);
        var admin = await SignInAsAdminAsync();

        var anonymous = await SendAsync(HttpMethod.Post, "/events", null, NewEvent());
        var byAttendee = await SendAsync(HttpMethod.Post, "/events", attendee, NewEvent());
        var created = await SendAsync(HttpMethod.Post, "/events", olena, NewEvent());
        var eventItem = await created.Content.ReadFromJsonAsync<EventDetailDto>();
        var url = $"/events/{eventItem!.Id}";

        var byStranger = await SendAsync(HttpMethod.Put, url, andriy, NewEvent("Hacked"));
        var titleAfterStranger = await Factory.ExecuteDbContextAsync(db => db.Events.Where(e => e.Id == eventItem.Id).Select(e => e.Title).SingleAsync());
        var byOwner = await SendAsync(HttpMethod.Put, url, olena, NewEvent("Updated by owner"));
        var byAdmin = await SendAsync(HttpMethod.Put, url, admin, NewEvent("Updated by admin"));
        var deleteByOwner = await SendAsync(HttpMethod.Delete, url, olena);
        var missing = await SendAsync(HttpMethod.Put, "/events/999", olena, NewEvent());

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, byAttendee.StatusCode);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(await UserIdAsync("olena@test.com"), eventItem.OrganizerId);
        Assert.Equal(HttpStatusCode.Forbidden, byStranger.StatusCode);
        Assert.Equal("Authorization workshop", titleAfterStranger);
        Assert.Equal(HttpStatusCode.OK, byOwner.StatusCode);
        Assert.Equal(HttpStatusCode.OK, byAdmin.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, deleteByOwner.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Cover_ByStranger_IsForbiddenAndFileIsNotSaved()
    {
        var olena = await SignInAsync("olena@test.com", roles: UserRole.Organizer);
        var andriy = await SignInAsync("andriy@test.com", roles: UserRole.Organizer);
        var created = await (await SendAsync(HttpMethod.Post, "/events", olena, NewEvent())).Content.ReadFromJsonAsync<EventDetailDto>();

        var file = new ByteArrayContent([137, 80, 78, 71, 13, 10, 26, 10, 1, 2, 3]);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/events/{created!.Id}/cover") { Content = new MultipartFormDataContent { { file, "cover", "cover.png" } } };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", andriy);
        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(Factory.GetUploadedFiles());
    }

    [Fact]
    public async Task Registrations_ReadDependsOnRoleAndOwnership()
    {
        var olena = await SignInAsync("olena@test.com", roles: UserRole.Organizer);
        var andriy = await SignInAsync("andriy@test.com", roles: UserRole.Organizer);
        var first = await SignInAsync("first@test.com");
        var second = await SignInAsync("second@test.com");
        var admin = await SignInAsAdminAsync();
        var created = await (await SendAsync(HttpMethod.Post, "/events", olena, NewEvent())).Content.ReadFromJsonAsync<EventDetailDto>();
        var url = $"/events/{created!.Id}/registrations";

        var register = await SendAsync(HttpMethod.Post, url, first);
        var again = await SendAsync(HttpMethod.Post, url, first);
        await SendAsync(HttpMethod.Post, url, second);

        var own = await (await SendAsync(HttpMethod.Get, url, first)).Content.ReadFromJsonAsync<List<RegistrationDto>>();
        var byOwner = await (await SendAsync(HttpMethod.Get, url, olena)).Content.ReadFromJsonAsync<List<RegistrationDto>>();
        var byAdmin = await (await SendAsync(HttpMethod.Get, url, admin)).Content.ReadFromJsonAsync<List<RegistrationDto>>();
        var byStranger = await (await SendAsync(HttpMethod.Get, url, andriy)).Content.ReadFromJsonAsync<List<RegistrationDto>>();
        var andriyId = await UserIdAsync("andriy@test.com");
        await Factory.ExecuteDbContextAsync(db => db.Set<UserRoleAssignment>().Where(r => r.Role == UserRole.Attendee && r.UserId == andriyId).ExecuteDeleteAsync());
        var organizerOnly = await SendAsync(HttpMethod.Get, url, await SignInAsync("andriy@test.com"));
        var anonymous = await SendAsync(HttpMethod.Get, url, null);
        var publicDetail = await Client.GetStringAsync($"/events/{created.Id}");

        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("first@test.com", Assert.Single(own!).AttendeeEmail);
        Assert.Equal(2, byOwner!.Count);
        Assert.Equal(2, byAdmin!.Count);
        Assert.Empty(byStranger!);
        Assert.Equal(HttpStatusCode.Forbidden, organizerOnly.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Contains("\"registrationCount\":2", publicDetail);
        Assert.DoesNotContain("@test.com", publicDetail);
    }

    [Fact]
    public async Task Admin_ManagesOrganizerRole_AndOldTokenKeepsOldAuthorities()
    {
        var admin = await SignInAsAdminAsync();
        await Client.PostAsJsonAsync("/auth/register", new RegisterRequest { Email = "user@test.com", Password = "Passw0rd123", FirstName = "U", LastName = "Ser" });
        var login = await (await Client.PostAsJsonAsync("/auth/login", new LoginRequest { Email = "user@test.com", Password = "Passw0rd123" })).Content.ReadFromJsonAsync<TokenResponse>();
        var userId = await UserIdAsync("user@test.com");
        var url = $"/users/{userId}/roles/Organizer";

        var byUser = await SendAsync(HttpMethod.Put, url, login!.AccessToken);
        var grant = await SendAsync(HttpMethod.Put, url, admin);
        var grantAgain = await SendAsync(HttpMethod.Put, url, admin);
        var adminRole = await SendAsync(HttpMethod.Put, $"/users/{userId}/roles/Admin", admin);
        var unknown = await SendAsync(HttpMethod.Put, $"/users/{Guid.NewGuid()}/roles/Organizer", admin);
        var organizerRows = await Factory.ExecuteDbContextAsync(db => db.Set<UserRoleAssignment>().CountAsync(r => r.UserId == userId && r.Role == UserRole.Organizer));

        var oldCreate = await SendAsync(HttpMethod.Post, "/events", login.AccessToken, NewEvent());
        var refreshed = await (await Client.PostAsJsonAsync("/auth/refresh", new RefreshTokenRequest { RefreshToken = login.RefreshToken })).Content.ReadFromJsonAsync<TokenResponse>();
        var newCreate = await SendAsync(HttpMethod.Post, "/events", refreshed!.AccessToken, NewEvent());
        var revoke = await SendAsync(HttpMethod.Delete, url, admin);
        var me = await (await SendAsync(HttpMethod.Get, "/auth/me", refreshed.AccessToken)).Content.ReadFromJsonAsync<CurrentUserDto>();

        Assert.Equal(HttpStatusCode.Forbidden, byUser.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, grant.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, grantAgain.StatusCode);
        Assert.Equal(1, organizerRows);
        Assert.Equal(HttpStatusCode.BadRequest, adminRole.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, oldCreate.StatusCode);
        Assert.Equal(HttpStatusCode.Created, newCreate.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, revoke.StatusCode);
        Assert.Contains("EventsCreate", me!.Authorities);
    }

    [Fact]
    public async Task Me_ShowsDistinctAuthorities()
    {
        await SignInAsync("both@test.com", roles: UserRole.Admin);
        var me = await Client.GetFromJsonAsync<CurrentUserDto>("/auth/me");

        Assert.Equal(11, me!.Authorities.Length);
        Assert.Equal(11, me.Authorities.Distinct().Count());
    }
}

using System.Net;
using System.Net.Http.Json;
using EventHub.Application.DTOs;
using EventHub.Tests.Integration.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
public sealed class EventEndpointsTests(EventHubWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        await SignInAsAdminAsync();
    }

    private static CreateEventRequest NewEvent(string title = "Testing Meetup", int categoryId = 1) => new()
    {
        Title = title,
        Description = "Practice",
        Location = "Kyiv",
        Date = DateTimeOffset.UtcNow.AddDays(10),
        Capacity = 30,
        Organizer = "Ivan",
        CategoryId = categoryId
    };

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var response = await Client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateEvent_ReturnsCreatedWithLocationAndPersists()
    {
        var response = await Client.PostAsJsonAsync("/events", NewEvent());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<EventDetailDto>();
        Assert.NotNull(body);
        Assert.Equal($"/events/{body.Id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal("Meetups", body.CategoryName);
        Assert.Equal(0, body.RegistrationCount);
        Assert.NotNull(body.OrganizerId);
        Assert.Equal(1, await Factory.ExecuteDbContextAsync(db => db.Events.CountAsync()));
    }

    [Fact]
    public async Task CreateEvent_WithInvalidData_ReturnsBadRequestAndDoesNotSave()
    {
        var response = await Client.PostAsJsonAsync("/events", new { location = "Kyiv", date = "2000-01-01T00:00:00Z", capacity = 100, organizer = "Ivan", categoryId = 1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("Title", problem!.Errors.Keys);
        Assert.Contains("Date", problem.Errors.Keys);
        Assert.Equal(0, await Factory.ExecuteDbContextAsync(db => db.Events.CountAsync()));
    }

    [Fact]
    public async Task CreateEvent_WithUnknownCategory_ReturnsUnprocessableEntity()
    {
        var response = await Client.PostAsJsonAsync("/events", NewEvent(categoryId: 99));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task GetEvent_ReturnsDetailOrNotFound()
    {
        var eventId = await SeedEventAsync();
        await SeedRegistrationAsync(eventId, "a@example.com");

        var detail = await Client.GetFromJsonAsync<EventDetailDto>($"/events/{eventId}");
        var missing = await Client.GetAsync("/events/999");
        var problem = await missing.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.Equal(1, detail!.RegistrationCount);
        Assert.DoesNotContain("a@example.com", await Client.GetStringAsync($"/events/{eventId}"));
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("/events/999", problem!.Instance);
    }

    [Fact]
    public async Task UpdateEvent_ChangesDataOrReturnsNotFound()
    {
        var eventId = await SeedEventAsync();

        var put = await Client.PutAsJsonAsync($"/events/{eventId}", NewEvent("Updated title", 2));
        var missing = await Client.PutAsJsonAsync("/events/999", NewEvent());
        var body = await put.Content.ReadFromJsonAsync<EventDetailDto>();

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal("Updated title", body!.Title);
        Assert.Equal("Workshops", body.CategoryName);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task DeleteEvent_RemovesEventAndRegistrations()
    {
        var eventId = await SeedEventAsync();
        await SeedRegistrationAsync(eventId, "a@example.com");

        var delete = await Client.DeleteAsync($"/events/{eventId}");
        var again = await Client.DeleteAsync($"/events/{eventId}");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.Equal(0, await Factory.ExecuteDbContextAsync(db => db.Registrations.CountAsync()));
    }

    [Fact]
    public async Task GetEvents_SupportsPagingFiltersAndSorting()
    {
        await SeedEventAsync(title: "B workshop", location: "Kyiv", daysFromNow: 10);
        await SeedEventAsync(title: "A meetup", location: "Lviv", daysFromNow: 20);
        await SeedEventAsync(title: "C workshop", location: "Kyiv", daysFromNow: 30);

        var page = await Client.GetFromJsonAsync<PagedResult<EventDto>>("/events?page=1&pageSize=2");
        var byTitle = await Client.GetFromJsonAsync<PagedResult<EventDto>>("/events?sortBy=title&order=desc");
        var byTitleAsc = await Client.GetFromJsonAsync<PagedResult<EventDto>>("/events?sortBy=title&order=asc");
        var byDateDesc = await Client.GetFromJsonAsync<PagedResult<EventDto>>("/events?sortBy=date&order=desc");
        var search = await Client.GetFromJsonAsync<PagedResult<EventDto>>("/events?search=WORKSHOP");
        var location = await Client.GetFromJsonAsync<PagedResult<EventDto>>("/events?location=kyiv&categoryId=1");
        var from = DateTime.UtcNow.AddDays(15).ToString("yyyy-MM-dd");
        var to = DateTime.UtcNow.AddDays(25).ToString("yyyy-MM-dd");
        var dates = await Client.GetFromJsonAsync<PagedResult<EventDto>>($"/events?dateFrom={from}&dateTo={to}");

        Assert.Equal(3, page!.TotalCount);
        Assert.Equal(2, page.Items.Count);
        Assert.Equal("C workshop", byTitle!.Items[0].Title);
        Assert.Equal("A meetup", byTitleAsc!.Items[0].Title);
        Assert.Equal("C workshop", byDateDesc!.Items[0].Title);
        Assert.Equal(2, search!.TotalCount);
        Assert.Equal(2, location!.TotalCount);
        Assert.Equal("A meetup", Assert.Single(dates!.Items).Title);
    }

    [Fact]
    public async Task GetEvents_WithWrongDateRange_ReturnsBadRequest()
    {
        var response = await Client.GetAsync("/events?dateFrom=2027-12-01&dateTo=2027-01-01");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SearchEvents_IsCaseInsensitiveAndValidatesQuery()
    {
        await SeedEventAsync(title: "REST API Practice");

        var found = await Client.GetFromJsonAsync<List<EventDto>>("/events/search?title=api");
        var none = await Client.GetFromJsonAsync<List<EventDto>>("/events/search?title=xyz");
        var empty = await Client.GetAsync("/events/search?title=");

        Assert.Single(found!);
        Assert.Empty(none!);
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
    }

    [Fact]
    public async Task UnknownRoute_ReturnsNotFound()
    {
        var response = await Client.GetAsync("/unknown");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

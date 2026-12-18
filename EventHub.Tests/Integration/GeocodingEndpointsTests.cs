using System.Net;
using System.Net.Http.Json;
using EventHub.Application.DTOs;
using EventHub.Tests.Integration.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
public sealed class GeocodingEndpointsTests(EventHubWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        await SignInAsAdminAsync();
    }

    private static CreateEventRequest NewEvent(string location) => new()
    {
        Title = "Geo meetup",
        Location = location,
        Date = DateTimeOffset.UtcNow.AddDays(5),
        Capacity = 20,
        Organizer = "Ivan",
        CategoryId = 1
    };

    [Fact]
    public async Task CreateEvent_WithKnownAddress_StoresCoordinates()
    {
        var response = await Client.PostAsJsonAsync("/events", NewEvent("Maidan, Kyiv"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<EventDetailDto>();
        Assert.Equal(50.4501, body!.Latitude);
        Assert.Equal(30.5234, body.Longitude);
        var saved = await Factory.ExecuteDbContextAsync(db => db.Events.AsNoTracking().SingleAsync(e => e.Id == body.Id));
        Assert.Equal(50.4501, saved.Latitude);
    }

    [Fact]
    public async Task CreateEvent_WithUnknownAddress_HasNullCoordinates()
    {
        var response = await Client.PostAsJsonAsync("/events", NewEvent("Somewhere"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<EventDetailDto>();
        Assert.Null(body!.Latitude);
        Assert.Null(body.Longitude);
    }

    [Fact]
    public async Task UpdateEvent_WithNewAddress_ReplacesCoordinates()
    {
        var created = await (await Client.PostAsJsonAsync("/events", NewEvent("Kyiv"))).Content.ReadFromJsonAsync<EventDetailDto>();

        var sameAddress = await Client.PutAsJsonAsync($"/events/{created!.Id}", NewEvent("  KYIV "));
        var kept = await sameAddress.Content.ReadFromJsonAsync<EventDetailDto>();
        var newAddress = await Client.PutAsJsonAsync($"/events/{created.Id}", NewEvent("Lviv"));
        var updated = await newAddress.Content.ReadFromJsonAsync<EventDetailDto>();

        Assert.Equal(50.4501, kept!.Latitude);
        Assert.Null(updated!.Latitude);
        Assert.Null(updated.Longitude);
    }

    [Fact]
    public async Task Weather_ForEventWithCoordinates_ReturnsForecast()
    {
        var created = await (await Client.PostAsJsonAsync("/events", NewEvent("Kharkiv"))).Content.ReadFromJsonAsync<EventDetailDto>();

        var forecast = await Client.GetFromJsonAsync<WeatherForecastDto>($"/events/{created!.Id}/weather");

        Assert.Equal(21.5, forecast!.TemperatureMax);
        Assert.Equal(DateOnly.FromDateTime(created.Date.UtcDateTime), forecast.Date);
    }

    [Fact]
    public async Task Weather_ForEventWithoutCoordinates_ReturnsNotFound()
    {
        var created = await (await Client.PostAsJsonAsync("/events", NewEvent("Somewhere"))).Content.ReadFromJsonAsync<EventDetailDto>();

        var response = await Client.GetAsync($"/events/{created!.Id}/weather");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

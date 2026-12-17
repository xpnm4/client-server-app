using System.Net;
using System.Net.Http.Json;
using EventHub.Application.DTOs;
using EventHub.Tests.Integration.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Tests.Integration;

public sealed class RegistrationEndpointsTests(EventHubWebApplicationFactory factory)
    : IntegrationTestBase(factory), IClassFixture<EventHubWebApplicationFactory>
{
    [Fact]
    public async Task CreateRegistration_WithFreeSeat_ReturnsCreatedAndPersistsNormalizedData()
    {
        var eventId = await SeedEventAsync();

        var response = await Client.PostAsJsonAsync($"/events/{eventId}/registrations",
            new CreateRegistrationRequest { AttendeeName = "    Oksana   ", AttendeeEmail = "   OKSANA@EXAMPLE.COM   " });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/events/{eventId}/registrations", response.Headers.Location?.OriginalString);
        var body = await response.Content.ReadFromJsonAsync<RegistrationDto>();
        Assert.NotNull(body);
        Assert.Equal("Oksana", body.AttendeeName);
        Assert.Equal("oksana@example.com", body.AttendeeEmail);
        Assert.Equal("pending", body.Status);
        var saved = await Factory.ExecuteDbContextAsync(db => db.Registrations.AsNoTracking().SingleAsync());
        Assert.Equal("oksana@example.com", saved.AttendeeEmail);
    }
}

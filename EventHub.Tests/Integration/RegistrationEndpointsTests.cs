using System.Net;
using System.Net.Http.Json;
using EventHub.Application.DTOs;
using EventHub.Domain.Entities;
using EventHub.Tests.Integration.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
public sealed class RegistrationEndpointsTests(EventHubWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        await SignInAsync();
    }

    [Fact]
    public async Task CreateRegistration_WithFreeSeat_ReturnsCreatedAndPersistsNormalizedData()
    {
        var eventId = await SeedEventAsync();

        var response = await Client.PostAsJsonAsync($"/events/{eventId}/registrations",
            new CreateRegistrationRequest { AttendeeName = "    Oksana   ", AttendeeEmail = "   OKSANA@EXAMPLE.COM   " });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/events/{eventId}/registrations", response.Headers.Location?.OriginalString);
        var created = await response.Content.ReadFromJsonAsync<CreateRegistrationResponse>();
        Assert.NotNull(created);
        var body = created.Registration;
        Assert.Equal("Oksana", body.AttendeeName);
        Assert.Equal("oksana@example.com", body.AttendeeEmail);
        Assert.Equal("pending", body.Status);
        Assert.Equal("done", await WaitForFinalJobStatusAsync(created.JobId));
        var saved = await Factory.ExecuteDbContextAsync(db => db.Registrations.AsNoTracking().SingleAsync());
        Assert.Equal("oksana@example.com", saved.AttendeeEmail);
    }

    [Fact]
    public async Task CreateRegistration_WhenEmailAlreadyRegistered_ReturnsConflict()
    {
        var eventId = await SeedEventAsync();
        await SeedRegistrationAsync(eventId, "student@example.com");

        var response = await Client.PostAsJsonAsync($"/events/{eventId}/registrations",
            new CreateRegistrationRequest { AttendeeName = "Same attendee", AttendeeEmail = " STUDENT@EXAMPLE.COM " });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Resource conflict", problem.Title);
        Assert.Equal($"/events/{eventId}/registrations", problem.Instance);
        Assert.Equal(1, await Factory.ExecuteDbContextAsync(db => db.Registrations.CountAsync()));
    }

    [Fact]
    public async Task CreateRegistration_WhenNoSeatsLeft_ReturnsUnprocessableEntity()
    {
        var eventId = await SeedEventAsync(capacity: 1);
        await SeedRegistrationAsync(eventId, "first@example.com");

        var response = await Client.PostAsJsonAsync($"/events/{eventId}/registrations",
            new CreateRegistrationRequest { AttendeeName = "Second", AttendeeEmail = "second@example.com" });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(422, problem.Status);
        Assert.Equal("Business rule violation", problem.Title);
        Assert.Equal("The event is at full capacity.", problem.Detail);
        Assert.True(problem.Extensions.ContainsKey("traceId"));
        Assert.Equal(1, await Factory.ExecuteDbContextAsync(db => db.Registrations.CountAsync()));
    }

    [Fact]
    public async Task CreateRegistration_WhenPreviousRegistrationCancelled_ReturnsCreated()
    {
        var eventId = await SeedEventAsync(capacity: 1);
        await SeedRegistrationAsync(eventId, "first@example.com", RegistrationStatus.Cancelled);

        var response = await Client.PostAsJsonAsync($"/events/{eventId}/registrations",
            new CreateRegistrationRequest { AttendeeName = "Second", AttendeeEmail = "second@example.com" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var active = await Factory.ExecuteDbContextAsync(db =>
            db.Registrations.AsNoTracking().Where(x => x.EventId == eventId && x.Status != RegistrationStatus.Cancelled).ToListAsync());
        var registration = Assert.Single(active);
        Assert.Equal("second@example.com", registration.AttendeeEmail);
    }

    [Fact]
    public async Task CreateRegistration_ForPastEvent_ReturnsUnprocessableEntity()
    {
        var eventId = await SeedEventAsync(daysFromNow: -1);

        var response = await Client.PostAsJsonAsync($"/events/{eventId}/registrations",
            new CreateRegistrationRequest { AttendeeName = "Late", AttendeeEmail = "late@example.com" });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Registration closed", problem?.Title);
    }

    [Fact]
    public async Task CreateRegistration_WithInvalidEmail_ReturnsBadRequest()
    {
        var eventId = await SeedEventAsync();

        var response = await Client.PostAsJsonAsync($"/events/{eventId}/registrations",
            new CreateRegistrationRequest { AttendeeName = "Bad", AttendeeEmail = "not-an-email" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("AttendeeEmail", problem!.Errors.Keys);
    }

    [Fact]
    public async Task CreateRegistration_ForMissingEvent_ReturnsNotFound()
    {
        var response = await Client.PostAsJsonAsync("/events/12345/registrations",
            new CreateRegistrationRequest { AttendeeName = "Nobody", AttendeeEmail = "nobody@example.com" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetRegistrations_ReturnsListAndSingleItem()
    {
        var eventId = await SeedEventAsync();
        var id = await SeedRegistrationAsync(eventId, "one@example.com");

        var list = await Client.GetFromJsonAsync<List<RegistrationDto>>($"/events/{eventId}/registrations");
        var single = await Client.GetFromJsonAsync<RegistrationDto>($"/events/{eventId}/registrations/{id}");
        var missing = await Client.GetAsync($"/events/{eventId}/registrations/999");
        var missingEvent = await Client.GetAsync("/events/999/registrations");

        Assert.Single(list!);
        Assert.Equal("one@example.com", single!.AttendeeEmail);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingEvent.StatusCode);
    }

    [Fact]
    public async Task UpdateAndDeleteRegistration_Work()
    {
        var eventId = await SeedEventAsync();
        var id = await SeedRegistrationAsync(eventId, "one@example.com");

        var put = await Client.PutAsJsonAsync($"/events/{eventId}/registrations/{id}",
            new UpdateRegistrationRequest { AttendeeName = "Renamed", Status = "confirmed" });
        var updated = await put.Content.ReadFromJsonAsync<RegistrationDto>();
        var delete = await Client.DeleteAsync($"/events/{eventId}/registrations/{id}");
        var deleteAgain = await Client.DeleteAsync($"/events/{eventId}/registrations/{id}");

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal("confirmed", updated!.Status);
        Assert.Equal("Renamed", updated.AttendeeName);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteAgain.StatusCode);
        Assert.Equal(0, await Factory.ExecuteDbContextAsync(db => db.Registrations.CountAsync()));
    }

    [Fact]
    public async Task ConfirmationJob_WhenSenderFails_IsFailedAndNextJobIsDone()
    {
        var eventId = await SeedEventAsync();

        var failedResponse = await Client.PostAsJsonAsync($"/events/{eventId}/registrations",
            new CreateRegistrationRequest { AttendeeName = "Broken", AttendeeEmail = "broken@fail.test" });
        var okResponse = await Client.PostAsJsonAsync($"/events/{eventId}/registrations",
            new CreateRegistrationRequest { AttendeeName = "Taras", AttendeeEmail = "taras@example.com" });

        Assert.Equal(HttpStatusCode.Created, failedResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, okResponse.StatusCode);
        var failed = await failedResponse.Content.ReadFromJsonAsync<CreateRegistrationResponse>();
        var ok = await okResponse.Content.ReadFromJsonAsync<CreateRegistrationResponse>();
        Assert.Equal("failed", await WaitForFinalJobStatusAsync(failed!.JobId));
        Assert.Equal("done", await WaitForFinalJobStatusAsync(ok!.JobId));
    }

    [Fact]
    public async Task GetJob_WithUnknownId_ReturnsNotFound()
    {
        var response = await Client.GetAsync($"/jobs/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    private async Task<string> WaitForFinalJobStatusAsync(Guid jobId)
    {
        for (var attempt = 0; attempt < 50; attempt++)
        {
            var job = await Client.GetFromJsonAsync<JobStatusDto>($"/jobs/{jobId}");
            if (job!.Status is "done" or "failed" or "cancelled") return job.Status;
            await Task.Delay(100);
        }
        return "timeout";
    }
}

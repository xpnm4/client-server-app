using System.Net;
using System.Net.Http.Json;
using EventHub.Application.DTOs;
using EventHub.Tests.Integration.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
public sealed class InjectionProtectionTests(EventHubWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    private const string Payload = "' OR '1'='1";

    [Fact]
    public async Task UnsafeSql_DemonstratesPredicateBypassOnlyInDisposableTestDatabase()
    {
        await SeedEventAsync(title: "First meetup");
        await SeedEventAsync(title: "Second meetup");

        await Factory.ExecuteDbContextAsync(async db =>
        {
            var sql = $"SELECT * FROM \"Events\" WHERE \"Title\" = '{Payload}'";
#pragma warning disable EF1002
            var unsafeRows = await db.Events.FromSqlRaw(sql).AsNoTracking().ToListAsync();
#pragma warning restore EF1002
            var safeRows = await db.Events.Where(item => item.Title == Payload).ToListAsync();

            Assert.Equal(2, unsafeRows.Count);
            Assert.Empty(safeRows);
        });
    }

    [Fact]
    public async Task ParameterizedSql_TreatsPayloadAsOneTitle()
    {
        var matchingId = await SeedEventAsync(title: Payload);
        await SeedEventAsync(title: "Unrelated meetup");

        await Factory.ExecuteDbContextAsync(async db =>
        {
            var linq = await db.Events.AsNoTracking().Where(item => item.Title == Payload).ToListAsync();
            var interpolated = await db.Events.FromSql($"SELECT * FROM \"Events\" WHERE \"Title\" = {Payload}").AsNoTracking().ToListAsync();
            var rawWithParameter = await db.Events.FromSqlRaw("SELECT * FROM \"Events\" WHERE \"Title\" = {0}", Payload).AsNoTracking().ToListAsync();

            Assert.Equal(matchingId, Assert.Single(linq).Id);
            Assert.Equal(matchingId, Assert.Single(interpolated).Id);
            Assert.Equal(matchingId, Assert.Single(rawWithParameter).Id);
        });
    }

    [Fact]
    public async Task Search_WithQuotesAndOr_DoesNotBreakQuery()
    {
        await SeedEventAsync(title: "First meetup");
        var matchingId = await SeedEventAsync(title: "Talk with O'Reilly");

        var injection = await Client.GetFromJsonAsync<PagedResult<EventDto>>($"/events?search={Uri.EscapeDataString(Payload)}");
        var apostrophe = await Client.GetAsync($"/events?search={Uri.EscapeDataString("O'Reilly")}");
        var found = await apostrophe.Content.ReadFromJsonAsync<PagedResult<EventDto>>();

        Assert.Empty(injection!.Items);
        Assert.Equal(HttpStatusCode.OK, apostrophe.StatusCode);
        Assert.Equal(matchingId, Assert.Single(found!.Items).Id);
    }

    [Fact]
    public async Task Description_WithHtml_IsStoredAsPlainText()
    {
        const string description = "<script>alert(1)</script> C# & .NET: 2 < 3";
        await SignInAsAdminAsync();
        var created = await Client.PostAsJsonAsync("/events", new CreateEventRequest
        {
            Title = "Security workshop",
            Description = description,
            Location = "Kharkiv",
            Date = DateTimeOffset.UtcNow.AddDays(10),
            Capacity = 20,
            Organizer = "Ivan",
            CategoryId = 1
        });
        var body = await created.Content.ReadFromJsonAsync<EventDetailDto>();

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(description, body!.Description);
        Assert.Equal(description, await Factory.ExecuteDbContextAsync(db => db.Events.Where(e => e.Id == body.Id).Select(e => e.Description).SingleAsync()));
    }
}

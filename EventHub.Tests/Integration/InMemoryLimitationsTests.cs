using EventHub.Domain.Entities;
using EventHub.Tests.Integration.Infrastructure;

namespace EventHub.Tests.Integration;

public sealed class InMemoryLimitationsTests(EventHubWebApplicationFactory factory)
    : IntegrationTestBase(factory), IClassFixture<EventHubWebApplicationFactory>
{
    [Fact]
    public async Task InMemory_AllowsEventWithMissingCategory()
    {
        await Factory.ExecuteDbContextAsync(async db =>
        {
            db.Events.Add(new Event { Title = "Orphan event", Location = "Nowhere", Date = DateTimeOffset.UtcNow.AddDays(1), Capacity = 10, Organizer = "Ivan", CategoryId = 999_999 });
            await db.SaveChangesAsync();
        });
    }
}

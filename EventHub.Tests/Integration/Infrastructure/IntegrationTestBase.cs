using EventHub.Domain.Entities;

namespace EventHub.Tests.Integration.Infrastructure;

public abstract class IntegrationTestBase : IAsyncLifetime
{
    protected IntegrationTestBase(EventHubWebApplicationFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
    }

    protected EventHubWebApplicationFactory Factory { get; }
    protected HttpClient Client { get; }

    public Task InitializeAsync() => Factory.ResetDatabaseAsync();

    public Task DisposeAsync()
    {
        Client.Dispose();
        return Task.CompletedTask;
    }

    protected Task<int> SeedEventAsync(int capacity = 20, int daysFromNow = 30, string title = "ASP.NET Core meetup", string location = "Kharkiv")
    {
        return Factory.ExecuteDbContextAsync(async db =>
        {
            var category = db.Categories.FirstOrDefault(x => x.Id == 1);
            var eventItem = new Event
            {
                Title = title,
                Description = "Integration testing practice",
                Location = location,
                Date = DateTimeOffset.UtcNow.AddDays(daysFromNow),
                Capacity = capacity,
                Organizer = "Ivan",
                CategoryId = 1
            };
            db.Events.Add(eventItem);
            await db.SaveChangesAsync();
            return eventItem.Id;
        });
    }

    protected Task<int> SeedRegistrationAsync(int eventId, string email, RegistrationStatus status = RegistrationStatus.Pending)
    {
        return Factory.ExecuteDbContextAsync(async db =>
        {
            var registration = new Registration { EventId = eventId, AttendeeName = "Existing attendee", AttendeeEmail = email, Status = status };
            db.Registrations.Add(registration);
            await db.SaveChangesAsync();
            return registration.Id;
        });
    }
}

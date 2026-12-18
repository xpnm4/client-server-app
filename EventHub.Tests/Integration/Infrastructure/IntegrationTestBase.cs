using System.Net.Http.Headers;
using System.Net.Http.Json;
using EventHub.Application.DTOs;
using EventHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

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

    public virtual Task InitializeAsync() => Factory.ResetDatabaseAsync();

    protected Task<string> SignInAsAdminAsync(string email = "admin@test.com") => SignInAsync(email, roles: UserRole.Admin);

    protected async Task<string> SignInAsync(string email = "student@test.com", string password = "Passw0rd123", params UserRole[] roles)
    {
        await Client.PostAsJsonAsync("/auth/register", new RegisterRequest { Email = email, Password = password, FirstName = "Test", LastName = "User" });
        if (roles.Length > 0)
        {
            await Factory.ExecuteDbContextAsync(async db =>
            {
                var user = await db.Users.Include(u => u.Roles).SingleAsync(u => u.Email == email);
                foreach (var role in roles.Where(role => user.Roles.All(r => r.Role != role)))
                    user.Roles.Add(new UserRoleAssignment { Role = role });
                await db.SaveChangesAsync();
            });
        }
        var login = await Client.PostAsJsonAsync("/auth/login", new LoginRequest { Email = email, Password = password });
        var token = (await login.Content.ReadFromJsonAsync<TokenResponse>())!.AccessToken;
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return token;
    }

    public Task DisposeAsync()
    {
        Client.Dispose();
        return Task.CompletedTask;
    }

    protected Task<int> SeedEventAsync(int capacity = 20, int daysFromNow = 30, string title = "ASP.NET Core meetup", string location = "Kharkiv")
    {
        return Factory.ExecuteDbContextAsync(async db =>
        {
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

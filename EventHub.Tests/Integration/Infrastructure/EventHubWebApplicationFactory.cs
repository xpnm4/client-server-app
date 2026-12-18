using DotNet.Testcontainers.Builders;
using EventHub.Application.Interfaces;
using EventHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;

namespace EventHub.Tests.Integration.Infrastructure;

public sealed class EventHubWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("eventhub_tests")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .WithWaitStrategy(Wait.ForUnixContainer().UntilCommandIsCompleted("pg_isready", "-U", "postgres"))
        .Build();

    private readonly string _uploadDirectory = Path.Combine(Path.GetTempPath(), "eventhub-tests", Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=localhost;Database=unused;Username=unused;Password=unused");
        builder.UseSetting("FileStorage:UploadPath", _uploadDirectory);
        builder.UseSetting("FileStorage:MaxFileSizeMb", "5");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<AppDbContext>();
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseNpgsql(_container.GetConnectionString()));
            services.RemoveAll<IRegistrationConfirmationSender>();
            services.AddSingleton<IRegistrationConfirmationSender>(new TestRegistrationConfirmationSender());
        });
    }

    public async Task ResetDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
        if (Directory.Exists(_uploadDirectory)) Directory.Delete(_uploadDirectory, true);
    }

    public IReadOnlyList<string> GetUploadedFiles() =>
        Directory.Exists(_uploadDirectory) ? Directory.GetFiles(_uploadDirectory) : [];

    public async Task ExecuteDbContextAsync(Func<AppDbContext, Task> action)
    {
        using var scope = Services.CreateScope();
        await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public async Task<T> ExecuteDbContextAsync<T>(Func<AppDbContext, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public Task InitializeAsync() => _container.StartAsync();

    Task IAsyncLifetime.DisposeAsync()
    {
        Dispose();
        if (Directory.Exists(_uploadDirectory)) Directory.Delete(_uploadDirectory, true);
        return _container.DisposeAsync().AsTask();
    }

    private sealed class TestRegistrationConfirmationSender : IRegistrationConfirmationSender
    {
        public Task SendAsync(string attendeeEmail, CancellationToken cancellationToken) =>
            attendeeEmail.EndsWith("@fail.test", StringComparison.OrdinalIgnoreCase)
                ? throw new InvalidOperationException("Simulated confirmation failure.")
                : Task.CompletedTask;
    }
}

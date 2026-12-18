using EventHub.Api.BackgroundJobs;
using EventHub.Api.Options;
using EventHub.Api.Storage;
using EventHub.Application.Interfaces;
using EventHub.Application.Services;
using EventHub.Application.Validation;
using EventHub.Domain.Interfaces;
using EventHub.Infrastructure.ExternalServices;
using EventHub.Infrastructure.Persistence;
using EventHub.Infrastructure.Persistence.Queries;
using EventHub.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EventHub.Api.Configuration;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddEventHubServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers();
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context => context.ProblemDetails.Type = null);
        services
            .AddOptions<DatabaseOptions>()
            .Configure<IConfiguration>((options, appConfiguration) =>
                options.ConnectionString = appConfiguration.GetConnectionString("DefaultConnection") ?? string.Empty)
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.ConnectionString),
                "ConnectionStrings:DefaultConnection is required. " +
                "Use .NET user secrets locally or an environment variable in deployed environments.")
            .ValidateOnStart();
        services
            .AddOptions<OpenApiOptions>()
            .Bind(configuration.GetSection(OpenApiOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.Title), "OpenApi:Title is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.Version), "OpenApi:Version is required.")
            .ValidateOnStart();
        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            var databaseOptions = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
            var environment = serviceProvider.GetRequiredService<IHostEnvironment>();
            var appConfiguration = serviceProvider.GetRequiredService<IConfiguration>();
            options.UseNpgsql(databaseOptions.ConnectionString);
            if (environment.IsDevelopment() && !appConfiguration.GetValue<bool>("PerformanceSeed:Enabled"))
            {
                options.EnableDetailedErrors();
                options.LogTo(Console.WriteLine, [DbLoggerCategory.Database.Command.Name], LogLevel.Information);
            }
        });
        services.AddScoped<IEventRepository, EventRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<AuthService>();
        services.AddScoped<UserRoleService>();
        services.AddEventHubAuthentication(configuration);
        services.AddScoped<PerformanceDataSeeder>();
        services.AddScoped<IRegistrationRepository, RegistrationRepository>();
        services.AddScoped<IEventQueries, EventQueries>();
        services.AddScoped<EventService>();
        services.AddScoped<RegistrationService>();
        services.AddSingleton<IBackgroundTaskQueue, BackgroundTaskQueue>();
        services.AddSingleton<IJobStatusStore, InMemoryJobStatusStore>();
        services.AddSingleton<IRegistrationConfirmationSender, LoggingRegistrationConfirmationSender>();
        services.AddHostedService<BackgroundTaskWorker>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<ICategoryQueries, CategoryQueries>();
        services.AddScoped<CategoryService>();
        services
            .AddOptions<FileStorageOptions>()
            .Bind(configuration.GetSection(FileStorageOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.UploadPath), "FileStorage:UploadPath is required.")
            .Validate(options => options.MaxFileSizeMb is > 0 and <= 100, "FileStorage:MaxFileSizeMb must be between 1 and 100.")
            .ValidateOnStart();
        services.Configure<FormOptions>(options =>
        {
            var maxFileSizeMb = configuration.GetValue<int?>($"{FileStorageOptions.SectionName}:MaxFileSizeMb") ?? 5;
            options.MultipartBodyLengthLimit = maxFileSizeMb * 1024L * 1024L;
        });
        services
            .AddOptions<GeocodingOptions>()
            .Bind(configuration.GetSection(GeocodingOptions.SectionName))
            .Validate(options => IsHttpsUrl(options.BaseUrl), "Geocoding:BaseUrl must be an absolute HTTPS URL.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.ApiKey), "Geocoding:ApiKey is required.")
            .Validate(options => options.TimeoutSeconds is > 0 and <= 60, "Geocoding:TimeoutSeconds must be between 1 and 60.")
            .Validate(options => options.CacheDurationMinutes > 0 && options.NegativeCacheDurationMinutes > 0 && options.CacheSize > 0,
                "Geocoding cache settings must be positive.")
            .ValidateOnStart();
        services
            .AddOptions<WeatherOptions>()
            .Bind(configuration.GetSection(WeatherOptions.SectionName))
            .Validate(options => IsHttpsUrl(options.BaseUrl), "Weather:BaseUrl must be an absolute HTTPS URL.")
            .Validate(options => options.TimeoutSeconds is > 0 and <= 60, "Weather:TimeoutSeconds must be between 1 and 60.")
            .Validate(options => options.CacheDurationMinutes > 0, "Weather:CacheDurationMinutes must be positive.")
            .ValidateOnStart();
        services.AddMemoryCache(options =>
            options.SizeLimit = configuration.GetValue<long?>($"{GeocodingOptions.SectionName}:CacheSize") ?? 1_000);
        services.AddHttpClient<IGeocodingService, GeoapifyGeocodingService>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<GeocodingOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("EventHub/1.0");
        });
        services.AddHttpClient<IWeatherForecastService, OpenMeteoWeatherForecastService>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<WeatherOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("EventHub/1.0");
        });
        services.AddSingleton<ICoverImageStorage, LocalCoverImageStorage>();
        services.AddSingleton(serviceProvider =>
            new CoverImageUploadValidator(serviceProvider.GetRequiredService<IOptions<FileStorageOptions>>().Value.MaxFileSizeMb));

        return services;
    }

    private static bool IsHttpsUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;
}

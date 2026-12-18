using EventHub.Api.BackgroundJobs;
using EventHub.Api.Middleware;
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
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context => context.ProblemDetails.Type = null);
builder.Services
    .AddOptions<DatabaseOptions>()
    .Configure<IConfiguration>((options, configuration) =>
        options.ConnectionString = configuration.GetConnectionString("DefaultConnection") ?? string.Empty)
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.ConnectionString),
        "ConnectionStrings:DefaultConnection is required. " +
        "Use .NET user secrets locally or an environment variable in deployed environments.")
    .ValidateOnStart();
builder.Services
    .AddOptions<OpenApiOptions>()
    .Bind(builder.Configuration.GetSection(OpenApiOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.Title), "OpenApi:Title is required.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.Version), "OpenApi:Version is required.")
    .ValidateOnStart();
builder.Services.AddDbContext<AppDbContext>((serviceProvider, options) =>
{
    var databaseOptions = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
    var environment = serviceProvider.GetRequiredService<IHostEnvironment>();
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    options.UseNpgsql(databaseOptions.ConnectionString);
    if (environment.IsDevelopment() && !configuration.GetValue<bool>("PerformanceSeed:Enabled"))
    {
        options.EnableDetailedErrors();
        options.LogTo(Console.WriteLine, [DbLoggerCategory.Database.Command.Name], LogLevel.Information);
    }
});
builder.Services.AddScoped<IEventRepository, EventRepository>();
builder.Services.AddScoped<PerformanceDataSeeder>();
builder.Services.AddScoped<IRegistrationRepository, RegistrationRepository>();
builder.Services.AddScoped<IEventQueries, EventQueries>();
builder.Services.AddScoped<EventService>();
builder.Services.AddScoped<RegistrationService>();
builder.Services.AddSingleton<IBackgroundTaskQueue, BackgroundTaskQueue>();
builder.Services.AddSingleton<IJobStatusStore, InMemoryJobStatusStore>();
builder.Services.AddSingleton<IRegistrationConfirmationSender, LoggingRegistrationConfirmationSender>();
builder.Services.AddHostedService<BackgroundTaskWorker>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<ICategoryQueries, CategoryQueries>();
builder.Services.AddScoped<CategoryService>();
builder.Services
    .AddOptions<FileStorageOptions>()
    .Bind(builder.Configuration.GetSection(FileStorageOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.UploadPath), "FileStorage:UploadPath is required.")
    .Validate(options => options.MaxFileSizeMb is > 0 and <= 100, "FileStorage:MaxFileSizeMb must be between 1 and 100.")
    .ValidateOnStart();
builder.Services.Configure<FormOptions>(options =>
{
    var maxFileSizeMb = builder.Configuration.GetValue<int?>($"{FileStorageOptions.SectionName}:MaxFileSizeMb") ?? 5;
    options.MultipartBodyLengthLimit = maxFileSizeMb * 1024L * 1024L;
});
builder.Services
    .AddOptions<GeocodingOptions>()
    .Bind(builder.Configuration.GetSection(GeocodingOptions.SectionName))
    .Validate(options => IsHttpsUrl(options.BaseUrl), "Geocoding:BaseUrl must be an absolute HTTPS URL.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.ApiKey), "Geocoding:ApiKey is required.")
    .Validate(options => options.TimeoutSeconds is > 0 and <= 60, "Geocoding:TimeoutSeconds must be between 1 and 60.")
    .Validate(options => options.CacheDurationMinutes > 0 && options.NegativeCacheDurationMinutes > 0 && options.CacheSize > 0,
        "Geocoding cache settings must be positive.")
    .ValidateOnStart();
builder.Services
    .AddOptions<WeatherOptions>()
    .Bind(builder.Configuration.GetSection(WeatherOptions.SectionName))
    .Validate(options => IsHttpsUrl(options.BaseUrl), "Weather:BaseUrl must be an absolute HTTPS URL.")
    .Validate(options => options.TimeoutSeconds is > 0 and <= 60, "Weather:TimeoutSeconds must be between 1 and 60.")
    .Validate(options => options.CacheDurationMinutes > 0, "Weather:CacheDurationMinutes must be positive.")
    .ValidateOnStart();
builder.Services.AddMemoryCache(options =>
    options.SizeLimit = builder.Configuration.GetValue<long?>($"{GeocodingOptions.SectionName}:CacheSize") ?? 1_000);
builder.Services.AddHttpClient<IGeocodingService, GeoapifyGeocodingService>((serviceProvider, client) =>
{
    var options = serviceProvider.GetRequiredService<IOptions<GeocodingOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("EventHub/1.0");
});
builder.Services.AddHttpClient<IWeatherForecastService, OpenMeteoWeatherForecastService>((serviceProvider, client) =>
{
    var options = serviceProvider.GetRequiredService<IOptions<WeatherOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("EventHub/1.0");
});
builder.Services.AddSingleton<ICoverImageStorage, LocalCoverImageStorage>();
builder.Services.AddSingleton(serviceProvider =>
    new CoverImageUploadValidator(serviceProvider.GetRequiredService<IOptions<FileStorageOptions>>().Value.MaxFileSizeMb));
builder.Services.AddSwaggerGen();
builder.Services
    .AddOptions<SwaggerGenOptions>()
    .Configure<IOptions<OpenApiOptions>>((options, openApi) =>
    {
        options.SwaggerDoc(openApi.Value.Version, new OpenApiInfo
        {
            Title = openApi.Value.Title,
            Version = openApi.Value.Version,
            Description = openApi.Value.Description
        });
        options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "EventHub.Api.xml"));
        options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "EventHub.Application.xml"));
    });

var app = builder.Build();

if (builder.Configuration.GetValue<bool>("PerformanceSeed:Enabled"))
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("Performance data can be seeded only in the Development environment.");

    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<PerformanceDataSeeder>();
    await seeder.SeedAsync(
        builder.Configuration.GetValue("PerformanceSeed:EventCount", 100_000),
        builder.Configuration.GetValue("PerformanceSeed:BatchSize", 2_000),
        builder.Configuration.GetValue<bool>("PerformanceSeed:Reset"));
    return;
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    var openApi = app.Services.GetRequiredService<IOptions<OpenApiOptions>>().Value;
    app.UseSwaggerUI(options => options.SwaggerEndpoint($"/swagger/{openApi.Version}/swagger.json", $"{openApi.Title} {openApi.Version}"));
}

app.UseStaticFiles();
app.MapControllers();

app.Run();

static bool IsHttpsUrl(string value) =>
    Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;

public partial class Program;

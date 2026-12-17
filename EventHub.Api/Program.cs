using EventHub.Api.Middleware;
using EventHub.Api.Options;
using EventHub.Api.Storage;
using EventHub.Application.Interfaces;
using EventHub.Application.Services;
using EventHub.Application.Validation;
using EventHub.Domain.Interfaces;
using EventHub.Infrastructure.Persistence;
using EventHub.Infrastructure.Persistence.Queries;
using EventHub.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context => context.ProblemDetails.Type = null);
builder.Services.AddDbContext<AppDbContext>((serviceProvider, options) =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var environment = serviceProvider.GetRequiredService<IHostEnvironment>();
    var connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is required.");
    options.UseNpgsql(connectionString);
    if (environment.IsDevelopment()) options.LogTo(Console.WriteLine, LogLevel.Information);
});
builder.Services.AddScoped<IEventRepository, EventRepository>();
builder.Services.AddScoped<IRegistrationRepository, RegistrationRepository>();
builder.Services.AddScoped<IEventQueries, EventQueries>();
builder.Services.AddScoped<EventService>();
builder.Services.AddScoped<RegistrationService>();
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
builder.Services.AddSingleton<ICoverImageStorage, LocalCoverImageStorage>();
builder.Services.AddSingleton(serviceProvider =>
    new CoverImageUploadValidator(serviceProvider.GetRequiredService<IOptions<FileStorageOptions>>().Value.MaxFileSizeMb));
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EventHub API",
        Version = "v1",
        Description = "Платформа для керування подіями та реєстраціями відвідувачів."
    });
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "EventHub.Api.xml"));
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "EventHub.Application.xml"));
});

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "EventHub API v1"));
}

app.UseStaticFiles();
app.MapControllers();

app.Run();

public partial class Program;

using EventHub.Api.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

builder.Services.AddEventHubServices(builder.Configuration);
builder.Services.AddEventHubDocumentation();

var app = builder.Build();

if (await app.SeedPerformanceDataIfRequestedAsync() || await app.GrantAdminIfRequestedAsync())
    return;

app.UseEventHubPipeline();
app.Run();

public partial class Program;

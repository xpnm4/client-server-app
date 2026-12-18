using EventHub.Api.Middleware;
using EventHub.Api.Options;
using EventHub.Domain.Interfaces;
using EventHub.Infrastructure.Persistence;
using Microsoft.Extensions.Options;

namespace EventHub.Api.Configuration;

public static class ApplicationBuilderExtensions
{
    public static async Task<bool> SeedPerformanceDataIfRequestedAsync(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>("PerformanceSeed:Enabled"))
            return false;

        if (!app.Environment.IsDevelopment())
            throw new InvalidOperationException("Performance data can be seeded only in the Development environment.");

        using var scope = app.Services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<PerformanceDataSeeder>();
        await seeder.SeedAsync(
            app.Configuration.GetValue("PerformanceSeed:EventCount", 100_000),
            app.Configuration.GetValue("PerformanceSeed:BatchSize", 2_000),
            app.Configuration.GetValue<bool>("PerformanceSeed:Reset"));
        return true;
    }

    public static async Task<bool> GrantAdminIfRequestedAsync(this WebApplication app)
    {
        var email = app.Configuration["GrantAdmin"];
        if (string.IsNullOrWhiteSpace(email))
            return false;

        using var scope = app.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        if (!await users.GrantAdminAsync(email.Trim().ToLowerInvariant()))
            throw new InvalidOperationException($"Account '{email}' does not exist.");
        Console.WriteLine($"Admin role granted to {email}.");
        return true;
    }

    public static WebApplication UseEventHubPipeline(this WebApplication app)
    {
        app.UseMiddleware<ExceptionHandlingMiddleware>();
        app.UseStatusCodePages();

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            var openApi = app.Services.GetRequiredService<IOptions<OpenApiOptions>>().Value;
            app.UseSwaggerUI(options => options.SwaggerEndpoint($"/swagger/{openApi.Version}/swagger.json", $"{openApi.Title} {openApi.Version}"));
        }

        app.UseStaticFiles();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();

        return app;
    }
}

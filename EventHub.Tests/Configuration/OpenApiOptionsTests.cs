using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;

namespace EventHub.Tests.Configuration;

public sealed class OpenApiOptionsTests
{
    private static WebApplicationFactory<Program> CreateFactory(string title) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=localhost;Database=unused;Username=unused;Password=unused");
            builder.UseSetting("Geocoding:ApiKey", "test-key");
            builder.UseSetting("OpenApi:Title", title);
        });

    [Fact]
    public async Task SwaggerDocument_UsesTitleFromConfiguration()
    {
        await using var factory = CreateFactory("EventHub Test API");
        var client = factory.CreateClient();

        var document = await client.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");

        Assert.Equal("EventHub Test API", document.GetProperty("info").GetProperty("title").GetString());
    }

    [Fact]
    public void EmptyTitle_StopsStartup()
    {
        using var factory = CreateFactory("");

        var exception = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());

        Assert.Contains("OpenApi:Title is required.", exception.Message);
    }
}

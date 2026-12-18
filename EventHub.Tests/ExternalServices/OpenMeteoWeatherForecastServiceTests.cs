using System.Net;
using EventHub.Application.DTOs;
using EventHub.Application.Exceptions;
using EventHub.Infrastructure.ExternalServices;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace EventHub.Tests.ExternalServices;

public sealed class OpenMeteoWeatherForecastServiceTests : IDisposable
{
    private static readonly Coordinates Kyiv = new(50.4501, 30.5234);
    private static readonly DateOnly Day = new(2026, 12, 20);

    private readonly WireMockServer _server = WireMockServer.Start();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions { SizeLimit = 100 });

    [Fact]
    public async Task Success_ReturnsForecastAndCachesIt()
    {
        _server.Given(Request.Create().WithPath("/v1/forecast").UsingGet()
                .WithParam("latitude", "50.4501").WithParam("longitude", "30.5234")
                .WithParam("start_date", "2026-12-20").WithParam("end_date", "2026-12-20"))
            .RespondWith(Json(HttpStatusCode.OK,
                """{"daily":{"time":["2026-12-20"],"temperature_2m_max":[-1.5],"temperature_2m_min":[-6.2],"precipitation_probability_max":[40]}}"""));
        var service = CreateService();

        var first = await service.GetDailyForecastAsync(Kyiv, Day);
        var second = await service.GetDailyForecastAsync(Kyiv, Day);

        Assert.Equal(new WeatherForecastDto(Day, -1.5, -6.2, 40), first);
        Assert.Equal(first, second);
        Assert.Single(_server.LogEntries);
    }

    [Fact]
    public async Task DateOutOfRange_ReturnsNull()
    {
        Stub(HttpStatusCode.BadRequest, """{"error":true,"reason":"Parameter 'start_date' is out of allowed range"}""");

        Assert.Null(await CreateService().GetDailyForecastAsync(Kyiv, Day));
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, "{}")]
    [InlineData(HttpStatusCode.OK, "not json")]
    public async Task ProviderFailure_ThrowsUnavailable(HttpStatusCode status, string body)
    {
        Stub(status, body);

        await Assert.ThrowsAsync<ExternalServiceUnavailableException>(() => CreateService().GetDailyForecastAsync(Kyiv, Day));
    }

    public void Dispose()
    {
        _server.Stop();
        _cache.Dispose();
    }

    private OpenMeteoWeatherForecastService CreateService() =>
        new(new HttpClient { BaseAddress = new Uri(_server.Url!), Timeout = TimeSpan.FromSeconds(30) }, _cache,
            Options.Create(new WeatherOptions()), NullLogger<OpenMeteoWeatherForecastService>.Instance);

    private void Stub(HttpStatusCode status, string body) =>
        _server.Given(Request.Create().WithPath("/v1/forecast").UsingGet()).RespondWith(Json(status, body));

    private static IResponseBuilder Json(HttpStatusCode status, string body) =>
        Response.Create().WithStatusCode(status).WithHeader("Content-Type", "application/json").WithBody(body);
}

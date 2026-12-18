using System.Net;
using EventHub.Application.DTOs;
using EventHub.Infrastructure.ExternalServices;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace EventHub.Tests.ExternalServices;

public sealed class GeoapifyGeocodingServiceIntegrationTests : IDisposable
{
    private const string KyivJson = """{"results":[{"lat":50.4501,"lon":30.5234}]}""";

    private readonly WireMockServer _server = WireMockServer.Start();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions { SizeLimit = 100 });

    [Fact]
    public async Task Success_SendsExpectedQueryAndCachesNormalizedAddress()
    {
        _server
            .Given(Request.Create()
                .WithPath("/v1/geocode/search")
                .UsingGet()
                .WithParam("text", "Kyiv, Maidan")
                .WithParam("format", "json")
                .WithParam("limit", "1")
                .WithParam("lang", "uk")
                .WithParam("filter", "countrycode:ua")
                .WithParam("apiKey", "test-key"))
            .RespondWith(Json(HttpStatusCode.OK, KyivJson));
        var service = CreateService();

        var first = await service.GeocodeAsync("      Kyiv,   Maidan   ");
        var second = await service.GeocodeAsync("kyiv, maidan");

        Assert.Equal(new Coordinates(50.4501, 30.5234), first);
        Assert.Equal(first, second);
        Assert.Single(_server.LogEntries);
    }

    [Fact]
    public async Task EmptyResults_IsCachedAsNegativeResult()
    {
        Stub(HttpStatusCode.OK, """{"results":[]}""");
        var service = CreateService();

        Assert.Null(await service.GeocodeAsync("Nowhere"));
        Assert.Null(await service.GeocodeAsync("Nowhere"));

        Assert.Single(_server.LogEntries);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "{}")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "{}")]
    [InlineData(HttpStatusCode.OK, "not json")]
    public async Task TransientFailure_ReturnsNullAndIsNotCached(HttpStatusCode status, string body)
    {
        Stub(status, body);
        var service = CreateService();

        Assert.Null(await service.GeocodeAsync("Kyiv"));
        _server.Reset();
        Stub(HttpStatusCode.OK, KyivJson);

        Assert.Equal(new Coordinates(50.4501, 30.5234), await service.GeocodeAsync("Kyiv"));
    }

    [Fact]
    public async Task Timeout_ReturnsNullAndNextResponseIsUsed()
    {
        _server.Given(Request.Create().WithPath("/v1/geocode/search").UsingGet())
            .RespondWith(Json(HttpStatusCode.OK, KyivJson).WithDelay(TimeSpan.FromSeconds(1)));
        var service = CreateService(TimeSpan.FromMilliseconds(200));

        Assert.Null(await service.GeocodeAsync("Kyiv"));
        _server.Reset();
        Stub(HttpStatusCode.OK, KyivJson);

        Assert.Equal(new Coordinates(50.4501, 30.5234), await service.GeocodeAsync("Kyiv"));
    }

    [Fact]
    public async Task NetworkError_ReturnsNull()
    {
        var service = CreateService(baseUrl: "http://127.0.0.1:1/");

        Assert.Null(await service.GeocodeAsync("Kyiv"));
    }

    [Fact]
    public async Task CancelledToken_Throws()
    {
        Stub(HttpStatusCode.OK, KyivJson);
        var service = CreateService();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GeocodeAsync("Kyiv", cts.Token));
    }

    public void Dispose()
    {
        _server.Stop();
        _cache.Dispose();
    }

    private GeoapifyGeocodingService CreateService(TimeSpan? timeout = null, string? baseUrl = null)
    {
        var client = new HttpClient
        {
            BaseAddress = new Uri(baseUrl ?? _server.Url!),
            Timeout = timeout ?? TimeSpan.FromSeconds(30)
        };
        return new GeoapifyGeocodingService(client, _cache,
            Options.Create(new GeocodingOptions { ApiKey = "test-key", CacheDurationMinutes = 60, NegativeCacheDurationMinutes = 10 }),
            NullLogger<GeoapifyGeocodingService>.Instance);
    }

    private void Stub(HttpStatusCode status, string body) =>
        _server.Given(Request.Create().WithPath("/v1/geocode/search").UsingGet()).RespondWith(Json(status, body));

    private static IResponseBuilder Json(HttpStatusCode status, string body) =>
        Response.Create().WithStatusCode(status).WithHeader("Content-Type", "application/json").WithBody(body);
}

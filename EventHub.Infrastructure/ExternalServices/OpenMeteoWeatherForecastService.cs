using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EventHub.Application.DTOs;
using EventHub.Application.Exceptions;
using EventHub.Application.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EventHub.Infrastructure.ExternalServices;

public sealed class OpenMeteoWeatherForecastService(
    HttpClient httpClient,
    IMemoryCache cache,
    IOptions<WeatherOptions> options,
    ILogger<OpenMeteoWeatherForecastService> logger) : IWeatherForecastService
{
    public async Task<WeatherForecastDto?> GetDailyForecastAsync(Coordinates coordinates, DateOnly date, CancellationToken cancellationToken = default)
    {
        var day = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var latitude = coordinates.Latitude.ToString("0.####", CultureInfo.InvariantCulture);
        var longitude = coordinates.Longitude.ToString("0.####", CultureInfo.InvariantCulture);
        var cacheKey = $"weather:{latitude}:{longitude}:{day}";
        if (cache.TryGetValue(cacheKey, out CacheEntry? cached))
            return cached?.Forecast;

        var forecast = await RequestForecastAsync(latitude, longitude, day, date, cancellationToken);
        cache.Set(cacheKey, new CacheEntry(forecast), new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(options.Value.CacheDurationMinutes),
            Size = 1
        });
        return forecast;
    }

    private async Task<WeatherForecastDto?> RequestForecastAsync(string latitude, string longitude, string day, DateOnly date, CancellationToken cancellationToken)
    {
        var uri = "v1/forecast" +
            $"?latitude={Uri.EscapeDataString(latitude)}&longitude={Uri.EscapeDataString(longitude)}" +
            "&daily=temperature_2m_max,temperature_2m_min,precipitation_probability_max" +
            $"&timezone=UTC&start_date={day}&end_date={day}";
        try
        {
            using var response = await httpClient.GetAsync(uri, cancellationToken);
            if (response.StatusCode == HttpStatusCode.BadRequest)
                return null;
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Open-Meteo failed with HTTP status {StatusCode}.", (int)response.StatusCode);
                throw Unavailable();
            }

            var payload = await response.Content.ReadFromJsonAsync<OpenMeteoResponse>(cancellationToken);
            var daily = payload?.Daily;
            if (daily is null || daily.Time.Count == 0 || daily.TemperatureMax[0] is null || daily.TemperatureMin[0] is null)
                return null;

            return new WeatherForecastDto(date, daily.TemperatureMax[0]!.Value, daily.TemperatureMin[0]!.Value, daily.PrecipitationProbability.FirstOrDefault());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("Open-Meteo request timed out.");
            throw Unavailable();
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Open-Meteo is unavailable.");
            throw Unavailable();
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "Open-Meteo returned invalid JSON.");
            throw Unavailable();
        }
    }

    private static ExternalServiceUnavailableException Unavailable() =>
        new("Weather forecast service is temporarily unavailable.");

    private sealed record CacheEntry(WeatherForecastDto? Forecast);

    private sealed class OpenMeteoResponse
    {
        [JsonPropertyName("daily")]
        public OpenMeteoDaily? Daily { get; init; }
    }

    private sealed class OpenMeteoDaily
    {
        [JsonPropertyName("time")]
        public IReadOnlyList<string> Time { get; init; } = [];

        [JsonPropertyName("temperature_2m_max")]
        public IReadOnlyList<double?> TemperatureMax { get; init; } = [];

        [JsonPropertyName("temperature_2m_min")]
        public IReadOnlyList<double?> TemperatureMin { get; init; } = [];

        [JsonPropertyName("precipitation_probability_max")]
        public IReadOnlyList<int?> PrecipitationProbability { get; init; } = [];
    }
}

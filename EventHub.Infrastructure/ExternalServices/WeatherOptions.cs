namespace EventHub.Infrastructure.ExternalServices;

public sealed class WeatherOptions
{
    public const string SectionName = "Weather";

    public string BaseUrl { get; set; } = "https://api.open-meteo.com/";
    public int TimeoutSeconds { get; set; } = 5;
    public int CacheDurationMinutes { get; set; } = 30;
}

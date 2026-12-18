using EventHub.Application.DTOs;

namespace EventHub.Application.Interfaces;

public interface IWeatherForecastService
{
    Task<WeatherForecastDto?> GetDailyForecastAsync(Coordinates coordinates, DateOnly date, CancellationToken cancellationToken = default);
}

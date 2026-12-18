namespace EventHub.Application.DTOs;

/// <summary>Прогноз погоди на день події.</summary>
/// <param name="Date">Дата події (UTC).</param>
/// <param name="TemperatureMax">Максимальна температура, °C.</param>
/// <param name="TemperatureMin">Мінімальна температура, °C.</param>
/// <param name="PrecipitationProbability">Імовірність опадів, %.</param>
public sealed record WeatherForecastDto(DateOnly Date, double TemperatureMax, double TemperatureMin, int? PrecipitationProbability);

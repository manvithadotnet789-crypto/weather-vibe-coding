namespace WeatherVibeCoding.Models;

public sealed class WeatherEntry
{
    public string Date { get; init; } = "";

    public double? MinTemperatureC { get; init; }
    public double? MaxTemperatureC { get; init; }
    public double? PrecipitationMm { get; init; }

    public string Status { get; init; } = "ok";
    public string? ErrorMessage { get; init; }
}

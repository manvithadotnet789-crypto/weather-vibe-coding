namespace WeatherVibeCoding.Models;

public sealed class WeatherCacheFile
{
    public WeatherEntry Entry { get; init; } = new();
    public DateTimeOffset FetchedAtUtc { get; init; } = DateTimeOffset.UtcNow;

    
    public string? RawApiResponseJson { get; init; }
}

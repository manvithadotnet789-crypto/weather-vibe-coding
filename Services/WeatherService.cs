using System.Globalization;
using System.Text.Json;
using WeatherVibeCoding.Models;

namespace WeatherVibeCoding.Services;

public sealed class WeatherService
{
    private static readonly string[] AcceptedDateFormats =
    {
        "MM/dd/yyyy",      
        "MMMM d, yyyy",    
        "MMM d, yyyy",     
        "MMM-dd-yyyy",     
        "MMM-d-yyyy",      
        "MMM-dd-yy",
        "MMM-d-yy",
    };

    private readonly IWebHostEnvironment _env;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    
    private const double DallasLatitude = 32.78;
    private const double DallasLongitude = -96.80;

    public WeatherService(IWebHostEnvironment env, IHttpClientFactory httpClientFactory)
    {
        _env = env;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<IReadOnlyList<WeatherEntry>> GetAggregatedWeatherAsync(CancellationToken ct)
    {
        var datesFilePath = Path.Combine(_env.ContentRootPath, "dates.txt");
        if (!File.Exists(datesFilePath))
        {
            return new[]
            {
                new WeatherEntry
                {
                    Date = "",
                    Status = "error",
                    ErrorMessage = "dates.txt not found in project root."
                }
            };
        }

        var lines = await File.ReadAllLinesAsync(datesFilePath, ct);
        var results = new List<WeatherEntry>();

        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            if (!TryParseToIsoDate(line, out var isoDate, out var parseError))
            {
                results.Add(new WeatherEntry
                {
                    Date = line,
                    Status = "invalid-date",
                    ErrorMessage = parseError
                });
                continue;
            }

            var entry = await GetWeatherForDateAsync(isoDate, ct);
            results.Add(entry);
        }

        return results;
    }

    private static bool TryParseToIsoDate(string input, out string isoDate, out string error)
    {
        isoDate = "";
        error = "";

        
        if (DateTime.TryParseExact(
                input,
                AcceptedDateFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces,
                out var dtExact))
        {
            isoDate = dtExact.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return true;
        }

        
        if (DateTime.TryParse(input, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var dt))
        {
            isoDate = dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return true;
        }

        error = $"Invalid date format or invalid date: '{input}'.";
        return false;
    }

    private async Task<WeatherEntry> GetWeatherForDateAsync(string isoDate, CancellationToken ct)
    {
        var dataDir = Path.Combine(_env.ContentRootPath, "weather-data");
        Directory.CreateDirectory(dataDir);

        var cachePath = Path.Combine(dataDir, $"{isoDate}.json");

        
        if (File.Exists(cachePath))
        {
            try
            {
                var cachedJson = await File.ReadAllTextAsync(cachePath, ct);
                var cached = JsonSerializer.Deserialize<WeatherCacheFile>(cachedJson, _jsonOptions);
                if (cached?.Entry is not null)
                {
                    return cached.Entry;
                }
            }
            catch
            {
                
            }
        }

        
        var url =
            "https://archive-api.open-meteo.com/v1/archive" +
            $"?latitude={DallasLatitude.ToString(CultureInfo.InvariantCulture)}" +
            $"&longitude={DallasLongitude.ToString(CultureInfo.InvariantCulture)}" +
            $"&start_date={isoDate}&end_date={isoDate}" +
            "&daily=temperature_2m_max,temperature_2m_min,precipitation_sum" +
            "&timezone=auto";

        var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(20);

        string rawApiJson;
        try
        {
            using var response = await client.GetAsync(url, ct);
            rawApiJson = await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
            {
                return await SaveAndReturnAsync(cachePath, new WeatherEntry
                {
                    Date = isoDate,
                    Status = "error",
                    ErrorMessage = $"API call failed: HTTP {(int)response.StatusCode} {response.ReasonPhrase}"
                }, rawApiJson, ct);
            }
        }
        catch (TaskCanceledException)
        {
            return await SaveAndReturnAsync(cachePath, new WeatherEntry
            {
                Date = isoDate,
                Status = "error",
                ErrorMessage = "API call timed out."
            }, rawApiJson: null, ct);
        }
        catch (HttpRequestException ex)
        {
            return await SaveAndReturnAsync(cachePath, new WeatherEntry
            {
                Date = isoDate,
                Status = "error",
                ErrorMessage = $"Network/API failure: {ex.Message}"
            }, rawApiJson: null, ct);
        }

        OpenMeteoArchiveResponse? payload;
        try
        {
            payload = JsonSerializer.Deserialize<OpenMeteoArchiveResponse>(rawApiJson, _jsonOptions);
        }
        catch (JsonException ex)
        {
            return await SaveAndReturnAsync(cachePath, new WeatherEntry
            {
                Date = isoDate,
                Status = "error",
                ErrorMessage = $"Failed to parse API JSON: {ex.Message}"
            }, rawApiJson, ct);
        }

        var daily = payload?.Daily;
        if (daily?.Time is null || daily.Time.Length == 0)
        {
            return await SaveAndReturnAsync(cachePath, new WeatherEntry
            {
                Date = isoDate,
                Status = "no-data",
                ErrorMessage = "API returned no daily data for this date."
            }, rawApiJson, ct);
        }

        
        var idx = Array.FindIndex(daily.Time, t => string.Equals(t, isoDate, StringComparison.Ordinal));
        if (idx < 0)
        {
            idx = 0; 
        }

        double? min = TryGetAt(daily.Temperature2mMin, idx);
        double? max = TryGetAt(daily.Temperature2mMax, idx);
        double? precip = TryGetAt(daily.PrecipitationSum, idx);

        if (min is null && max is null && precip is null)
        {
            return await SaveAndReturnAsync(cachePath, new WeatherEntry
            {
                Date = isoDate,
                Status = "no-data",
                ErrorMessage = "Daily arrays were missing or empty for the requested fields."
            }, rawApiJson, ct);
        }

        var entry = new WeatherEntry
        {
            Date = isoDate,
            MinTemperatureC = min,
            MaxTemperatureC = max,
            PrecipitationMm = precip,
            Status = "ok",
            ErrorMessage = null
        };

        return await SaveAndReturnAsync(cachePath, entry, rawApiJson, ct);
    }

    private static double? TryGetAt(double[]? arr, int idx)
    {
        if (arr is null || arr.Length == 0) return null;
        if (idx < 0 || idx >= arr.Length) return null;
        return arr[idx];
    }

    private async Task<WeatherEntry> SaveAndReturnAsync(
        string cachePath,
        WeatherEntry entry,
        string? rawApiJson,
        CancellationToken ct)
    {
        var cache = new WeatherCacheFile
        {
            Entry = entry,
            FetchedAtUtc = DateTimeOffset.UtcNow,
            RawApiResponseJson = rawApiJson
        };

        try
        {
            var json = JsonSerializer.Serialize(cache, _jsonOptions);
            await File.WriteAllTextAsync(cachePath, json, ct);
        }
        catch
        {
            
        }

        return entry;
    }
}

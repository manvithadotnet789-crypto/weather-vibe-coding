using System.Text.Json.Serialization;

namespace WeatherVibeCoding.Models;

public sealed class OpenMeteoArchiveResponse
{
    [JsonPropertyName("daily")]
    public DailyBlock? Daily { get; set; }

    public sealed class DailyBlock
    {
        [JsonPropertyName("time")]
        public string[]? Time { get; set; }

        [JsonPropertyName("temperature_2m_min")]
        public double[]? Temperature2mMin { get; set; }

        [JsonPropertyName("temperature_2m_max")]
        public double[]? Temperature2mMax { get; set; }

        [JsonPropertyName("precipitation_sum")]
        public double[]? PrecipitationSum { get; set; }
    }
}

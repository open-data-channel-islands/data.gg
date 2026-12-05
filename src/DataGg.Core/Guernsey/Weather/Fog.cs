using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Weather;

/// <summary>Days and hours of fog at the airport.</summary>
public class Fog
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Days with fog")]
    public double? Days { get; set; }

    [JsonPropertyName("Hours of fog")]
    public double? Hours { get; set; }
}

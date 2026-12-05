using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Weather;

/// <summary>Annual average, minimum and maximum sea temperature from 1980.</summary>
public class SeaTemperature
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Average")]
    public double? Average { get; set; }

    [JsonPropertyName("Minimum")]
    public double? Minimum { get; set; }

    [JsonPropertyName("Maximum")]
    public double? Maximum { get; set; }
}

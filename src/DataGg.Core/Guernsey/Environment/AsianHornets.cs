using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Environment;

/// <summary>Asian hornet sightings, queens captured and nests found.</summary>
public class AsianHornets
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Confirmed sightings")]
    public double? ConfirmedSightings { get; set; }

    [JsonPropertyName("Queens captured")]
    public double? QueensCaptured { get; set; }

    [JsonPropertyName("Secondary nests")]
    public double? SecondaryNests { get; set; }
}

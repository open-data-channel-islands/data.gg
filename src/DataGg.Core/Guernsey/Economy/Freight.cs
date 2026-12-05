using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Economy;

/// <summary>Freight imported and exported through the harbours and airport.</summary>
public class Freight
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Imports")]
    public double? Imports { get; set; }

    [JsonPropertyName("Exports")]
    public double? Exports { get; set; }
}

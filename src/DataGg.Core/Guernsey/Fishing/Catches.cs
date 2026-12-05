using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Fishing;

/// <summary>Shellfish and wetfish landed, by type.</summary>
public class Catches
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Edible crab")]
    public double? EdibleCrab { get; set; }

    [JsonPropertyName("Lobster")]
    public double? Lobster { get; set; }

    [JsonPropertyName("Spider crab")]
    public double? SpiderCrab { get; set; }

    [JsonPropertyName("Scallop and other shellfish")]
    public double? ScallopAndOtherShellfish { get; set; }

    [JsonPropertyName("Wetfish")]
    public double? Wetfish { get; set; }
}

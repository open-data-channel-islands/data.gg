using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Environment;

/// <summary>Dairy farms and cattle numbers.</summary>
public class Cattle
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Dairy farms")]
    public double? DairyFarms { get; set; }

    [JsonPropertyName("Cattle on dairy farms")]
    public double? CattleOnDairyFarms { get; set; }

    [JsonPropertyName("Other cattle")]
    public double? OtherCattle { get; set; }

    [JsonPropertyName("Total cattle")]
    public double? Total { get; set; }
}

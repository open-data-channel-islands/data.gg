using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Environment;

/// <summary>Island average nitrogen dioxide and sulphur dioxide levels.</summary>
public class AirQuality
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Nitrogen dioxide")]
    public double? NitrogenDioxide { get; set; }

    [JsonPropertyName("Sulphur dioxide")]
    public double? SulphurDioxide { get; set; }
}

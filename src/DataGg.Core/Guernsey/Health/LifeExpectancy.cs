using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Health;

/// <summary>Life expectancy at birth and at 65, three-year averages.</summary>
public class LifeExpectancy
{
    [JsonPropertyName("Period")]
    public string Period { get; set; }

    [JsonPropertyName("At birth, male")]
    public double? AtBirthMale { get; set; }

    [JsonPropertyName("At birth, female")]
    public double? AtBirthFemale { get; set; }

    [JsonPropertyName("At birth, overall")]
    public double? AtBirthOverall { get; set; }

    [JsonPropertyName("At 65, male")]
    public double? At65Male { get; set; }

    [JsonPropertyName("At 65, female")]
    public double? At65Female { get; set; }

    [JsonPropertyName("At 65, overall")]
    public double? At65Overall { get; set; }
}

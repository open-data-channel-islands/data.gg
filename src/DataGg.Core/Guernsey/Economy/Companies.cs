using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Economy;

/// <summary>Companies on the Guernsey Registry at 31 March.</summary>
public class Companies
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Companies")]
    public double? Total { get; set; }
}

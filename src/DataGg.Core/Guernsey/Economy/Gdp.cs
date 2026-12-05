using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Economy;

/// <summary>Gross domestic product, nominal and real, from 2009.</summary>
public class Gdp
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Nominal GDP")]
    public double? NominalGdp { get; set; }

    [JsonPropertyName("Real GDP")]
    public double? RealGdp { get; set; }

    [JsonPropertyName("Real GDP per capita")]
    public double? RealGdpPerCapita { get; set; }
}

using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Houses;

/// <summary>Local market purchase price and rent compared with earnings.</summary>
public class Affordability
{
    [JsonPropertyName("Quarter")]
    public string Quarter { get; set; }

    [JsonPropertyName("Price to earnings ratio")]
    public double? PriceToEarnings { get; set; }

    [JsonPropertyName("Rent to earnings ratio")]
    public double? RentToEarnings { get; set; }
}

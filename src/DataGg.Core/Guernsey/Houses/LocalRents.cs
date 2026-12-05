using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Houses;

/// <summary>Local market monthly rent and rental index by quarter.</summary>
public class LocalRents
{
    [JsonPropertyName("Quarter")]
    public string Quarter { get; set; }

    [JsonPropertyName("Monthly rent")]
    public double? MonthlyRent { get; set; }

    [JsonPropertyName("Rental index")]
    public double? RentalIndex { get; set; }
}

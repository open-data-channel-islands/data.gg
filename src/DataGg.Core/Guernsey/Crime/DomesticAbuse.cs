using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Crime;

/// <summary>Domestic abuse cases referred to the police and to MARAC.</summary>
public class DomesticAbuse
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Cases referred to police")]
    public double? CasesReferredToPolice { get; set; }

    [JsonPropertyName("Repeat incidents percent")]
    public double? RepeatIncidentsPercent { get; set; }

    [JsonPropertyName("Cases referred to MARAC")]
    public double? CasesReferredToMarac { get; set; }

    [JsonPropertyName("Repeat MARAC cases percent")]
    public double? RepeatMaracCasesPercent { get; set; }
}

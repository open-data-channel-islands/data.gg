using System;
using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Benefits;

/// <summary>The Guernsey Insurance Fund's net assets at the end of a year, in millions of pounds.</summary>
public class InsuranceFund
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Net assets")]
    public double? NetAssets { get; set; }
}

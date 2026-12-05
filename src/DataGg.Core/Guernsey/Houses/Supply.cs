using System;
using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Houses;

/// <summary>Homes created and removed in a year.</summary>
public class Supply
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Created")]
    public long? Created { get; set; }

    [JsonPropertyName("Removed")]
    public long? Removed { get; set; }

    [JsonPropertyName("Net change")]
    public long? NetChange { get; set; }

    [JsonPropertyName("Affordable")]
    public long? Affordable { get; set; }

    [JsonPropertyName("Private")]
    public long? Private { get; set; }
}

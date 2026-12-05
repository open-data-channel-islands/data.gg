using System;
using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Health;

/// <summary>The share of deaths from one group of causes.</summary>
public class CausesOfDeath
{
    [JsonPropertyName("Cause")]
    public string Cause { get; set; }

    [JsonPropertyName("All")]
    public double? All { get; set; }

    [JsonPropertyName("Males")]
    public double? Males { get; set; }

    [JsonPropertyName("Females")]
    public double? Females { get; set; }
}

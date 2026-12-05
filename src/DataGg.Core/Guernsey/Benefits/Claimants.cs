using System;
using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Benefits;

/// <summary>People claiming each social insurance benefit at the end of a year.</summary>
public class Claimants
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Pension")]
    public long? Pension { get; set; }

    [JsonPropertyName("Incapacity")]
    public long? Incapacity { get; set; }

    [JsonPropertyName("Sickness")]
    public long? Sickness { get; set; }

    [JsonPropertyName("Bereavement")]
    public long? Bereavement { get; set; }

    [JsonPropertyName("Unemployment")]
    public long? Unemployment { get; set; }

    [JsonPropertyName("Industrial disablement")]
    public long? IndustrialDisablement { get; set; }
}

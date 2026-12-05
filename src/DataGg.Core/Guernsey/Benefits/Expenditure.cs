using System;
using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Benefits;

/// <summary>Social insurance benefits paid in a year, in millions of pounds.</summary>
public class Expenditure
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Pension")]
    public double? Pension { get; set; }

    [JsonPropertyName("Incapacity")]
    public double? Incapacity { get; set; }

    [JsonPropertyName("Sickness")]
    public double? Sickness { get; set; }

    [JsonPropertyName("Parental")]
    public double? Parental { get; set; }

    [JsonPropertyName("Bereavement")]
    public double? Bereavement { get; set; }

    [JsonPropertyName("Unemployment")]
    public double? Unemployment { get; set; }

    [JsonPropertyName("Total")]
    public double? Total { get; set; }
}

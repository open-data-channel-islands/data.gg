using System;
using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Tourism;

/// <summary>Visitor accommodation occupancy in a month.</summary>
public class Occupancy
{
    [JsonPropertyName("Date")]
    public DateTime Date { get; set; }

    [JsonPropertyName("Occupancy")]
    public double? Percent { get; set; }

    [JsonPropertyName("Method")]
    public string Method { get; set; }
}

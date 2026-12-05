using System;
using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Tourism;

/// <summary>The most people visitor accommodation can sleep.</summary>
public class AccommodationCapacity
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Capacity")]
    public long? Capacity { get; set; }
}

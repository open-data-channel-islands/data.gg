using System;
using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Tourism;

/// <summary>Visitors leaving the island in a quarter, by kind of visit.</summary>
public class Visitors
{
    [JsonPropertyName("Quarter")]
    public string Quarter { get; set; }

    [JsonPropertyName("Staying visitors")]
    public long? StayingVisitors { get; set; }

    [JsonPropertyName("Day trippers")]
    public long? DayTrippers { get; set; }

    [JsonPropertyName("Yacht")]
    public long? Yacht { get; set; }

    [JsonPropertyName("Cruise")]
    public long? Cruise { get; set; }

    [JsonPropertyName("Total")]
    public long? Total { get; set; }

    [JsonPropertyName("Bed nights")]
    public long? BedNights { get; set; }

    [JsonPropertyName("Average stay")]
    public double? AverageStay { get; set; }
}

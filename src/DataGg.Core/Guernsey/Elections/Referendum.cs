using System;
using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Elections;

/// <summary>An option in the 2018 referendum on the voting system.</summary>
public class Referendum
{
    [JsonPropertyName("Option")]
    public string Option { get; set; }

    [JsonPropertyName("System")]
    public string System { get; set; }

    [JsonPropertyName("First preferences")]
    public long FirstPreferences { get; set; }

    [JsonPropertyName("Final round")]
    public long? FinalRound { get; set; }
}

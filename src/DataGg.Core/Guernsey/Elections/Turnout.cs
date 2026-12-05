using System;
using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Elections;

/// <summary>The electoral roll and turnout at a general election.</summary>
public class Turnout
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Electoral roll")]
    public long ElectoralRoll { get; set; }

    [JsonPropertyName("Voters")]
    public long Voters { get; set; }

    [JsonPropertyName("Turnout")]
    public double TurnoutPercent { get; set; }
}

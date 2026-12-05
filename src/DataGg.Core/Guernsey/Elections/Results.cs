using System;
using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Elections;

/// <summary>A candidate's votes at a general election.</summary>
public class Results
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Candidate")]
    public string Candidate { get; set; }

    [JsonPropertyName("Party")]
    public string Party { get; set; }

    [JsonPropertyName("Votes")]
    public long Votes { get; set; }

    [JsonPropertyName("Elected")]
    public bool Elected { get; set; }
}

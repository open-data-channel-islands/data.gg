using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Deputies;

/// <summary>
/// One member of the States of Deliberation and how they voted in every recorded electronic vote.
/// Counted from the States' voting records; each vote is one of the five outcomes below.
/// </summary>
public class Voting
{
    [JsonPropertyName("Id")]
    public long Id { get; set; }

    [JsonPropertyName("Name")]
    public string Name { get; set; }

    /// <summary>The copy of the member's official photo held on this site.</summary>
    [JsonPropertyName("Photo")]
    public string Photo { get; set; }

    /// <summary>The member's page on the States' voting records site.</summary>
    [JsonPropertyName("Profile")]
    public string Profile { get; set; }

    /// <summary>True when the member has a vote recorded at the most recent meeting.</summary>
    [JsonPropertyName("Current")]
    public bool Current { get; set; }

    [JsonPropertyName("First vote")]
    public string FirstVote { get; set; }

    [JsonPropertyName("Last vote")]
    public string LastVote { get; set; }

    [JsonPropertyName("Votes")]
    public long Votes { get; set; }

    [JsonPropertyName("Pour")]
    public long Pour { get; set; }

    [JsonPropertyName("Contre")]
    public long Contre { get; set; }

    [JsonPropertyName("Ne vote pas")]
    public long NeVotePas { get; set; }

    [JsonPropertyName("Did not vote")]
    public long DidNotVote { get; set; }

    [JsonPropertyName("Absent")]
    public long Absent { get; set; }

    /// <summary>Share of the member's recorded votes where they were not marked absent.</summary>
    [JsonPropertyName("Present percent")]
    public double PresentPercent { get; set; }
}

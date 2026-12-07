using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Deputies;

/// <summary>One meeting of the States of Deliberation: how many votes were held and how members voted in them.</summary>
public class Meetings
{
    [JsonPropertyName("Date")]
    public string Date { get; set; }

    [JsonPropertyName("Title")]
    public string Title { get; set; }

    /// <summary>The meeting's page on the States' voting records site.</summary>
    [JsonPropertyName("Record")]
    public string Record { get; set; }

    /// <summary>Propositions put to a recorded vote.</summary>
    [JsonPropertyName("Votes held")]
    public long VotesHeld { get; set; }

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

    /// <summary>Share of all the individual votes at the meeting that were marked absent.</summary>
    [JsonPropertyName("Absent percent")]
    public double AbsentPercent { get; set; }
}

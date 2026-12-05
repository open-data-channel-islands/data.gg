using System;
using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Sailings;

public class Harbour
{
    /// <summary>The harbour's own number for this port call. An arrival and its departure share it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string Id { get; set; }

    public string Vessel { get; set; }

    /// <summary>The time first scheduled.</summary>
    public DateTimeOffset Time { get; set; }
    public string Type { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public string Destination { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public string Departed { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public string Source { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public string Arrived { get; set; }

    /// <summary>The time now expected, which moves as the harbour revises it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? Expected { get; set; }

    /// <summary>When the vessel actually arrived or left, once it has.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? Actual { get; set; }

    /// <summary>The harbour's status for the port call, such as "Authorised" or "Finalised".</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string Status { get; set; }

    public bool Delayed { get; set; }
    public bool Cancelled { get; set; }
}

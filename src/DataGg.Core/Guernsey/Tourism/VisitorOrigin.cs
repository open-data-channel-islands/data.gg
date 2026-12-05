using System;
using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Tourism;

/// <summary>Visitors in a quarter by where they live.</summary>
public class VisitorOrigin
{
    [JsonPropertyName("Quarter")]
    public string Quarter { get; set; }

    [JsonPropertyName("UK")]
    public long? Uk { get; set; }

    [JsonPropertyName("Jersey")]
    public long? Jersey { get; set; }

    [JsonPropertyName("France")]
    public long? France { get; set; }

    [JsonPropertyName("Rest of world")]
    public long? RestOfWorld { get; set; }

    [JsonPropertyName("Cruise and yacht")]
    public long? CruiseAndYacht { get; set; }
}

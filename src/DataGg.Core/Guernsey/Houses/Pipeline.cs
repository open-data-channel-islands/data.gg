using System;
using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Houses;

/// <summary>Homes with planning permission.</summary>
public class Pipeline
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Pipeline")]
    public long? Homes { get; set; }

    [JsonPropertyName("Permitted")]
    public long? Permitted { get; set; }
}

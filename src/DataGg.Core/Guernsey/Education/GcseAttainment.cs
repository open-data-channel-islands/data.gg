using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Education;

/// <summary>Attainment 8: a student's average grade across eight GCSE subjects including English and maths.</summary>
public class GcseAttainment
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("States-maintained schools")]
    public double? StatesMaintainedSchools { get; set; }

    [JsonPropertyName("Bailiwick")]
    public double? Bailiwick { get; set; }

    [JsonPropertyName("England")]
    public double? England { get; set; }
}

using System;
using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Health;

/// <summary>Hospital waiting time performance in a year.</summary>
public class WaitingTimes
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Emergency department within 4 hours")]
    public double? EmergencyWithinFourHours { get; set; }

    [JsonPropertyName("Referrals seen in time")]
    public double? ReferralsSeenInTime { get; set; }

    [JsonPropertyName("Outpatients seen in time")]
    public double? OutpatientsSeenInTime { get; set; }

    [JsonPropertyName("Inpatients seen in time")]
    public double? InpatientsSeenInTime { get; set; }

    [JsonPropertyName("Emergency department attendances")]
    public long? EmergencyAttendances { get; set; }

    [JsonPropertyName("Inpatient waiting list")]
    public long? InpatientWaitingList { get; set; }
}

using System;

namespace DataGg.Core.Types;

public class DataJson
{
    public int Id { get; set; }
    public int DataSetId { get; set; }
    public DateTime Stamp { get; set; }
    public string Json { get; set; }
    public bool Draft { get; set; }

    /// <summary>The last day the data in this version covers; null when not recorded.</summary>
    public DateTime? DataTo { get; set; }
}
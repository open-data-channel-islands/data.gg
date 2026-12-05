using System;
using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Economy;

/// <summary>States tax income in a year by source, in millions of pounds.</summary>
public class TaxIncome
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Income tax, individuals")]
    public double? IncomeTaxIndividuals { get; set; }

    [JsonPropertyName("Income tax, companies")]
    public double? IncomeTaxCompanies { get; set; }

    [JsonPropertyName("Income tax, distributed profits")]
    public double? IncomeTaxDistributedProfits { get; set; }

    [JsonPropertyName("Excise and import duties")]
    public double? ExciseAndImportDuties { get; set; }

    [JsonPropertyName("Property tax")]
    public double? PropertyTax { get; set; }

    [JsonPropertyName("Document duty")]
    public double? DocumentDuty { get; set; }
}

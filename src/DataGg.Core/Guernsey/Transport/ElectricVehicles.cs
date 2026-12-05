using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Transport;

/// <summary>Registered electric and hybrid vehicles.</summary>
public class ElectricVehicles
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Electric vehicles")]
    public double? Electric { get; set; }

    [JsonPropertyName("Electric motorcycles")]
    public double? ElectricMotorcycles { get; set; }

    [JsonPropertyName("Hybrid vehicles")]
    public double? HybridVehicles { get; set; }
}

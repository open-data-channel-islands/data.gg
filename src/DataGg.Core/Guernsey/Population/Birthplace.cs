using System.Text.Json.Serialization;

namespace DataGg.Core.Guernsey.Population;

/// <summary>People resident at 31 March by place of birth, as first published.</summary>
public class Birthplace
{
    [JsonPropertyName("Year")]
    public long Year { get; set; }

    [JsonPropertyName("Guernsey")]
    public long? Guernsey { get; set; }

    [JsonPropertyName("Alderney")]
    public long? Alderney { get; set; }

    [JsonPropertyName("IsleOfMan")]
    public long? IsleOfMan { get; set; }

    [JsonPropertyName("Jersey")]
    public long? Jersey { get; set; }

    [JsonPropertyName("Sark")]
    public long? Sark { get; set; }

    [JsonPropertyName("Austria")]
    public long? Austria { get; set; }

    [JsonPropertyName("Belgium")]
    public long? Belgium { get; set; }

    [JsonPropertyName("Bulgaria")]
    public long? Bulgaria { get; set; }

    [JsonPropertyName("CzechRepublic")]
    public long? CzechRepublic { get; set; }

    [JsonPropertyName("Denmark")]
    public long? Denmark { get; set; }

    [JsonPropertyName("Finland")]
    public long? Finland { get; set; }

    [JsonPropertyName("France")]
    public long? France { get; set; }

    [JsonPropertyName("Germany")]
    public long? Germany { get; set; }

    [JsonPropertyName("Greece")]
    public long? Greece { get; set; }

    [JsonPropertyName("Hungary")]
    public long? Hungary { get; set; }

    [JsonPropertyName("Italy")]
    public long? Italy { get; set; }

    [JsonPropertyName("Latvia")]
    public long? Latvia { get; set; }

    [JsonPropertyName("Lithuania")]
    public long? Lithuania { get; set; }

    [JsonPropertyName("Malta")]
    public long? Malta { get; set; }

    [JsonPropertyName("Netherlands")]
    public long? Netherlands { get; set; }

    [JsonPropertyName("Poland")]
    public long? Poland { get; set; }

    [JsonPropertyName("Portugal")]
    public long? Portugal { get; set; }

    [JsonPropertyName("Romania")]
    public long? Romania { get; set; }

    [JsonPropertyName("RussianFederation")]
    public long? RussianFederation { get; set; }

    [JsonPropertyName("Slovakia")]
    public long? Slovakia { get; set; }

    [JsonPropertyName("Spain")]
    public long? Spain { get; set; }

    [JsonPropertyName("Sweden")]
    public long? Sweden { get; set; }

    [JsonPropertyName("Serbia")]
    public long? Serbia { get; set; }

    [JsonPropertyName("Switzerland")]
    public long? Switzerland { get; set; }

    [JsonPropertyName("Ukraine")]
    public long? Ukraine { get; set; }

    [JsonPropertyName("OtherEurope")]
    public long? OtherEurope { get; set; }

    [JsonPropertyName("Egypt")]
    public long? Egypt { get; set; }

    [JsonPropertyName("Ghana")]
    public long? Ghana { get; set; }

    [JsonPropertyName("Kenya")]
    public long? Kenya { get; set; }

    [JsonPropertyName("Mauritius")]
    public long? Mauritius { get; set; }

    [JsonPropertyName("Nigeria")]
    public long? Nigeria { get; set; }

    [JsonPropertyName("SouthAfrica")]
    public long? SouthAfrica { get; set; }

    [JsonPropertyName("Uganda")]
    public long? Uganda { get; set; }

    [JsonPropertyName("Zambia")]
    public long? Zambia { get; set; }

    [JsonPropertyName("Zimbabwe")]
    public long? Zimbabwe { get; set; }

    [JsonPropertyName("OtherAfrica")]
    public long? OtherAfrica { get; set; }

    [JsonPropertyName("Bangladesh")]
    public long? Bangladesh { get; set; }

    [JsonPropertyName("China")]
    public long? China { get; set; }

    [JsonPropertyName("India")]
    public long? India { get; set; }

    [JsonPropertyName("Malaysia")]
    public long? Malaysia { get; set; }

    [JsonPropertyName("Pakistan")]
    public long? Pakistan { get; set; }

    [JsonPropertyName("Philippines")]
    public long? Philippines { get; set; }

    [JsonPropertyName("Singapore")]
    public long? Singapore { get; set; }

    [JsonPropertyName("Thailand")]
    public long? Thailand { get; set; }

    [JsonPropertyName("OtherAsia")]
    public long? OtherAsia { get; set; }

    [JsonPropertyName("Australia")]
    public long? Australia { get; set; }

    [JsonPropertyName("NewZealand")]
    public long? NewZealand { get; set; }

    [JsonPropertyName("OtherAustralasia")]
    public long? OtherAustralasia { get; set; }

    [JsonPropertyName("Canada")]
    public long? Canada { get; set; }

    [JsonPropertyName("Jamaica")]
    public long? Jamaica { get; set; }

    [JsonPropertyName("UnitedStates")]
    public long? UnitedStates { get; set; }

    [JsonPropertyName("OtherNorthAmerica")]
    public long? OtherNorthAmerica { get; set; }

    [JsonPropertyName("Brazil")]
    public long? Brazil { get; set; }

    [JsonPropertyName("Venezuela")]
    public long? Venezuela { get; set; }

    [JsonPropertyName("OtherSouthAmerica")]
    public long? OtherSouthAmerica { get; set; }

    [JsonPropertyName("England")]
    public long? England { get; set; }

    [JsonPropertyName("Northern Ireland")]
    public long? NorthernIreland { get; set; }

    [JsonPropertyName("Republic of Ireland")]
    public long? RepublicOfIreland { get; set; }

    [JsonPropertyName("Scotland")]
    public long? Scotland { get; set; }

    [JsonPropertyName("Wales")]
    public long? Wales { get; set; }

    [JsonPropertyName("UnitedKingdom not specified")]
    public long? UnitedKingdomNotSpecified { get; set; }

    [JsonPropertyName("OtherUnitedKingdomBritishOverseasTerritories")]
    public long? OtherUnitedKingdomBritishOverseasTerritories { get; set; }

    [JsonPropertyName("Country of birth unknown")]
    public long? CountryOfBirthUnknown { get; set; }
}

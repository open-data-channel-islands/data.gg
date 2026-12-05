using System;
using System.Collections.Generic;
using System.Linq;
using DataGg.Core.Types;

namespace DataGg.Web.Charts;

// Charts for the datasets taken from the Guernsey Facts and Figures supplementary data.
public static partial class ChartCatalog
{
    private static readonly Dictionary<string, Func<DataCache, ChartSpec>> MoreBuilders = new(StringComparer.OrdinalIgnoreCase)
    {
        ["education-gcse-attainment"] = EducationGcseAttainment,
        ["economy-gdp"] = EconomyGdp,
        ["economy-gdp-per-capita"] = EconomyGdpPerCapita,
        ["economy-companies"] = EconomyCompanies,
        ["economy-freight"] = EconomyFreight,
        ["environment-air-quality"] = EnvironmentAirQuality,
        ["environment-asian-hornets"] = EnvironmentAsianHornets,
        ["environment-cattle"] = EnvironmentCattle,
        ["fishing-catches"] = FishingCatches,
        ["health-life-expectancy"] = HealthLifeExpectancy,
        ["health-life-expectancy-at-65"] = HealthLifeExpectancyAt65,
        ["transport-electric-vehicles"] = TransportElectricVehicles,
        ["weather-sea-temperature"] = WeatherSeaTemperature,
        ["weather-fog"] = WeatherFog,
        ["housing-rents"] = HousingRents,
        ["housing-affordability"] = HousingAffordability,
        ["crime-domestic-abuse"] = CrimeDomesticAbuse
    };

    private static ChartSpec EducationGcseAttainment(DataCache data) => new()
    {
        Title = "GCSE Attainment 8 scores",
        Kind = "column",
        YTitle = "Average Attainment 8 score",
        Decimals = 1,
        Series = Yearly(data.EducationGcseAttainment, r => r.Year,
            ("States-maintained schools", r => r.StatesMaintainedSchools),
            ("Bailiwick", r => r.Bailiwick),
            ("England", r => r.England)),
        Note = "The Bailiwick figure includes the grant-aided colleges. 2020 and 2021 are left out: exams were cancelled and grades were set by teachers. The latest year is provisional, and England's figure for it is published later.",
        DataFiles = ["education/gcse_attainment.json"]
    };

    private static ChartSpec EconomyGdp(DataCache data) => new()
    {
        Title = "Gross domestic product",
        YTitle = "GDP",
        Prefix = "£",
        Suffix = "m",
        Series = Yearly(data.EconomyGdp, r => r.Year,
            ("Real GDP (2023 prices)", r => r.RealGdp),
            ("Nominal GDP", r => r.NominalGdp)),
        Note = "Real GDP is restated in 2023 prices, so it shows growth with inflation taken out. Nominal GDP is in the prices of each year.",
        DataFiles = ["economy/gdp.json"]
    };

    private static ChartSpec EconomyGdpPerCapita(DataCache data) => new()
    {
        Title = "Real GDP per person",
        YTitle = "GDP per person",
        Prefix = "£",
        Series = Yearly(data.EconomyGdp, r => r.Year, ("Real GDP per person (2023 prices)", r => r.RealGdpPerCapita)),
        DataFiles = ["economy/gdp.json"]
    };

    private static ChartSpec EconomyCompanies(DataCache data) => new()
    {
        Title = "Companies on the Guernsey Registry",
        Kind = "column",
        YTitle = "Companies",
        Series = Yearly(data.EconomyCompanies, r => r.Year, ("Companies", r => r.Total)),
        DataFiles = ["economy/companies.json"]
    };

    private static ChartSpec EconomyFreight(DataCache data) => new()
    {
        Title = "Freight imports and exports",
        Kind = "column",
        YTitle = "Tonnes",
        Series = Yearly(data.EconomyFreight, r => r.Year, ("Imports", r => r.Imports), ("Exports", r => r.Exports)),
        Note = "Freight through St Peter Port harbour, St Sampson's harbour and the airport.",
        DataFiles = ["economy/freight.json"]
    };

    private static ChartSpec EnvironmentAirQuality(DataCache data) => new()
    {
        Title = "Nitrogen dioxide and sulphur dioxide in the air",
        YTitle = "Micrograms per cubic metre",
        Decimals = 1,
        Series = Yearly(data.EnvironmentAirQuality, r => r.Year,
            ("Nitrogen dioxide", r => r.NitrogenDioxide),
            ("Sulphur dioxide", r => r.SulphurDioxide)),
        DataFiles = ["environment/air_quality.json"]
    };

    private static ChartSpec EnvironmentAsianHornets(DataCache data) => new()
    {
        Title = "Asian hornets",
        Kind = "column",
        YTitle = "Count",
        Series = Yearly(data.EnvironmentAsianHornets, r => r.Year,
            ("Confirmed sightings", r => r.ConfirmedSightings),
            ("Queens captured", r => r.QueensCaptured),
            ("Secondary nests", r => r.SecondaryNests)),
        DataFiles = ["environment/asian_hornets.json"]
    };

    private static ChartSpec EnvironmentCattle(DataCache data) => new()
    {
        Title = "Cattle",
        Kind = "column",
        Stacked = true,
        YTitle = "Cattle",
        Series = Yearly(data.EnvironmentCattle, r => r.Year,
            ("On dairy farms", r => r.CattleOnDairyFarms),
            ("Elsewhere", r => r.OtherCattle)),
        DataFiles = ["environment/cattle.json"]
    };

    private static ChartSpec FishingCatches(DataCache data) => new()
    {
        Title = "Fish and shellfish landed",
        Kind = "column",
        Stacked = true,
        YTitle = "Tonnes",
        Series = Yearly(data.FishingCatches, r => r.Year,
            ("Edible crab", r => r.EdibleCrab),
            ("Lobster", r => r.Lobster),
            ("Spider crab", r => r.SpiderCrab),
            ("Scallop and other shellfish", r => r.ScallopAndOtherShellfish),
            ("Wetfish", r => r.Wetfish)),
        DataFiles = ["fishing/catches.json"]
    };

    private static ChartSpec HealthLifeExpectancy(DataCache data)
    {
        var rows = data.HealthLifeExpectancy.OrderBy(r => r.Period).ToList();

        return new ChartSpec
        {
            Title = "Life expectancy at birth",
            XType = "category",
            XTitle = "Three-year period",
            Categories = rows.Select(r => r.Period.Replace("-", "–")).ToArray(),
            YTitle = "Years",
            Decimals = 1,
            Series =
            [
                new ChartSeries { Name = "Female", Data = rows.Select(r => (object)r.AtBirthFemale).ToList() },
                new ChartSeries { Name = "Male", Data = rows.Select(r => (object)r.AtBirthMale).ToList() },
                new ChartSeries { Name = "Overall", Data = rows.Select(r => (object)r.AtBirthOverall).ToList() }
            ],
            Note = "Each figure is an average over three years.",
            DataFiles = ["health/life_expectancy.json"]
        };
    }

    private static ChartSpec HealthLifeExpectancyAt65(DataCache data)
    {
        var rows = data.HealthLifeExpectancy.OrderBy(r => r.Period).ToList();

        return new ChartSpec
        {
            Title = "Life expectancy at 65",
            XType = "category",
            XTitle = "Three-year period",
            Categories = rows.Select(r => r.Period.Replace("-", "–")).ToArray(),
            YTitle = "Further years",
            Decimals = 1,
            Series =
            [
                new ChartSeries { Name = "Female", Data = rows.Select(r => (object)r.At65Female).ToList() },
                new ChartSeries { Name = "Male", Data = rows.Select(r => (object)r.At65Male).ToList() },
                new ChartSeries { Name = "Overall", Data = rows.Select(r => (object)r.At65Overall).ToList() }
            ],
            Note = "The further years a 65 year old can expect to live, averaged over three years.",
            DataFiles = ["health/life_expectancy.json"]
        };
    }

    private static ChartSpec TransportElectricVehicles(DataCache data) => new()
    {
        Title = "Electric and hybrid vehicles",
        YTitle = "Vehicles",
        Series = Yearly(data.TransportElectricVehicles, r => r.Year,
            ("Electric vehicles", r => r.Electric),
            ("Hybrid vehicles", r => r.HybridVehicles),
            ("Electric motorcycles", r => r.ElectricMotorcycles)),
        Note = "Registered at the end of each year. Electric vehicles excludes motorcycles.",
        DataFiles = ["transport/electric_vehicles.json"]
    };

    private static ChartSpec WeatherSeaTemperature(DataCache data) => new()
    {
        Title = "Sea temperature",
        YTitle = "Temperature",
        Suffix = "°C",
        Decimals = 1,
        Series = Yearly(data.WeatherSeaTemperature, r => r.Year,
            ("Highest recorded", r => r.Maximum),
            ("Average", r => r.Average),
            ("Lowest recorded", r => r.Minimum)),
        DataFiles = ["weather/sea_temperature.json"]
    };

    private static ChartSpec WeatherFog(DataCache data) => new()
    {
        Title = "Days with fog at the airport",
        Kind = "column",
        YTitle = "Days",
        Series = Yearly(data.WeatherFog, r => r.Year, ("Days with fog", r => r.Days)),
        Note = "Days when visibility fell below 600 metres during airport operating hours.",
        DataFiles = ["weather/fog.json"]
    };

    private static ChartSpec HousingRents(DataCache data) => new()
    {
        Title = "Local market monthly rent",
        XFormat = "quarter",
        YTitle = "Monthly rent",
        Prefix = "£",
        Series = [Dated(data.HousingLocalRents.OrderBy(r => ParseQuarter(r.Quarter)), r => ParseQuarter(r.Quarter), "Average monthly rent", r => r.MonthlyRent)],
        Note = "The mix-adjusted average rent for local market property.",
        DataFiles = ["houses/local_rents.json"]
    };

    private static ChartSpec HousingAffordability(DataCache data) => new()
    {
        Title = "House prices compared with earnings",
        XFormat = "quarter",
        YTitle = "Years of earnings",
        Decimals = 1,
        Series = [Dated(data.HousingAffordability.OrderBy(r => ParseQuarter(r.Quarter)), r => ParseQuarter(r.Quarter), "Price to earnings ratio", r => r.PriceToEarnings)],
        Note = "The average local market purchase price divided by median annual earnings.",
        DataFiles = ["houses/affordability.json"]
    };

    private static ChartSpec CrimeDomesticAbuse(DataCache data) => new()
    {
        Title = "Domestic abuse cases",
        Kind = "column",
        YTitle = "Cases",
        Series = Yearly(data.CrimeDomesticAbuse, r => r.Year,
            ("Referred to police", r => r.CasesReferredToPolice),
            ("Referred to MARAC", r => r.CasesReferredToMarac)),
        Note = "MARAC is the multi-agency conference that handles the highest-risk cases.",
        DataFiles = ["crime/domestic_abuse.json"]
    };
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace DataGg.Web.Charts;

/// <summary>A heading on a topic's chart page and the chart from <see cref="ChartCatalog"/> beneath it.</summary>
public record ChartSection(string Id, string Heading, string Chart);

public record ChartPage(string Title, params ChartSection[] Sections);

/// <summary>Which charts appear on each topic's page, keyed by the topic's URL stub (/Charts/{stub}).</summary>
public static class ChartPages
{
    private static readonly Dictionary<string, ChartPage> Pages = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Buses"] = new("Buses",
            new ChartSection("seasonal", "Month by month, year on year", "bus-usage-seasonal"),
            new ChartSection("usage", "Passengers over time", "bus-usage")),

        ["Crime"] = new("Crime",
            new ChartSection("totals", "Crimes reported and detected", "crime-totals"),
            new ChartSection("offences", "Most reported offences", "crime-offences"),
            new ChartSection("prison", "Prison population", "prison-population"),
            new ChartSection("worried", "Worry about crime", "crime-worried"),
            new ChartSection("domestic-abuse", "Domestic abuse", "crime-domestic-abuse")),

        ["Benefits"] = new("Benefits",
            new ChartSection("pension", "People receiving a States pension", "benefits-pension"),
            new ChartSection("expenditure", "Benefits paid", "benefits-expenditure"),
            new ChartSection("claimants", "Other benefit claimants", "benefits-claimants"),
            new ChartSection("insurance-fund", "Guernsey Insurance Fund", "benefits-insurance-fund")),

        ["Earnings"] = new("Earnings",
            new ChartSection("sex", "Earnings by sex", "earnings-sex"),
            new ChartSection("sector", "Earnings by sector", "earnings-sector"),
            new ChartSection("age", "Earnings by age group", "earnings-age-group")),

        ["Economy"] = new("Economy",
            new ChartSection("gdp", "Gross domestic product", "economy-gdp"),
            new ChartSection("gdp-per-capita", "GDP per person", "economy-gdp-per-capita"),
            new ChartSection("companies", "Registered companies", "economy-companies"),
            new ChartSection("freight", "Freight", "economy-freight"),
            new ChartSection("tax-income", "Tax income", "economy-tax-income")),

        ["Education"] = new("Education",
            new ChartSection("attainment-8", "GCSE Attainment 8", "education-gcse-attainment"),
            new ChartSection("gcse", "GCSE results to 2022", "education-gcse-overall"),
            new ChartSection("gcse-schools", "GCSE results by school", "education-gcse-school"),
            new ChartSection("a-level", "A level grades", "education-a-level"),
            new ChartSection("btec", "BTEC grades", "education-btec"),
            new ChartSection("students-in-uk", "Students studying in the UK", "education-students-in-uk")),

        ["Deputies"] = new("Deputies",
            new ChartSection("present", "Present for votes", "deputies-present"),
            new ChartSection("votes", "How members voted", "deputies-votes"),
            new ChartSection("meeting-absence", "Absences by meeting", "deputies-meeting-absence"),
            new ChartSection("meeting-votes", "Votes held by meeting", "deputies-meeting-votes")),

        ["Elections"] = new("Elections",
            new ChartSection("turnout", "Turnout", "elections-turnout"),
            new ChartSection("roll", "Electoral roll and voters", "elections-roll"),
            new ChartSection("results-2025", "2025 general election", "elections-results-2025"),
            new ChartSection("results-2020", "2020 general election", "elections-results-2020"),
            new ChartSection("referendum", "2018 referendum", "elections-referendum")),

        ["Emissions"] = new("Emissions",
            new ChartSection("sources", "By source", "emission-sources"),
            new ChartSection("types", "By type of gas", "emission-types")),

        ["Employment"] = new("Employment",
            new ChartSection("totals", "Totals", "employment-totals"),
            new ChartSection("sex", "Employees by sex", "employment-sex"),
            new ChartSection("sector", "Employment by sector", "employment-sector")),

        ["Energy"] = new("Energy",
            new ChartSection("consumption", "Electricity consumption", "energy-consumption"),
            new ChartSection("importedVsGenerated", "Imported vs generated", "energy-imported-vs-generated"),
            new ChartSection("renewable", "Renewable share", "energy-renewable"),
            new ChartSection("gas", "Gas usage", "energy-gas"),
            new ChartSection("oil", "Oil imports", "energy-oil")),

        ["Environment"] = new("Environment",
            new ChartSection("air-quality", "Air quality", "environment-air-quality"),
            new ChartSection("asian-hornets", "Asian hornets", "environment-asian-hornets"),
            new ChartSection("cattle", "Cattle", "environment-cattle")),

        ["Finance"] = new("Finance",
            new ChartSection("deposits", "Bank deposits", "finance-deposits"),
            new ChartSection("licences", "Licensed banks", "finance-licences"),
            new ChartSection("funds-value", "Value of funds under management", "finance-funds-nav"),
            new ChartSection("funds", "Number of funds", "finance-funds-count")),

        ["FireAndRescue"] = new("Fire and Rescue",
            new ChartSection("attendances", "Attendances", "fire-attendances")),

        ["Fishing"] = new("Fishing",
            new ChartSection("catches", "Fish and shellfish landed", "fishing-catches")),

        ["GovernmentSpending"] = new("Government Spending",
            new ChartSection("breakdown", "Spending by area", "government-spending")),

        ["Health"] = new("Health",
            new ChartSection("bed-days", "Hospital bed days by specialty", "health-bed-days"),
            new ChartSection("bed-days-by-cause", "Medical unit bed days by cause", "health-bed-days-by-cause"),
            new ChartSection("screenings", "Chest and heart screenings", "health-screenings"),
            new ChartSection("life-expectancy", "Life expectancy at birth", "health-life-expectancy"),
            new ChartSection("life-expectancy-at-65", "Life expectancy at 65", "health-life-expectancy-at-65"),
            new ChartSection("waiting-times", "Waiting times", "health-waiting-times"),
            new ChartSection("emergency-attendances", "Emergency department attendances", "health-emergency-attendances"),
            new ChartSection("waiting-list", "Inpatient waiting list", "health-inpatient-waiting-list"),
            new ChartSection("causes-of-death", "Causes of death", "health-causes-of-death"),
            new ChartSection("concerns", "Concerns found at screenings", "health-concerns")),

        ["Housing"] = new("Housing",
            new ChartSection("mean-avg", "Mean price, local market", "housing-mean-price"),
            new ChartSection("median", "Median price, local and open market", "housing-median-prices"),
            new ChartSection("transactions", "Sales per quarter", "housing-transactions"),
            new ChartSection("units", "Housing units", "housing-units"),
            new ChartSection("types", "Units by type", "housing-types"),
            new ChartSection("rents", "Local market rents", "housing-rents"),
            new ChartSection("affordability", "Prices compared with earnings", "housing-affordability"),
            new ChartSection("bedrooms", "Units by bedrooms", "housing-bedrooms"),
            new ChartSection("supply", "Homes created and removed", "housing-supply"),
            new ChartSection("supply-tenure", "Net new homes by tenure", "housing-supply-tenure"),
            new ChartSection("pipeline", "Homes with planning permission", "housing-pipeline")),

        ["Inflation"] = new("Inflation",
            new ChartSection("annual", "Annual inflation rate", "inflation-annual"),
            new ChartSection("changes", "RPI index since 1949", "inflation-index"),
            new ChartSection("rpi", "RPI by group", "inflation-rpi-groups"),
            new ChartSection("rpix", "RPIX by group", "inflation-rpix-groups")),

        ["OverseasAid"] = new("Overseas Aid",
            new ChartSection("aid", "Aid by region", "overseas-aid")),

        ["Population"] = new("Population",
            new ChartSection("age-bands", "Population by age band", "population-age-bands"),
            new ChartSection("age-sex", "Age and sex", "population-age-sex"),
            new ChartSection("births-deaths", "Births and deaths", "population-natural-change"),
            new ChartSection("migration", "Migration", "population-migration"),
            new ChartSection("parish", "Population by parish", "population-parish"),
            new ChartSection("birthplace", "Place of birth", "population-birthplace")),

        ["Sailings"] = new("Sailings",
            new ChartSection("punctuality", "Condor punctuality", "sailings-punctuality"),
            new ChartSection("cruise-passengers", "Cruise ship passengers", "sailings-cruise-passengers")),

        ["Tourism"] = new("Tourism",
            new ChartSection("visitors-yearly", "Visitors each year", "tourism-visitors-yearly"),
            new ChartSection("visitors", "Visitors each quarter", "tourism-visitors"),
            new ChartSection("origin", "Where visitors live", "tourism-visitor-origin"),
            new ChartSection("bed-nights", "Bed nights", "tourism-bed-nights"),
            new ChartSection("occupancy", "Accommodation occupancy", "tourism-occupancy"),
            new ChartSection("capacity", "Accommodation capacity", "tourism-accommodation-capacity"),
            new ChartSection("departures", "Departing passengers", "tourism-departures"),
            new ChartSection("airVsSea", "Passenger movements to 2023", "tourism-air-vs-sea"),
            new ChartSection("cruises", "Cruise passengers", "tourism-cruises")),

        ["Traffic"] = new("Traffic",
            new ChartSection("collisions", "Collisions", "traffic-collisions"),
            new ChartSection("severity", "Injury collisions by severity", "traffic-classifications"),
            new ChartSection("injuries", "Killed or seriously injured", "traffic-injuries"),
            new ChartSection("offences", "Most common offences", "traffic-offences")),

        ["Transport"] = new("Transport",
            new ChartSection("registered-vehicles", "Registered vehicles", "registered-vehicles"),
            new ChartSection("electric-vehicles", "Electric and hybrid vehicles", "transport-electric-vehicles")),

        ["Waste"] = new("Waste",
            new ChartSection("household", "Household waste", "waste-household"),
            new ChartSection("commercial", "Commercial and industrial waste", "waste-commercial"),
            new ChartSection("construction", "Construction and demolition waste", "waste-construction")),

        ["Water"] = new("Water",
            new ChartSection("consumption", "Water consumption", "water-consumption"),
            new ChartSection("domestic", "Domestic consumption", "water-domestic"),
            new ChartSection("storage", "Storage in use", "water-storage"),
            new ChartSection("unaccounted", "Water unaccounted for", "water-unaccounted"),
            new ChartSection("quality", "Quality compliance", "water-quality"),
            new ChartSection("nitrate", "Nitrate concentration", "water-nitrate"),
            new ChartSection("pollution", "Pollution incidents", "water-pollution")),

        ["Weather"] = new("Weather",
            new ChartSection("temperature", "Temperature", "weather-temperature"),
            new ChartSection("rainfall", "Rainfall", "weather-rainfall"),
            new ChartSection("sunshine", "Sunshine", "weather-sunshine"),
            new ChartSection("frost", "Frost days", "weather-frost-days"),
            new ChartSection("sea-temperature", "Sea temperature", "weather-sea-temperature"),
            new ChartSection("fog", "Fog", "weather-fog"))
    };

    /// <summary>
    /// The charts on a page whose data is no longer updated: every dataset behind them is marked as
    /// archived in the index. A chart that cannot be built is left where it is.
    /// </summary>
    public static HashSet<string> Archived(ChartPage page, DataGg.Core.Types.DataCache data, IEnumerable<DataGg.Core.Types.DataCategoryDto> categories)
    {
        var stale = categories.SelectMany(c => c.DataSets)
            .Where(ds => ds.Stale != null)
            .Select(ds => ds.Filename)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var archived = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var section in page.Sections)
        {
            try
            {
                var files = ChartCatalog.Build(section.Chart, data).DataFiles;
                if (files.Length > 0 && files.All(stale.Contains)) archived.Add(section.Chart);
            }
            catch (Exception)
            {
                // the chart itself reports the problem where it is drawn
            }
        }

        return archived;
    }

    /// <summary>How many charts the topic pages hold between them.</summary>
    public static int ChartCount => Pages.Values.Sum(page => page.Sections.Length);

    /// <summary>Where a chart from the catalogue appears: its topic stub and the id of its section, or null.</summary>
    public static (string Stub, string SectionId)? Locate(string chart)
    {
        foreach (var page in Pages)
        {
            foreach (var section in page.Value.Sections)
            {
                if (string.Equals(section.Chart, chart, StringComparison.OrdinalIgnoreCase))
                {
                    return (page.Key, section.Id);
                }
            }
        }

        return null;
    }

    /// <summary>A topic's URL stub in its proper case, or null when the topic has no charts.</summary>
    public static string Stub(string stub) =>
        stub == null ? null : Pages.Keys.FirstOrDefault(key => string.Equals(key, stub, StringComparison.OrdinalIgnoreCase));

    /// <summary>The chart page for a topic, or null when the topic has no charts.</summary>
    public static ChartPage Find(string stub) =>
        stub != null && Pages.TryGetValue(stub, out var page) ? page : null;
}

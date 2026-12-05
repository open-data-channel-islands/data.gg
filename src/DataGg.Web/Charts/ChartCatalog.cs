using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DataGg.Core.Guernsey.Buses;
using DataGg.Core.Guernsey.Tourism;
using DataGg.Core.Types;

namespace DataGg.Web.Charts;

/// <summary>Every chart on the site, by name. Each builder turns cached data into a <see cref="ChartSpec"/>.</summary>
public static partial class ChartCatalog
{
    private static readonly CultureInfo Gb = CultureInfo.GetCultureInfo("en-GB");

    private static readonly string[] MonthNames =
        ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

    private static readonly Dictionary<string, Func<DataCache, ChartSpec>> Builders =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["bus-usage-seasonal"] = BusUsageSeasonal,
            ["bus-usage"] = BusUsage,
            ["prison-population"] = PrisonPopulation,
            ["earnings-sex"] = EarningsSex,
            ["emission-sources"] = EmissionSources,
            ["emission-types"] = EmissionTypes,
            ["employment-totals"] = EmploymentTotals,
            ["energy-consumption"] = EnergyConsumption,
            ["energy-imported-vs-generated"] = EnergyImportedVsGenerated,
            ["energy-renewable"] = EnergyRenewable,
            ["fire-attendances"] = FireAttendances,
            ["housing-mean-price"] = HousingMeanPrice,
            ["housing-transactions"] = HousingTransactions,
            ["inflation-annual"] = InflationAnnual,
            ["inflation-index"] = InflationIndex,
            ["inflation-rpi-groups"] = InflationRpiGroups,
            ["overseas-aid"] = OverseasAid,
            ["tourism-departures"] = TourismDepartures,
            ["tourism-air-vs-sea"] = TourismAirVsSea,
            ["registered-vehicles"] = RegisteredVehicles,
            ["waste-household"] = WasteHousehold,
            ["crime-totals"] = CrimeTotals,
            ["crime-offences"] = CrimeOffences,
            ["crime-worried"] = CrimeWorried,
            ["earnings-age-group"] = EarningsAgeGroup,
            ["earnings-sector"] = EarningsSector,
            ["education-gcse-overall"] = EducationGcseOverall,
            ["education-gcse-school"] = EducationGcseSchool,
            ["education-a-level"] = EducationALevel,
            ["education-btec"] = EducationBtec,
            ["education-students-in-uk"] = EducationStudentsInUk,
            ["employment-sector"] = EmploymentSector,
            ["employment-sex"] = EmploymentSex,
            ["energy-gas"] = EnergyGas,
            ["energy-oil"] = EnergyOil,
            ["finance-deposits"] = FinanceDeposits,
            ["finance-licences"] = FinanceLicences,
            ["finance-funds-nav"] = FinanceFundsNav,
            ["finance-funds-count"] = FinanceFundsCount,
            ["government-spending"] = GovSpending,
            ["health-screenings"] = HealthScreenings,
            ["health-concerns"] = HealthConcerns,
            ["health-bed-days"] = HealthBedDays,
            ["health-bed-days-by-cause"] = HealthBedDaysByCause,
            ["housing-median-prices"] = HousingMedianPrices,
            ["housing-units"] = HousingUnits,
            ["housing-types"] = HousingTypes,
            ["housing-bedrooms"] = HousingBedrooms,
            ["inflation-rpix-groups"] = InflationRpixGroups,
            ["population-age-bands"] = PopulationAgeBands,
            ["population-age-sex"] = PopulationAgeSex,
            ["population-natural-change"] = PopulationNaturalChange,
            ["population-migration"] = PopulationMigration,
            ["population-parish"] = PopulationParish,
            ["population-birthplace"] = PopulationBirthplace,
            ["sailings-punctuality"] = SailingsPunctuality,
            ["sailings-cruise-passengers"] = SailingsCruisePassengers,
            ["tourism-cruises"] = TourismCruises,
            ["traffic-collisions"] = TrafficCollisions,
            ["traffic-classifications"] = TrafficClassifications,
            ["traffic-injuries"] = TrafficInjuries,
            ["traffic-offences"] = TrafficOffences,
            ["waste-commercial"] = WasteCommercial,
            ["waste-construction"] = WasteConstruction,
            ["water-consumption"] = WaterConsumption,
            ["water-domestic"] = WaterDomestic,
            ["water-nitrate"] = WaterNitrate,
            ["water-pollution"] = WaterPollution,
            ["water-unaccounted"] = WaterUnaccounted,
            ["water-quality"] = WaterQuality,
            ["water-storage"] = WaterStorage,
            ["weather-temperature"] = WeatherTemperature,
            ["weather-rainfall"] = WeatherRainfall,
            ["weather-sunshine"] = WeatherSunshine,
            ["weather-frost-days"] = WeatherFrostDays
        };

    /// <summary>Whether there is a chart with this name.</summary>
    public static bool Has(string name) =>
        !string.IsNullOrEmpty(name) && (Builders.ContainsKey(name) || MoreBuilders.ContainsKey(name));

    public static ChartSpec Build(string name, DataCache data)
    {
        if (!Builders.TryGetValue(name, out var builder) && !MoreBuilders.TryGetValue(name, out builder))
        {
            throw new ArgumentException($"There is no chart called '{name}'.", nameof(name));
        }

        var spec = builder(data);
        spec.Id = "chart-" + name.ToLowerInvariant();
        return spec;
    }

    // ---- buses ----

    private static ChartSpec BusUsageSeasonal(DataCache data)
    {
        var spec = new ChartSpec
        {
            Title = "Bus passengers by month, year on year",
            XType = "category",
            Categories = MonthNames,
            YTitle = "Passengers",
            Note = "Covid-19 restrictions reduced passenger numbers in 2020 and 2021.",
            DataFiles = ["buses/bus_usage.json"]
        };

        foreach (var year in data.BusUsage.OrderBy(y => y.Year))
        {
            spec.Series.Add(new ChartSeries
            {
                Name = year.Year.ToString(CultureInfo.InvariantCulture),
                Data = Months(year).Select(v => (object)v).ToList()
            });
        }

        spec.HighlightLast = Math.Min(2, spec.Series.Count);
        return spec;
    }

    private static ChartSpec BusUsage(DataCache data)
    {
        var series = new ChartSeries { Name = "Passengers" };

        foreach (var year in data.BusUsage.OrderBy(y => y.Year))
        {
            AddMonths(series, year.Year, Months(year));
        }

        return new ChartSpec
        {
            Title = "Bus passengers per month",
            Kind = "area",
            XFormat = "month",
            YTitle = "Passengers",
            Series = [series],
            Note = "Covid-19 restrictions reduced passenger numbers in 2020 and 2021.",
            DataFiles = ["buses/bus_usage.json"]
        };
    }

    // ---- crime ----

    private static ChartSpec PrisonPopulation(DataCache data) => new()
    {
        Title = "Prison population by year",
        Kind = "area",
        YTitle = "Prisoners",
        Series = Yearly(data.CrimePrisonPopulation, r => r.Year, ("Prisoners", r => r.NumberOfPrisoners)),
        DataFiles = ["crime/prison_population.json"]
    };

    // ---- earnings ----

    private static ChartSpec EarningsSex(DataCache data)
    {
        var rows = data.EarningsSex.OrderBy(r => DateTime.Parse(r.Date, Gb)).ToList();

        return new ChartSpec
        {
            Title = "Earnings by sex",
            XFormat = "month",
            YTitle = "Earnings",
            Prefix = "£",
            Series =
            [
                Dated(rows, r => DateTime.Parse(r.Date, Gb), "Male", r => r.Male),
                Dated(rows, r => DateTime.Parse(r.Date, Gb), "Female", r => r.Female)
            ],
            DataFiles = ["earnings/earnings_sex.json"]
        };
    }

    // ---- emissions ----

    private static ChartSpec EmissionSources(DataCache data) => new()
    {
        Title = "Greenhouse gas emissions by source",
        YTitle = "kt CO₂ equivalent",
        Decimals = 1,
        Series = Yearly(data.EmissionSource, r => r.Year,
            ("Power generation", r => r.EnergyPowerGeneration),
            ("Industrial combustion", r => r.EnergyIndustrialCombustion),
            ("Transport", r => r.EnergyTransport),
            ("Commercial and domestic combustion", r => r.EnergyCommercialAndDomesticCombusiton),
            ("Agriculture, land use and forestry", r => r.AgriculturalLandUseLandUseChangeAndForestry),
            ("Waste", r => r.Waste),
            ("Fluorinated gases", r => r.FluorinatedGases),
            ("Other", r => r.Other)),
        DataFiles = ["emissions/source.json"]
    };

    private static ChartSpec EmissionTypes(DataCache data) => new()
    {
        Title = "Greenhouse gas emissions by type",
        YTitle = "kt CO₂ equivalent",
        Decimals = 1,
        Series = Yearly(data.EmissionType, r => r.Year,
            ("Carbon dioxide (CO₂)", r => r.Co2CarbonDioxideTotal),
            ("Methane (CH₄)", r => r.Ch4TotalMethane),
            ("Nitrous oxide (N₂O)", r => r.N2OTotalNitrousOxide),
            ("Fluorinated gases", r => r.FluorinatedGasesTotal)),
        DataFiles = ["emissions/type.json"]
    };

    // ---- employment ----

    private static ChartSpec EmploymentTotals(DataCache data)
    {
        var rows = data.EmploymentTotals.OrderBy(r => DateTime.Parse(r.DateTaken, Gb)).ToList();
        DateTime Date(Core.Guernsey.Employment.Totals r) => DateTime.Parse(r.DateTaken, Gb);

        return new ChartSpec
        {
            Title = "Employment totals",
            XFormat = "month",
            YTitle = "People",
            Series =
            [
                Dated(rows, Date, "In employment", r => r.TotalInEmployment),
                Dated(rows, Date, "Self-employed", r => r.TotalSelfEmployees),
                Dated(rows, Date, "Registered unemployed", r => r.TotalRegisteredUnemployed)
            ],
            DataFiles = ["employment/totals.json"]
        };
    }

    // ---- energy ----

    private static ChartSpec EnergyConsumption(DataCache data) => new()
    {
        Title = "Electricity consumption",
        YTitle = "GWh",
        Suffix = " GWh",
        Decimals = 1,
        Series = Yearly(data.EnergyElectricityConsumption, r => r.Year,
            ("Domestic", r => r.Domestic),
            ("Commercial", r => r.Commercial)),
        DataFiles = ["energy/electricity_consumption.json"]
    };

    private static ChartSpec EnergyImportedVsGenerated(DataCache data) => new()
    {
        Title = "Electricity imported and generated",
        YTitle = "MWh",
        Suffix = " MWh",
        Series = Yearly(data.EnergyElectricityImportVsGenerated, r => r.Year,
            ("Imported", r => r.ElectricityImportedMWh),
            ("Generated on island", r => r.ElectricityGeneratedMWh)),
        DataFiles = ["energy/electricity_import_vs_generated.json"]
    };

    private static ChartSpec EnergyRenewable(DataCache data) => new()
    {
        Title = "Renewable energy as a share of the total",
        Kind = "area",
        YTitle = "Share of total",
        Suffix = "%",
        Decimals = 2,
        Series = Yearly(data.EnergyRenewable, r => r.Year, ("Renewable", r => r.PercentageOfTotal)),
        DataFiles = ["energy/renewable_energy.json"]
    };

    // ---- fire and rescue ----

    private static ChartSpec FireAttendances(DataCache data) => new()
    {
        Title = "Fire and Rescue attendances",
        Kind = "column",
        Stacked = true,
        YTitle = "Attendances",
        Series = Yearly(data.FireAndRescueAttendances, r => r.Year,
            ("Chimney fires", r => r.ChimneyFires),
            ("All other fires", r => r.AllOtherTypesOfFires),
            ("False alarms, general", r => r.FalseAlarmsGeneral),
            ("False alarms, malicious", r => r.FalseAlarmsMalicious),
            ("Special service, emergency", r => r.SpecialServiceEmergency),
            ("Special service, non-emergency", r => r.SpecialServiceNonEmergency),
            ("Special service, road traffic collisions", r => r.SpecialServiceRoadTrafficCollisions),
            ("Special service, general", r => r.SpecialServiceGeneral)),
        DataFiles = ["fire_and_rescue/attendances.json"]
    };

    // ---- housing ----

    private static ChartSpec HousingMeanPrice(DataCache data)
    {
        var rows = data.HouseLocalPrices.OrderBy(r => r.Year).ThenBy(r => r.Quarter, StringComparer.Ordinal).ToList();

        return new ChartSpec
        {
            Title = "Local market mean house price",
            Kind = "area",
            XFormat = "quarter",
            YTitle = "Mean price",
            Prefix = "£",
            Series = [Dated(rows, r => QuarterStart(r.Year, r.Quarter), "Mean price", r => r.Mean > 0 ? r.Mean : null)],
            DataFiles = ["houses/local_prices.json"]
        };
    }

    private static ChartSpec HousingTransactions(DataCache data)
    {
        var rows = data.HouseLocalPrices.OrderBy(r => r.Year).ThenBy(r => r.Quarter, StringComparer.Ordinal).ToList();

        return new ChartSpec
        {
            Title = "Local market house sales per quarter",
            Kind = "column",
            XFormat = "quarter",
            YTitle = "Transactions",
            Series = [Dated(rows, r => QuarterStart(r.Year, r.Quarter), "Transactions", r => r.Transactions)],
            DataFiles = ["houses/local_prices.json"]
        };
    }

    // ---- inflation ----

    private static ChartSpec InflationAnnual(DataCache data)
    {
        var rows = data.InflationChanges.OrderBy(r => r.Date).ToList();

        return new ChartSpec
        {
            Title = "Annual inflation rate",
            XFormat = "month",
            YTitle = "Annual change",
            Suffix = "%",
            Decimals = 1,
            Series =
            [
                Dated(rows, r => r.Date, "RPI", r => r.RpiAnnualChange),
                Dated(rows, r => r.Date, "RPIX", r => r.RpixAnnualChange)
            ],
            DataFiles = ["inflation/changes.json"]
        };
    }

    /// <summary>Compounds the quarterly RPI changes into an index that starts at 100.</summary>
    private static ChartSpec InflationIndex(DataCache data)
    {
        var series = new ChartSeries { Name = "RPI index" };
        var index = 100d;

        foreach (var row in data.InflationChanges.Where(r => r.RpiQuarterlyChange.HasValue).OrderBy(r => r.Date))
        {
            index *= 1 + row.RpiQuarterlyChange.Value / 100d;
            series.Data.Add(new object[] { Ms(row.Date), Math.Round(index, 1) });
        }

        return new ChartSpec
        {
            Title = "RPI index, 1949 = 100",
            Kind = "area",
            XFormat = "month",
            YTitle = "Index (1949 = 100)",
            Decimals = 1,
            Series = [series],
            Note = "Built by compounding each quarter's RPI change from a starting value of 100 in 1949.",
            DataFiles = ["inflation/changes.json"]
        };
    }

    private static ChartSpec InflationRpiGroups(DataCache data) =>
        GroupIndexes("RPI by group, start of series = 100", "inflation/rpi_group_changes.json",
            data.InflationRpiGroupChanges.Select(r => (r.Type, ParseQuarter(r.Quarter), r.QuarterlyChange)));

    // ---- overseas aid ----

    private static ChartSpec OverseasAid(DataCache data) => new()
    {
        Title = "Overseas aid and emergency relief by region",
        Kind = "column",
        Stacked = true,
        YTitle = "Aid and emergency relief",
        Prefix = "£",
        Series = Yearly(data.OverseasContributions, r => r.Year,
            ("Africa", r => Sum(r.AfricaAid, r.AfricaEmergencyRelief)),
            ("Indian sub-continent", r => Sum(r.IndianSubContinentAid, r.IndianSubContinentEmergencyRelief)),
            ("Other Asia and Pacific", r => Sum(r.OtherAsiaAndPacificAid, r.OtherAsiaAndPacificEmergencyRelief)),
            ("Latin America and Caribbean", r => Sum(r.LatinAmericaAndCaribbeanAid, r.LatinAmericaAndCaribbeanEmergencyRelief)),
            ("Middle East", r => Sum(r.MiddleEastAid, r.MiddleEastEmergencyRelief)),
            ("Europe", r => Sum(r.EuropeAid, r.EuropeEmergencyRelief))),
        Note = "Each region's total is its aid plus its emergency relief.",
        DataFiles = ["overseas_aid/contributions.json"]
    };

    // ---- tourism ----

    private static ChartSpec TourismDepartures(DataCache data)
    {
        var air = new ChartSeries { Name = "Air" };
        var sea = new ChartSeries { Name = "Sea" };

        foreach (var year in data.TourismAirDeparturesByMonth.OrderBy(y => y.Year))
        {
            AddMonths(air, year.Year, Months(year));
        }

        foreach (var year in data.TourismSeaDeparturesByMonth.OrderBy(y => y.Year))
        {
            AddMonths(sea, year.Year, Months(year));
        }

        return new ChartSpec
        {
            Title = "Departing passengers by air and sea",
            XFormat = "month",
            YTitle = "Passengers",
            Series = [air, sea],
            Note = "Covid-19 travel restrictions cut passenger numbers sharply in 2020 and 2021.",
            DataFiles = ["tourism/air_departures_by_month.json", "tourism/sea_departures_by_month.json"]
        };
    }

    private static ChartSpec TourismAirVsSea(DataCache data)
    {
        var air = new ChartSeries { Name = "Air" };
        var sea = new ChartSeries { Name = "Sea" };

        foreach (var year in data.TourismAirByMonth.OrderBy(y => y.Year))
        {
            AddMonths(air, year.Year, Months(year));
        }

        foreach (var year in data.TourismSeaByMonth.OrderBy(y => y.Year))
        {
            AddMonths(sea, year.Year, Months(year));
        }

        return new ChartSpec
        {
            Title = "Passenger movements by air and sea, 2002 to mid-2023",
            XFormat = "month",
            YTitle = "Passengers",
            Series = [air, sea],
            Note = "An earlier series that is no longer published. Its figures are about twice the departures above, so it appears to count arrivals and departures together.",
            DataFiles = ["tourism/air_by_month.json", "tourism/sea_by_month.json"]
        };
    }

    // ---- transport ----

    private static ChartSpec RegisteredVehicles(DataCache data) => new()
    {
        Title = "Registered vehicles",
        Kind = "column",
        Stacked = true,
        YTitle = "Vehicles",
        Series = Yearly(data.TransportRegisteredVehicles, r => r.Year,
            ("Private motor vehicles", r => r.MotorVehiclesPrivate),
            ("Commercial motor vehicles", r => r.MotorVehiclesCommercial),
            // From 2018 the source's motorcycle column repeats the private + commercial total,
            // so those years are shown as missing rather than doubling the bar.
            ("Motorcycles", r => r.MotorCycles == r.MotorVehiclesPrivate + r.MotorVehiclesCommercial
                ? null
                : r.MotorCycles)),
        Note = "Motorcycle figures are missing from 2018: the published data repeats the car and commercial total in that column.",
        DataFiles = ["transport/registered_vehicles.json"]
    };

    // ---- waste ----

    private static ChartSpec WasteHousehold(DataCache data) => new()
    {
        Title = "Household waste by destination",
        YTitle = "Thousand tonnes",
        Decimals = 1,
        Series = Yearly(data.WasteHousehold, r => r.Year,
            ("Landfill", r => r.Landfill),
            ("Recovery", r => r.Recovery),
            ("Recycled", r => r.Recycled),
            ("Composted", r => r.Composted)),
        DataFiles = ["waste/household_waste.json"]
    };

    // ---- helpers ----

    private static long Ms(DateTime date) =>
        new DateTimeOffset(DateTime.SpecifyKind(date, DateTimeKind.Utc)).ToUnixTimeMilliseconds();

    /// <summary>First day of a quarter given a year and a label such as "Q3".</summary>
    private static DateTime QuarterStart(long year, string quarter)
    {
        var digit = quarter?.FirstOrDefault(char.IsDigit) ?? '1';
        var q = Math.Clamp(digit - '0', 1, 4);
        return new DateTime((int)year, (q - 1) * 3 + 1, 1);
    }

    private static double? Sum(long? a, long? b) => a == null && b == null ? null : (a ?? 0) + (b ?? 0);

    private static List<ChartSeries> Yearly<T>(IEnumerable<T> rows, Func<T, long> year,
        params (string Name, Func<T, double?> Value)[] columns)
    {
        var ordered = rows.OrderBy(year).ToList();

        return columns
            .Select(c => Dated(ordered, r => new DateTime((int)year(r), 1, 1), c.Name, c.Value))
            .ToList();
    }

    private static ChartSeries Dated<T>(IEnumerable<T> rows, Func<T, DateTime> date, string name, Func<T, double?> value) => new()
    {
        Name = name,
        Data = rows.Select(r => (object)new object[] { Ms(date(r)), value(r) }).ToList()
    };

    private static void AddMonths(ChartSeries series, long year, double?[] months)
    {
        for (var m = 0; m < months.Length; m++)
        {
            series.Data.Add(new object[] { Ms(new DateTime((int)year, m + 1, 1)), months[m] });
        }
    }

    private static double?[] Months(BusUsage y) =>
        [y.January, y.February, y.March, y.April, y.May, y.June, y.July, y.August, y.September, y.October, y.November, y.December];

    private static double?[] Months(AirByMonth y) =>
        [y.January, y.February, y.March, y.April, y.May, y.June, y.July, y.August, y.September, y.October, y.November, y.December];

    private static double?[] Months(SeaByMonth y) =>
        [y.January, y.February, y.March, y.April, y.May, y.June, y.July, y.August, y.September, y.October, y.November, y.December];
}

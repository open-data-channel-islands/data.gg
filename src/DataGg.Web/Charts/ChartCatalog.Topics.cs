using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using DataGg.Core.Types;

namespace DataGg.Web.Charts;

// The charts added after the first set: snapshots, rankings and the topics that had no charts.
public static partial class ChartCatalog
{
    // ---- crime ----

    private static ChartSpec CrimeTotals(DataCache data)
    {
        var totals = data.Crime
            .GroupBy(r => r.Year)
            .Select(g => (Year: g.Key,
                Reported: (double?)g.Sum(r => r.Reported ?? 0),
                Detected: g.Any(r => r.Detected != null) ? (double?)g.Sum(r => r.Detected ?? 0) : null))
            .ToList();

        return new ChartSpec
        {
            Title = "Crimes reported and detected",
            Kind = "column",
            YTitle = "Offences",
            Series = Yearly(totals, r => r.Year, ("Reported", r => r.Reported), ("Detected", r => r.Detected)),
            Note = "Each year's total is the sum of every offence category published for that year. From 2018 crime is recorded under the UK recording standard, which counts some incidents that were not recorded before, and detections are no longer published, so 2018 onwards is not comparable with earlier years.",
            DataFiles = ["crime/crime.json"]
        };
    }

    private static ChartSpec CrimeOffences(DataCache data)
    {
        var latest = data.Crime.Max(r => r.Year);
        var rows = data.Crime.Where(r => r.Year == latest).OrderByDescending(r => r.Reported ?? 0).Take(12).ToList();
        var series = new List<ChartSeries> { new() { Name = "Reported", Data = rows.Select(r => (object)r.Reported).ToList() } };

        if (rows.Any(r => r.Detected != null))
        {
            series.Add(new ChartSeries { Name = "Detected", Data = rows.Select(r => (object)r.Detected).ToList() });
        }

        return new ChartSpec
        {
            Title = $"Most reported offences, {latest}",
            Kind = "bar",
            XType = "category",
            XTitle = "Offence",
            Categories = rows.Select(r => r.Offence).ToArray(),
            YTitle = "Offences",
            Series = series,
            Note = $"The twelve most reported offence categories in {latest}, the latest year published.",
            DataFiles = ["crime/crime.json"]
        };
    }

    private static ChartSpec CrimeWorried(DataCache data)
    {
        var row = data.CrimeWorried.OrderBy(r => r.Year).Last();

        return new ChartSpec
        {
            Title = $"How worried people are about crime, {row.Year}",
            Kind = "column",
            XType = "category",
            XTitle = "Answer",
            Categories = ["Very worried", "Fairly worried", "Not very worried", "Not at all worried"],
            YTitle = "Share of people asked",
            Suffix = "%",
            Decimals = 1,
            Series =
            [
                new ChartSeries
                {
                    Name = "Share of people asked",
                    Data = [row.VeryWorried, row.FairlyWorried, row.NotVeryWorried, row.NotAtAllWorried]
                }
            ],
            Note = $"Survey answers from {row.Year}, the only year published.",
            DataFiles = ["crime/worried.json"]
        };
    }

    // ---- earnings ----

    private static ChartSpec EarningsAgeGroup(DataCache data)
    {
        var latest = data.EarningsAgeGroup.Max(r => r.Year);
        var rows = data.EarningsAgeGroup.Where(r => r.Year == latest).ToList();

        return new ChartSpec
        {
            Title = $"Earnings by age group, {latest}",
            Kind = "column",
            XType = "category",
            XTitle = "Age group",
            Categories = rows.Select(r => r.AgeGroup).ToArray(),
            YTitle = "Earnings",
            Prefix = "£",
            Series =
            [
                new ChartSeries { Name = "Lower quartile", Data = rows.Select(r => (object)r.LowerQuartileEarnings).ToList() },
                new ChartSeries { Name = "Median", Data = rows.Select(r => (object)r.MedianEarnings).ToList() },
                new ChartSeries { Name = "Upper quartile", Data = rows.Select(r => (object)r.UpperQuartileEarnings).ToList() }
            ],
            Note = $"{latest} is the latest year published by age group.",
            DataFiles = ["earnings/earnings_age_group.json"]
        };
    }

    private static ChartSpec EarningsSector(DataCache data)
    {
        var row = data.EarningsSector.OrderBy(r => DateTime.Parse(r.Date, Gb)).Last();
        var spec = Ranked($"Earnings by sector, {DateTime.Parse(row.Date, Gb).ToString("MMMM yyyy", Gb)}", "Earnings", "Sector", Columns(row));
        spec.YTitle = "Earnings";
        spec.Prefix = "£";
        spec.DataFiles = ["earnings/earnings_sector.json"];
        return spec;
    }

    // ---- education ----

    private static ChartSpec EducationGcseOverall(DataCache data) => new()
    {
        Title = "GCSE results",
        YTitle = "Share of pupils",
        Suffix = "%",
        Decimals = 1,
        Series = PivotYearly(data.EducationGcseOverall, r => r.Year, r => r.Result, r => r.Percent),
        DataFiles = ["education/gcse_overall.json"]
    };

    private static ChartSpec EducationGcseSchool(DataCache data)
    {
        var latest = data.EducationGcseSchool.Max(r => r.Year);
        var rows = data.EducationGcseSchool.Where(r => r.Year == latest).ToList();
        var schools = rows.Select(r => r.School).Distinct().ToArray();

        return new ChartSpec
        {
            Title = $"GCSE results by school, {latest.Replace("-", "–")}",
            Kind = "column",
            XType = "category",
            XTitle = "School",
            Categories = schools,
            YTitle = "Share of pupils",
            Suffix = "%",
            Decimals = 1,
            Series = PivotCategories(rows, schools, r => r.School, r => r.Result.TrimStart('%', ' '), r => r.Percent),
            Note = $"{latest.Replace("-", "–")} is the latest school year published by school.",
            DataFiles = ["education/gcse_school.json"]
        };
    }

    private static ChartSpec EducationALevel(DataCache data) =>
        Post16(data, "A Level", "A level grades", ["A*", "A", "B", "C", "D", "E", "U"]);

    private static ChartSpec EducationBtec(DataCache data) =>
        Post16(data, "BTEC", "BTEC grades", ["Distinction", "Merit", "Pass", "Ungraded"]);

    private static ChartSpec Post16(DataCache data, string type, string title, string[] grades)
    {
        // Only the years marked on this grade scale: BTECs were published on a different one before 2012.
        var rows = data.EducationPost16Results.Where(r => r.Type == type && grades.Contains(r.Grade)).ToList();
        var years = rows.Select(r => r.Year).Distinct().OrderBy(y => y, StringComparer.Ordinal).ToArray();

        return new ChartSpec
        {
            Title = title,
            Kind = "column",
            Stacked = true,
            XType = "category",
            XTitle = "School year",
            Categories = years,
            YTitle = "Share of results",
            Suffix = "%",
            Decimals = 1,
            Series = PivotCategories(rows, years, r => r.Year, r => r.Grade, r => r.Percent, grades),
            DataFiles = ["education/post16results.json"]
        };
    }

    private static ChartSpec EducationStudentsInUk(DataCache data) => new()
    {
        Title = "Students studying in the UK",
        Kind = "column",
        Stacked = true,
        YTitle = "Students",
        // A year with no undergraduate figure yet is left out rather than drawn as a near-empty bar.
        Series = Yearly(data.EducationStudentsInUk.Where(r => r.Undergraduate != null), r => r.Year,
            ("Undergraduate", r => r.Undergraduate),
            ("Postgraduate", r => r.Postgraduate),
            ("Other higher education", r => r.OtherHigherEducation)),
        DataFiles = ["education/students_in_uk.json"]
    };

    // ---- employment ----

    private static ChartSpec EmploymentSector(DataCache data)
    {
        var row = data.EmploymentSector.OrderBy(r => DateTime.Parse(r.DateTaken, Gb)).Last();
        var spec = Ranked($"Employment by sector, {DateTime.Parse(row.DateTaken, Gb).ToString("MMMM yyyy", Gb)}", "People", "Sector",
            Columns(row, "Total").Where(c => c.Value > 0));
        spec.YTitle = "People";
        spec.DataFiles = ["employment/sectors.json"];
        return spec;
    }

    private static ChartSpec EmploymentSex(DataCache data)
    {
        var rows = data.EmploymentTotals.OrderBy(r => DateTime.Parse(r.DateTaken, Gb)).ToList();
        DateTime Date(Core.Guernsey.Employment.Totals r) => DateTime.Parse(r.DateTaken, Gb);

        return new ChartSpec
        {
            Title = "Employees by sex",
            XFormat = "month",
            YTitle = "Employees",
            Series =
            [
                Dated(rows, Date, "Female", r => r.FemaleEmployees),
                Dated(rows, Date, "Male", r => r.MaleEmployees)
            ],
            DataFiles = ["employment/totals.json"]
        };
    }

    // ---- energy ----

    private static ChartSpec EnergyGas(DataCache data) => new()
    {
        Title = "Gas usage",
        Kind = "column",
        Stacked = true,
        YTitle = "Gas usage",
        Series = Yearly(data.EnergyGas, r => r.Year,
            ("Mains gas", r => r.MainsGas),
            ("Bottled gas", r => r.BottledGas)),
        Note = "The published data does not state its unit.",
        DataFiles = ["energy/gas.json"]
    };

    private static ChartSpec EnergyOil(DataCache data) => new()
    {
        Title = "Oil imports by use",
        Kind = "column",
        Stacked = true,
        YTitle = "Oil imports",
        Decimals = 1,
        Series = Yearly(data.EnergyOilImports, r => r.Year,
            ("Petrol for transport", r => r.TransportPetrol),
            ("Diesel for transport", r => r.TransportDiesel),
            ("Other transport", r => r.TransportOther),
            ("Heating and electricity", r => r.HeatingElectricity)),
        Note = "The published data does not state its unit.",
        DataFiles = ["energy/oil_imports.json"]
    };

    // ---- finance ----

    private static ChartSpec FinanceDeposits(DataCache data) => new()
    {
        Title = "Bank deposits",
        Kind = "area",
        XFormat = "quarter",
        YTitle = "Total deposits",
        Prefix = "£",
        Suffix = "bn",
        Decimals = 1,
        Series = [Dated(data.FinanceBanking.OrderBy(r => ParseQuarter(r.Quarter)), r => ParseQuarter(r.Quarter),
            "Total deposits", r => Math.Round(r.TotalDeposits / 1000d, 1))],
        DataFiles = ["finance/banking.json"]
    };

    private static ChartSpec FinanceLicences(DataCache data) => new()
    {
        Title = "Licensed banks",
        XFormat = "quarter",
        YTitle = "Banks",
        Series = [Dated(data.FinanceBanking.Where(r => r.BankingLicences != null).OrderBy(r => ParseQuarter(r.Quarter)), r => ParseQuarter(r.Quarter),
            "Banking licences", r => r.BankingLicences)],
        DataFiles = ["finance/banking.json"]
    };

    private static ChartSpec FinanceFundsNav(DataCache data)
    {
        var rows = data.FinanceFundsUnderManagement.OrderBy(r => ParseQuarter(r.Quarter)).ToList();

        return new ChartSpec
        {
            Title = "Net asset value of funds under management",
            Kind = "area",
            Stacked = true,
            XFormat = "quarter",
            YTitle = "Net asset value",
            Prefix = "£",
            Suffix = "bn",
            Decimals = 1,
            Series =
            [
                Dated(rows, r => ParseQuarter(r.Quarter), "Closed-ended funds", r => Billions(r.ClosedEndedFundNav)),
                Dated(rows, r => ParseQuarter(r.Quarter), "Open-ended funds", r => Billions(r.OpenEndedFundNav)),
                Dated(rows, r => ParseQuarter(r.Quarter), "All funds", r => r.ClosedEndedFundNav == null && r.OpenEndedFundNav == null ? Billions(r.TotalNav) : null)
            ],
            Note = "The split between closed-ended and open-ended funds is not filled in between early 2017 and mid-2025, so those quarters show all funds together.",
            DataFiles = ["finance/fundsundermanagement.json"]
        };
    }

    private static double? Billions(long? pounds) => pounds == null ? null : Math.Round(pounds.Value / 1e9, 1);

    private static ChartSpec FinanceFundsCount(DataCache data)
    {
        // every quarter is kept, so the line breaks where the counts are missing instead of bridging the gap
        var rows = data.FinanceFundsUnderManagement.OrderBy(r => ParseQuarter(r.Quarter)).ToList();

        return new ChartSpec
        {
            Title = "Number of funds",
            XFormat = "quarter",
            YTitle = "Funds",
            Series =
            [
                Dated(rows, r => ParseQuarter(r.Quarter), "Closed-ended funds", r => r.ClosedEndedFunds),
                Dated(rows, r => ParseQuarter(r.Quarter), "Open-ended funds", r => r.OpenEndedFunds)
            ],
            Note = "The number of funds is not filled in between mid-2017 and early 2025.",
            DataFiles = ["finance/fundsundermanagement.json"]
        };
    }

    // ---- government spending ----

    private static ChartSpec GovSpending(DataCache data)
    {
        var year = data.GovSpendingBreakdown.Max(r => r.Year);
        var latest = data.GovSpendingBreakdown.Where(r => r.Year == year)
            .Select(r => (r.Expenditure, (double?)Math.Round(r.Amount / 1e6, 1)));

        var spec = Ranked($"Government spending by area, {year}", "Spending", "Area", latest);
        spec.YTitle = "Spending";
        spec.Prefix = "£";
        spec.Suffix = "m";
        spec.Decimals = 1;
        spec.DataFiles = ["government_spending/breakdown.json"];
        return spec;
    }

    // ---- health ----

    private static ChartSpec HealthScreenings(DataCache data) => new()
    {
        Title = "Chest and heart screenings by age",
        Kind = "column",
        Stacked = true,
        YTitle = "Screenings",
        Series = Yearly(data.HealthChestAndHeartTotals, r => r.Year,
            ("25–34", r => r.Age2534),
            ("35–44", r => r.Age3544),
            ("45–54", r => r.Age4554),
            ("55–64", r => r.Age5564),
            ("65–69", r => r.Age6569),
            ("70–75", r => r.Age7075)),
        DataFiles = ["health/chest_and_heart_totals.json"]
    };

    private static ChartSpec HealthConcerns(DataCache data) => new()
    {
        Title = "Concerns found at chest and heart screenings",
        YTitle = "People",
        Series = Yearly(data.HealthChestAndHeartConcerns, r => r.Year,
            ("Raised cholesterol", r => r.RaisedCholesterol),
            ("Raised blood pressure", r => r.RaisedBloodPressure),
            ("Body mass index of 30 or more", r => r.BodyMassIndexGreaterOrEqualTo30),
            ("Visceral fat above 13", r => r.VisceralFatGreaterThan13),
            ("Abnormal ECG", r => r.AbnormalEcg),
            ("Diabetes found", r => r.DiabetesFoundInScreening)),
        DataFiles = ["health/chest_and_heart_concerns.json"]
    };

    private static ChartSpec HealthBedDays(DataCache data)
    {
        var row = data.HealthMedicalUnitBedDays.OrderBy(r => r.Year).Last();
        var spec = Ranked($"Hospital bed days by specialty, {row.Year}", "Bed days", "Specialty", Columns(row, "Year", "Total"));
        spec.YTitle = "Bed days";
        spec.DataFiles = ["health/medical_unit_bed_days.json"];
        return spec;
    }

    private static ChartSpec HealthBedDaysByCause(DataCache data)
    {
        var period = data.HealthMedUnitBedDaysFiveYrAvg.Max(r => r.MeanPeriod);
        var rows = data.HealthMedUnitBedDaysFiveYrAvg.Where(r => r.MeanPeriod == period).ToList();
        var columns = rows.Select(r => Columns(r)).ToList();

        // Order the causes by their combined total, largest first.
        var order = Enumerable.Range(0, columns[0].Count)
            .OrderByDescending(i => columns.Sum(c => c[i].Value ?? 0))
            .ToList();

        return new ChartSpec
        {
            Title = $"Medical unit bed days by cause, {period.Replace("-", "–")} average",
            Kind = "bar",
            XType = "category",
            XTitle = "Cause",
            Categories = order.Select(i => columns[0][i].Name).ToArray(),
            YTitle = "Bed days a year",
            Decimals = 1,
            Series = rows.Select((r, n) => new ChartSeries
            {
                Name = r.Sex.Replace("(days)", "").Trim(),
                Data = order.Select(i => (object)columns[n][i].Value).ToList()
            }).ToList(),
            Note = $"Yearly averages over {period.Replace("-", "–")}. This series stopped being published after 2016.",
            DataFiles = ["health/med_unit_bed_days_five_yr_avg.json"]
        };
    }

    // ---- housing ----

    private static ChartSpec HousingMedianPrices(DataCache data)
    {
        var local = data.HouseLocalPrices.OrderBy(r => QuarterStart(r.Year, r.Quarter)).ToList();
        // Open market medians are only charted from when sales were recorded alongside them; the
        // earlier rows in the file repeat local market figures.
        var open = data.HouseOpenPrices.Where(r => r.Transactions != null).OrderBy(r => QuarterStart(r.Year, r.Quarter)).ToList();

        return new ChartSpec
        {
            Title = "Median house price, local and open market",
            XFormat = "quarter",
            YTitle = "Median price",
            Prefix = "£",
            Series =
            [
                Dated(local, r => QuarterStart(r.Year, r.Quarter), "Local market", r => r.Median > 0 ? r.Median : null),
                Dated(open, r => QuarterStart(r.Year, r.Quarter), "Open market", r => r.Median > 0 ? r.Median : null)
            ],
            DataFiles = ["houses/local_prices.json", "houses/open_prices.json"]
        };
    }

    private static ChartSpec HousingUnits(DataCache data) => new()
    {
        Title = "Housing units by market",
        Kind = "column",
        Stacked = true,
        YTitle = "Units",
        Series = Yearly(data.HouseUnits, r => r.Year,
            ("Local market", r => r.LocalMarket),
            ("Open market", r => r.OpenMarket)),
        DataFiles = ["houses/units.json"]
    };

    private static ChartSpec HousingTypes(DataCache data) => new()
    {
        Title = "Local market housing units by type",
        Kind = "column",
        Stacked = true,
        YTitle = "Units",
        Series = PivotYearly(data.HouseTypes, r => r.Year, r => r.Type, r => r.LocalMarket),
        DataFiles = ["houses/types.json"]
    };

    private static ChartSpec HousingBedrooms(DataCache data) => new()
    {
        Title = "Local market housing units by number of bedrooms",
        Kind = "column",
        Stacked = true,
        YTitle = "Units",
        Series = Yearly(data.HouseBedrooms.Where(r => r.Market == "Local"), r => r.Year,
            ("1 bedroom", r => r.The1),
            ("2 bedrooms", r => r.The2),
            ("3 bedrooms", r => r.The3),
            ("4 bedrooms", r => r.The4),
            ("More than 4", r => r.Over4),
            ("Unknown", r => r.Unknown)),
        DataFiles = ["houses/bedrooms.json"]
    };

    // ---- inflation ----

    private static ChartSpec InflationRpixGroups(DataCache data) =>
        GroupIndexes("RPIX by group, start of series = 100", "inflation/rpix_group_changes.json",
            data.InflationRpixGroupChanges.Select(r => (r.Type, ParseQuarter(r.Quarter), r.QuarterlyChange)));

    // ---- population ----

    private static ChartSpec PopulationAgeBands(DataCache data)
    {
        var years = data.Population
            .GroupBy(r => r.Year)
            .Select(g => (Year: g.Key,
                Children: (double?)g.Sum(r => r.The04 + r.The59 + r.The1014),
                Working: (double?)g.Sum(r => r.The1519 + r.The2024 + r.The2529 + r.The3034 + r.The3539 + r.The4044
                                             + r.The4549 + r.The5054 + r.The5559 + r.The6064),
                Older: (double?)g.Sum(r => r.The6569 + r.The7074 + r.The7579 + r.The8084 + r.The8589 + r.The9094 + r.The95)))
            .ToList();

        return new ChartSpec
        {
            Title = "Population by age band",
            Kind = "column",
            Stacked = true,
            YTitle = "People",
            Series = Yearly(years, r => r.Year,
                ("Under 15", r => r.Children),
                ("15 to 64", r => r.Working),
                ("65 and over", r => r.Older)),
            DataFiles = ["population/population.json"]
        };
    }

    private static ChartSpec PopulationAgeSex(DataCache data)
    {
        var latest = data.Population.Max(r => r.Year);
        var rows = data.Population.Where(r => r.Year == latest).OrderBy(r => r.Sex).ToList();
        var columns = rows.Select(r => Columns(r, "Year")).ToList();

        return new ChartSpec
        {
            Title = $"Population by age and sex, {latest}",
            Kind = "column",
            XType = "category",
            XTitle = "Age",
            Categories = columns[0].Select(c => c.Name.Replace("-", "–")).ToArray(),
            YTitle = "People",
            Series = rows.Select((r, n) => new ChartSeries
            {
                Name = r.Sex,
                Data = columns[n].Select(c => (object)c.Value).ToList()
            }).ToList(),
            Note = $"{latest} is the latest year published in five-year age bands.",
            DataFiles = ["population/population.json"]
        };
    }

    private static ChartSpec PopulationNaturalChange(DataCache data)
    {
        var rows = data.PopulationChanges.OrderBy(r => ParseQuarter(r.Date)).ToList();

        return new ChartSpec
        {
            Title = "Births and deaths per quarter",
            XFormat = "quarter",
            YTitle = "People",
            Series =
            [
                Dated(rows, r => ParseQuarter(r.Date), "Births", r => r.Births),
                Dated(rows, r => ParseQuarter(r.Date), "Deaths", r => r.Deaths)
            ],
            DataFiles = ["population/changes.json"]
        };
    }

    private static ChartSpec PopulationMigration(DataCache data)
    {
        var rows = data.PopulationChanges.OrderBy(r => ParseQuarter(r.Date)).ToList();

        return new ChartSpec
        {
            Title = "Migration per quarter",
            XFormat = "quarter",
            YTitle = "People",
            Series =
            [
                Dated(rows, r => ParseQuarter(r.Date), "Immigration", r => r.Immigration),
                Dated(rows, r => ParseQuarter(r.Date), "Emigration", r => r.Emigration),
                Dated(rows, r => ParseQuarter(r.Date), "Net migration", r => r.NetMigration)
            ],
            DataFiles = ["population/changes.json"]
        };
    }

    private static ChartSpec PopulationParish(DataCache data)
    {
        var row = data.PopulationParish.OrderBy(r => r.Year).Last();
        var spec = Ranked($"Population by parish, {row.Year}", "People", "Parish", Columns(row, "Year"));
        spec.YTitle = "People";
        spec.DataFiles = ["population/parish.json"];
        return spec;
    }

    private static ChartSpec PopulationBirthplace(DataCache data)
    {
        var row = data.PopulationBirthplace.OrderBy(r => r.Year).Last();
        var places = Columns(row, "Year", "Guernsey", "CountryOfBirthUnknown");
        var spec = Ranked($"Where residents born outside Guernsey were born, {row.Year}", "People", "Place of birth", places, 15);
        spec.YTitle = "People";
        spec.Note = "The fifteen most common places of birth, leaving out Guernsey itself and people whose place of birth is unknown.";
        spec.DataFiles = ["population/birthplace.json"];
        return spec;
    }

    // ---- sailings ----

    private static ChartSpec SailingsPunctuality(DataCache data)
    {
        var rows = data.SailingsCondorPunctuality.OrderBy(r => r.Year).ThenBy(r => r.Quarter).ToList();

        return new ChartSpec
        {
            Title = "Condor sailings on time",
            XFormat = "quarter",
            YTitle = "Sailings on time",
            Suffix = "%",
            Series = rows.GroupBy(r => r.Route)
                .Select(g => Dated(g, r => new DateTime((int)r.Year, ((int)r.Quarter - 1) * 3 + 1, 1), g.Key, r => r.Ontimepc))
                .ToList(),
            DataFiles = ["sailings/condor_punctuality.json"]
        };
    }

    private static ChartSpec SailingsCruisePassengers(DataCache data)
    {
        var years = data.SailingsCruises
            .Where(r => r.ArrivalFrom == null || !r.ArrivalFrom.Contains("Cancel", StringComparison.OrdinalIgnoreCase))
            .Select(r => (Parsed: DateTime.TryParse(r.ArrivalDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d), Date: d, r.Pax))
            .Where(r => r.Parsed)
            .GroupBy(r => (long)r.Date.Year)
            .Select(g => (Year: g.Key, Pax: (double?)g.Sum(r => r.Pax ?? 0)))
            .ToList();

        return new ChartSpec
        {
            Title = "Cruise ship passengers by year",
            Kind = "column",
            YTitle = "Passengers",
            Series = Yearly(years, r => r.Year, ("Passengers", r => r.Pax)),
            Note = "Passengers on the cruise ships listed to visit, leaving out visits cancelled because of weather. The published list has no visits for 2018.",
            DataFiles = ["sailings/cruises.json"]
        };
    }

    // ---- tourism ----

    private static ChartSpec TourismCruises(DataCache data) => new()
    {
        Title = "Cruise passengers per quarter",
        Kind = "column",
        XFormat = "quarter",
        YTitle = "Passengers",
        Series = [Dated(data.TourismCruises.OrderBy(r => ParseQuarter(r.Date)), r => ParseQuarter(r.Date),
            "Cruise passengers", r => r.NoOfCruisePassengers)],
        DataFiles = ["tourism/cruises.json"]
    };

    // ---- traffic ----

    private static ChartSpec TrafficCollisions(DataCache data) => new()
    {
        Title = "Road traffic collisions",
        Kind = "column",
        YTitle = "Collisions",
        Series = Yearly(data.TrafficCollisions, r => r.Year, ("Collisions", r => r.Collisions)),
        DataFiles = ["traffic/traffic_collisions.json"]
    };

    private static ChartSpec TrafficClassifications(DataCache data) => new()
    {
        Title = "Injury collisions by severity",
        Kind = "column",
        Stacked = true,
        YTitle = "Collisions",
        Series = Yearly(data.TrafficClassifications, r => r.Year,
            ("Slight", r => r.Slight),
            ("Serious", r => r.Serious),
            ("Fatal", r => r.Fatal)),
        DataFiles = ["traffic/traffic_classifications.json"]
    };

    private static ChartSpec TrafficInjuries(DataCache data) => new()
    {
        Title = "People killed or seriously injured, by road user",
        Kind = "column",
        Stacked = true,
        YTitle = "People",
        Series = PivotYearly(data.TrafficInjuries, r => r.Year, r => r.Type, r => r.Fatal + r.Serious),
        Note = "Fatal and serious injuries added together.",
        DataFiles = ["traffic/traffic_injuries.json"]
    };

    private static ChartSpec TrafficOffences(DataCache data)
    {
        var latest = data.Traffic.Max(r => r.Year);
        var spec = Ranked($"Most common traffic offences, {latest}", "Offences", "Offence",
            data.Traffic.Where(r => r.Year == latest).Select(r => (r.Offence, (double?)r.Count)), 12);
        spec.YTitle = "Offences";
        spec.Note = $"The twelve most common offence categories in {latest}, the latest year published.";
        spec.DataFiles = ["traffic/traffic.json"];
        return spec;
    }

    // ---- waste ----

    private static ChartSpec WasteCommercial(DataCache data) => new()
    {
        Title = "Commercial and industrial waste by destination",
        Kind = "column",
        Stacked = true,
        YTitle = "Thousand tonnes",
        Decimals = 1,
        Series = Yearly(data.WasteCommercialAndIndustrial, r => r.Year,
            ("Landfill", r => r.Landfill),
            ("Recycled", r => r.Recycled),
            ("Composted", r => r.Composted),
            ("Other disposal", r => r.MiscDisposal)),
        DataFiles = ["waste/commercial_and_industrial_waste.json"]
    };

    private static ChartSpec WasteConstruction(DataCache data) => new()
    {
        Title = "Construction and demolition waste",
        YTitle = "Thousand tonnes",
        Decimals = 1,
        Series = Yearly(data.WasteConstructionAndDemolition, r => r.Year,
            ("Total", r => r.Total),
            ("Reused", r => r.Reused),
            ("Land reclamation", r => r.LandReclamation),
            ("Landfill", r => r.Landfill)),
        DataFiles = ["waste/construction_and_demolition_waste.json"]
    };

    // ---- water ----

    private static ChartSpec WaterConsumption(DataCache data) => new()
    {
        Title = "Water consumption by type of customer",
        Kind = "column",
        Stacked = true,
        YTitle = "Water consumption",
        Series = Yearly(data.WaterConsumption, r => r.Year,
            ("Metered", r => r.Metered),
            ("Unmetered", r => r.Unmetered),
            ("Commercial", r => r.Commercial),
            ("Other", r => r.Other)),
        Note = "The published data does not state its unit.",
        DataFiles = ["water/water_consumption.json"]
    };

    private static ChartSpec WaterDomestic(DataCache data) => new()
    {
        Title = "Domestic water consumption",
        YTitle = "Consumption",
        Decimals = 1,
        Series = Yearly(data.WaterDomesticConsumption, r => r.Year, ("Domestic consumption", r => r.Consumption)),
        DataFiles = ["water/domestic_consumption.json"]
    };

    private static ChartSpec WaterNitrate(DataCache data) => new()
    {
        Title = "Nitrate concentration in water",
        YTitle = "Nitrate concentration",
        Decimals = 1,
        Series = Yearly(data.WaterNitrateConcentration, r => r.Year,
            ("Highest", r => r.NitrateMax),
            ("Average", r => r.NitrateMean)),
        Note = "The published data does not state its unit.",
        DataFiles = ["water/nitrate_concentration.json"]
    };

    private static ChartSpec WaterPollution(DataCache data) => new()
    {
        Title = "Water pollution incidents",
        Kind = "column",
        YTitle = "Incidents",
        Series = Yearly(data.WaterPollutionIncidents, r => r.Year, ("Incidents", r => r.Incidents)),
        DataFiles = ["water/pollution_incidents.json"]
    };

    private static ChartSpec WaterUnaccounted(DataCache data) => new()
    {
        Title = "Water unaccounted for",
        Kind = "column",
        YTitle = "Estimated losses",
        Series = Yearly(data.WaterUnaccounted, r => r.Year, ("Estimated losses", r => r.EstimatedLosses)),
        Note = "The published data does not state its unit.",
        DataFiles = ["water/unaccounted_water.json"]
    };

    private static ChartSpec WaterQuality(DataCache data) => new()
    {
        Title = "Water quality compliance",
        YTitle = "Compliance",
        Suffix = "%",
        Decimals = 1,
        Series = Yearly(data.WaterQualityCompliance, r => r.Year, ("Compliance", r => r.PercentageCompliance)),
        DataFiles = ["water/water_quality_compliance.json"]
    };

    private static ChartSpec WaterStorage(DataCache data) => new()
    {
        Title = "Water storage in use",
        YTitle = "Storage in use",
        Suffix = "%",
        Decimals = 1,
        Series = Yearly(data.WaterStorage, r => r.Year, ("Storage in use", r => r.PercentageStorageInUse)),
        DataFiles = ["water/water_storage.json"]
    };

    // ---- weather ----

    private static ChartSpec WeatherMonthly(DataCache data, string title, string kind, string yTitle, string suffix,
        Func<Core.Guernsey.Weather.MetOfficeMonthly, double?> value)
    {
        DateTime Date(Core.Guernsey.Weather.MetOfficeMonthly r) =>
            new((int)r.Year, Math.Max(1, Array.FindIndex(MonthNames, m => m.Equals(r.Month, StringComparison.OrdinalIgnoreCase)) + 1), 1);

        return new ChartSpec
        {
            Title = title,
            Kind = kind,
            XFormat = "month",
            YTitle = yTitle,
            Suffix = suffix,
            Decimals = 1,
            Series = [Dated(data.WeatherMetOfficeMonthly.OrderBy(Date), Date, yTitle, value)],
            DataFiles = ["weather/metoffice_monthly_report.json"]
        };
    }

    private static ChartSpec WeatherTemperature(DataCache data) =>
        WeatherMonthly(data, "Average temperature by month", "line", "Average temperature", "°C", r => r.Temperature);

    private static ChartSpec WeatherRainfall(DataCache data) =>
        WeatherMonthly(data, "Rainfall by month", "column", "Rainfall", " mm", r => r.Rainfall);

    private static ChartSpec WeatherSunshine(DataCache data) =>
        WeatherMonthly(data, "Sunshine by month", "column", "Sunshine", " hours", r => r.Sunshine);

    private static ChartSpec WeatherFrostDays(DataCache data)
    {
        var rows = data.WeatherFrostDays.ToList();

        return new ChartSpec
        {
            Title = "Frost days",
            Kind = "column",
            XType = "category",
            XTitle = "Period",
            Categories = rows.Select(r => r.Period.Replace("-", "–")).ToArray(),
            YTitle = "Frost days",
            Series = [new ChartSeries { Name = "Frost days", Data = rows.Select(r => (object)r.TotalNoOfFrostDays).ToList() }],
            Note = "Days below 0°C. Most bars are ten-year totals; the most recent bars are single years, so they can't be compared with the decades.",
            DataFiles = ["weather/frost_days.json"]
        };
    }

    // ---- shared by the builders above ----

    /// <summary>First day of the quarter named in text such as "Q2 2007" or "1996 Q1".</summary>
    private static DateTime ParseQuarter(string text)
    {
        var year = Regex.Match(text ?? "", @"\d{4}");
        var quarter = Regex.Match(text ?? "", @"Q\s*([1-4])", RegexOptions.IgnoreCase);
        return new DateTime(year.Success ? int.Parse(year.Value) : 1900,
            quarter.Success ? (int.Parse(quarter.Groups[1].Value) - 1) * 3 + 1 : 1, 1);
    }

    /// <summary>Every numeric column of a row, named as it is in the published data.</summary>
    private static List<(string Name, double? Value)> Columns<T>(T row, params string[] exclude)
    {
        var columns = new List<(string, double?)>();

        foreach (var property in typeof(T).GetProperties())
        {
            var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            if (type != typeof(long) && type != typeof(int) && type != typeof(double)) continue;

            var name = property.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? property.Name;
            if (exclude.Contains(name, StringComparer.OrdinalIgnoreCase) || exclude.Contains(property.Name)) continue;

            // "UnitedKingdom" -> "United Kingdom"; drop anything after a semicolon in very long names.
            var label = Regex.Replace(name, "(?<=[a-z])(?=[A-Z])", " ").Split(';')[0].TrimEnd('*').Trim();
            var raw = property.GetValue(row);
            columns.Add((label, raw == null ? null : Convert.ToDouble(raw, CultureInfo.InvariantCulture)));
        }

        return columns;
    }

    /// <summary>A horizontal bar chart of named values, largest first.</summary>
    private static ChartSpec Ranked(string title, string seriesName, string xTitle,
        IEnumerable<(string Name, double? Value)> items, int? top = null)
    {
        var ordered = items.Where(i => i.Value != null).OrderByDescending(i => i.Value).ToList();
        if (top != null) ordered = ordered.Take(top.Value).ToList();

        return new ChartSpec
        {
            Title = title,
            Kind = "bar",
            XType = "category",
            XTitle = xTitle,
            Categories = ordered.Select(i => i.Name).ToArray(),
            Series = [new ChartSeries { Name = seriesName, Data = ordered.Select(i => (object)i.Value).ToList() }]
        };
    }

    /// <summary>One yearly series per distinct key, for data published as one row per year and key.</summary>
    private static List<ChartSeries> PivotYearly<T>(IEnumerable<T> rows, Func<T, long> year, Func<T, string> key,
        Func<T, double?> value)
    {
        var list = rows.ToList();
        var years = list.Select(year).Distinct().OrderBy(y => y).ToList();

        return list.Select(key).Distinct().Select(k => new ChartSeries
        {
            Name = k,
            Data = years.Select(y =>
            {
                var hits = list.Where(r => year(r) == y && key(r) == k).ToList();
                var total = hits.Count == 0 ? (object)null : hits.Sum(r => value(r) ?? 0);
                return (object)new object[] { Ms(new DateTime((int)y, 1, 1)), total };
            }).ToList()
        }).ToList();
    }

    /// <summary>One series per distinct key, with a value for each category.</summary>
    private static List<ChartSeries> PivotCategories<T>(IEnumerable<T> rows, string[] categories, Func<T, string> category,
        Func<T, string> key, Func<T, double?> value, string[] order = null)
    {
        var list = rows.ToList();

        return (order ?? list.Select(key).Distinct().ToArray()).Select(k => new ChartSeries
        {
            Name = k,
            Data = categories.Select(c =>
            {
                var hits = list.Where(r => category(r) == c && key(r) == k).ToList();
                return hits.Count == 0 ? (object)null : hits.Sum(r => value(r) ?? 0);
            }).ToList()
        }).ToList();
    }

    /// <summary>One small chart per group, each an index starting at 100 built from its quarterly changes.</summary>
    private static ChartSpec GroupIndexes(string title, string dataFile,
        IEnumerable<(string Group, DateTime Quarter, double? Change)> rows)
    {
        var spec = new ChartSpec
        {
            Title = title,
            XFormat = "quarter",
            Decimals = 1,
            Multiples = true,
            Note = "Each group's quarterly changes compounded from a starting value of 100. All charts share the same scale.",
            DataFiles = [dataFile]
        };

        foreach (var group in rows.GroupBy(r => r.Group))
        {
            var series = new ChartSeries { Name = group.Key };
            var index = 100d;

            foreach (var row in group.OrderBy(r => r.Quarter))
            {
                index *= 1 + (row.Change ?? 0) / 100d;
                series.Data.Add(new object[] { Ms(row.Quarter), Math.Round(index, 1) });
            }

            spec.Series.Add(series);
        }

        // Biggest riser first, so the grid reads in order of change.
        spec.Series = spec.Series
            .OrderByDescending(s => s.Data.Count == 0 ? 0 : (double)((object[])s.Data[^1])[1])
            .ToList();

        return spec;
    }
}

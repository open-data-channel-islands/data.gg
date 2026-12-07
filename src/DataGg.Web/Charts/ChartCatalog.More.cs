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
        ["tourism-visitors"] = TourismVisitors,
        ["tourism-visitors-yearly"] = TourismVisitorsYearly,
        ["tourism-visitor-origin"] = TourismVisitorOrigin,
        ["tourism-bed-nights"] = TourismBedNights,
        ["tourism-occupancy"] = TourismOccupancy,
        ["tourism-accommodation-capacity"] = TourismAccommodationCapacity,
        ["economy-tax-income"] = EconomyTaxIncome,
        ["elections-results-2025"] = d => ElectionsResults(d, 2025),
        ["elections-results-2020"] = d => ElectionsResults(d, 2020),
        ["elections-turnout"] = ElectionsTurnout,
        ["elections-roll"] = ElectionsRoll,
        ["elections-referendum"] = ElectionsReferendum,
        ["deputies-present"] = DeputiesPresent,
        ["deputies-votes"] = DeputiesVotes,
        ["deputies-meeting-absence"] = DeputiesMeetingAbsence,
        ["deputies-meeting-votes"] = DeputiesMeetingVotes,
        ["benefits-pension"] = BenefitsPension,
        ["benefits-claimants"] = BenefitsClaimants,
        ["benefits-expenditure"] = BenefitsExpenditure,
        ["benefits-insurance-fund"] = BenefitsInsuranceFund,
        ["health-causes-of-death"] = HealthCausesOfDeath,
        ["health-waiting-times"] = HealthWaitingTimes,
        ["health-emergency-attendances"] = HealthEmergencyAttendances,
        ["health-inpatient-waiting-list"] = HealthInpatientWaitingList,
        ["housing-supply"] = HousingSupply,
        ["housing-supply-tenure"] = HousingSupplyTenure,
        ["housing-pipeline"] = HousingPipeline,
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
    // ---- elections ----

    private static ChartSpec ElectionsResults(DataCache data, long year)
    {
        var rows = data.ElectionsResults.Where(r => r.Year == year && r.Elected).OrderByDescending(r => r.Votes).ToList();

        return new ChartSpec
        {
            Title = $"Votes for the deputies elected in {year}",
            Kind = "bar",
            XType = "category",
            XTitle = "Deputy",
            Categories = rows.Select(r => r.Candidate).ToArray(),
            YTitle = "Votes",
            Series = [new ChartSeries { Name = "Votes", Data = rows.Select(r => (object)r.Votes).ToList() }],
            Note = year == 2020
                ? "The 38 candidates elected, from the recount declared on 11 October 2020. Every voter had up to 38 votes. The data file lists all 119 candidates."
                : "The 38 candidates elected on 18 June 2025. Every voter had up to 38 votes. The data file lists all 82 candidates.",
            DataFiles = ["elections/results.json"]
        };
    }

    private static ChartSpec ElectionsTurnout(DataCache data)
    {
        var rows = data.ElectionsTurnout.OrderBy(r => r.Year).ToList();

        return new ChartSpec
        {
            Title = "General election turnout",
            Kind = "column",
            XType = "category",
            XTitle = "Election",
            Categories = rows.Select(r => r.Year.ToString()).ToArray(),
            YTitle = "Share of the electoral roll who voted",
            Suffix = "%",
            Decimals = 1,
            Series = [new ChartSeries { Name = "Turnout", Data = rows.Select(r => (object)r.TurnoutPercent).ToList() }],
            Note = "Turnout is measured against the electoral roll, which people have to sign up to, not against everyone old enough to vote. Elections before 2020 were held in seven districts.",
            DataFiles = ["elections/turnout.json"]
        };
    }

    private static ChartSpec ElectionsRoll(DataCache data)
    {
        var rows = data.ElectionsTurnout.OrderBy(r => r.Year).ToList();

        return new ChartSpec
        {
            Title = "Electoral roll and voters",
            Kind = "column",
            XType = "category",
            XTitle = "Election",
            Categories = rows.Select(r => r.Year.ToString()).ToArray(),
            YTitle = "People",
            Series =
            [
                new ChartSeries { Name = "On the electoral roll", Data = rows.Select(r => (object)r.ElectoralRoll).ToList() },
                new ChartSeries { Name = "Voted", Data = rows.Select(r => (object)r.Voters).ToList() }
            ],
            Note = "A new electoral roll is drawn up before each election. Reports differ slightly on the size of the roll in 2008 and 2012.",
            DataFiles = ["elections/turnout.json"]
        };
    }

    private static ChartSpec ElectionsReferendum(DataCache data)
    {
        var rows = data.ElectionsReferendum.OrderBy(r => r.Option).ToList();

        return new ChartSpec
        {
            Title = "2018 referendum on the voting system",
            Kind = "bar",
            XType = "category",
            XTitle = "Option",
            Categories = rows.Select(r => $"{r.Option}: {r.System}").ToArray(),
            YTitle = "Votes",
            Series =
            [
                new ChartSeries { Name = "First preferences", Data = rows.Select(r => (object)r.FirstPreferences).ToList() },
                new ChartSeries { Name = "Final round", Data = rows.Select(r => (object)r.FinalRound).ToList() }
            ],
            Note = "Voters ranked the options. The least popular was removed each round and its votes passed on, until option A beat option C by 6,017 votes to 5,448. Turnout was 45.1%.",
            DataFiles = ["elections/referendum.json"]
        };
    }

    // ---- deputies ----

    private static ChartSpec DeputiesPresent(DataCache data)
    {
        var rows = data.DeputiesVoting.Where(r => r.Current).OrderByDescending(r => r.PresentPercent).ThenBy(r => r.Name).ToList();

        return new ChartSpec
        {
            Title = "Votes each sitting member was present for",
            Kind = "bar",
            XType = "category",
            XTitle = "Member",
            Categories = rows.Select(r => r.Name).ToArray(),
            YTitle = "Share of their recorded votes",
            Suffix = "%",
            Decimals = 1,
            Series = [new ChartSeries { Name = "Present", Data = rows.Select(r => (object)r.PresentPercent).ToList() }],
            Note = "The share of each member's recorded votes where they were not marked absent, for members with a vote at the latest meeting. "
                + "Members are absent for many reasons, including illness and States business, and those elected in 2025 have far fewer votes behind their figure. "
                + "The data file lists former members too.",
            DataFiles = ["deputies/voting.json"]
        };
    }

    private static ChartSpec DeputiesVotes(DataCache data)
    {
        var rows = data.DeputiesVoting.Where(r => r.Current).OrderBy(r => r.Name.Split(' ')[^1]).ThenBy(r => r.Name).ToList();
        List<object> Share(Func<DataGg.Core.Guernsey.Deputies.Voting, long> count) =>
            rows.Select(r => (object)Math.Round(100.0 * count(r) / r.Votes, 1)).ToList();

        return new ChartSpec
        {
            Title = "How each sitting member voted",
            Kind = "bar",
            Stacked = true,
            XType = "category",
            XTitle = "Member",
            Categories = rows.Select(r => r.Name).ToArray(),
            YTitle = "Share of their recorded votes",
            Suffix = "%",
            Decimals = 1,
            Series =
            [
                new ChartSeries { Name = "Pour", Data = Share(r => r.Pour) },
                new ChartSeries { Name = "Contre", Data = Share(r => r.Contre) },
                new ChartSeries { Name = "Ne vote pas", Data = Share(r => r.NeVotePas) },
                new ChartSeries { Name = "Did not vote", Data = Share(r => r.DidNotVote) },
                new ChartSeries { Name = "Absent", Data = Share(r => r.Absent) }
            ],
            Note = "Pour is for and contre is against. Ne vote pas is a formal abstention. Did not vote and absent are repeated as the States records them. "
                + "The data file has the counts behind each share.",
            DataFiles = ["deputies/voting.json"]
        };
    }

    private static string MeetingLabel(DataGg.Core.Guernsey.Deputies.Meetings row) =>
        DateTime.ParseExact(row.Date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture).ToString("d MMM yyyy", Gb);

    private static ChartSpec DeputiesMeetingAbsence(DataCache data)
    {
        var rows = data.DeputiesMeetings.OrderBy(r => r.Date).ToList();

        return new ChartSpec
        {
            Title = "Absences at each States meeting",
            Kind = "column",
            XType = "category",
            XTitle = "Meeting",
            Categories = rows.Select(MeetingLabel).ToArray(),
            YTitle = "Share of individual votes marked absent",
            Suffix = "%",
            Decimals = 1,
            Series = [new ChartSeries { Name = "Absent", Data = rows.Select(r => (object)r.AbsentPercent).ToList() }],
            Note = "Every member's vote on every proposition at the meeting, and the share of those marked absent. Meetings can run over several days.",
            DataFiles = ["deputies/meetings.json"]
        };
    }

    private static ChartSpec DeputiesMeetingVotes(DataCache data)
    {
        var rows = data.DeputiesMeetings.OrderBy(r => r.Date).ToList();

        return new ChartSpec
        {
            Title = "Recorded votes held at each States meeting",
            Kind = "column",
            XType = "category",
            XTitle = "Meeting",
            Categories = rows.Select(MeetingLabel).ToArray(),
            YTitle = "Votes held",
            Series = [new ChartSeries { Name = "Votes held", Data = rows.Select(r => (object)r.VotesHeld).ToList() }],
            Note = "Propositions put to a recorded electronic vote. Electronic voting records begin on 7 September 2022.",
            DataFiles = ["deputies/meetings.json"]
        };
    }

    // ---- benefits ----

    private static ChartSpec BenefitsPension(DataCache data) => new()
    {
        Title = "People receiving a States pension",
        YTitle = "People",
        Series = Yearly(data.BenefitsClaimants, r => r.Year, ("Pension", r => r.Pension)),
        Note = "People receiving a Guernsey pension at the end of each year, wherever they live. No figures were found for 2013 and 2014.",
        DataFiles = ["benefits/claimants.json"]
    };

    private static ChartSpec BenefitsClaimants(DataCache data) => new()
    {
        Title = "People claiming other social insurance benefits",
        YTitle = "People",
        Series = Yearly(data.BenefitsClaimants, r => r.Year,
            ("Incapacity", r => r.Incapacity),
            ("Sickness", r => r.Sickness),
            ("Bereavement", r => r.Bereavement),
            ("Unemployment", r => r.Unemployment),
            ("Industrial disablement", r => r.IndustrialDisablement)),
        Note = "Claimants at the end of each year. Incapacity benefit was called invalidity benefit before 2013. No figures were found for 2013 and 2014.",
        DataFiles = ["benefits/claimants.json"]
    };

    private static ChartSpec BenefitsExpenditure(DataCache data) => new()
    {
        Title = "Social insurance benefits paid",
        Kind = "column",
        Stacked = true,
        YTitle = "Benefits paid",
        Prefix = "£",
        Suffix = "m",
        Decimals = 1,
        Series = Yearly(data.BenefitsExpenditure, r => r.Year,
            ("Pension", r => r.Pension),
            ("Incapacity", r => r.Incapacity),
            ("Sickness", r => r.Sickness),
            ("Parental", r => r.Parental),
            ("Bereavement", r => r.Bereavement),
            ("Unemployment", r => r.Unemployment)),
        Note = "Benefits paid from the Guernsey Insurance Fund, which is funded by social security contributions. Income support and family allowance are paid from general taxation and are not included.",
        DataFiles = ["benefits/expenditure.json"]
    };

    private static ChartSpec BenefitsInsuranceFund(DataCache data) => new()
    {
        Title = "Guernsey Insurance Fund",
        YTitle = "Net assets",
        Prefix = "£",
        Suffix = "m",
        Decimals = 1,
        Series = Yearly(data.BenefitsInsuranceFund, r => r.Year, ("Net assets", r => r.NetAssets)),
        Note = "The value of the fund that pays the States pension, at the end of each year. The accounting rules changed in 2020 and 2021, so the years are not exactly comparable. No figure was found for 2013.",
        DataFiles = ["benefits/insurance_fund.json"]
    };

    // ---- health ----

    private static ChartSpec HealthCausesOfDeath(DataCache data)
    {
        var rows = data.HealthCausesOfDeath.ToList();

        return new ChartSpec
        {
            Title = "Causes of death, 2022 to 2024",
            Kind = "bar",
            XType = "category",
            XTitle = "Cause",
            Categories = rows.Select(r => r.Cause).ToArray(),
            YTitle = "Share of deaths",
            Suffix = "%",
            Series =
            [
                new ChartSeries { Name = "Everyone", Data = rows.Select(r => (object)r.All).ToList() },
                new ChartSeries { Name = "Males", Data = rows.Select(r => (object)r.Males).ToList() },
                new ChartSeries { Name = "Females", Data = rows.Select(r => (object)r.Females).ToList() }
            ],
            Note = "The 1,957 deaths registered in Guernsey and Alderney over the three years 2022 to 2024.",
            DataFiles = ["health/causes_of_death.json"]
        };
    }

    private static ChartSpec HealthWaitingTimes(DataCache data) => new()
    {
        Title = "Hospital patients seen within the target time",
        YTitle = "Share of patients",
        Suffix = "%",
        Decimals = 1,
        Series = Yearly(data.HealthWaitingTimes, r => r.Year,
            ("Emergency department, within 4 hours", r => r.EmergencyWithinFourHours),
            ("Outpatients", r => r.OutpatientsSeenInTime),
            ("Inpatients", r => r.InpatientsSeenInTime)),
        Note = "The target for each is 95%. Outpatients and inpatients are measured against the standards in the hospital contract, which is eight weeks for a routine referral.",
        DataFiles = ["health/waiting_times.json"]
    };

    private static ChartSpec HealthEmergencyAttendances(DataCache data) => new()
    {
        Title = "Emergency department attendances",
        Kind = "column",
        YTitle = "Attendances",
        Series = Yearly(data.HealthWaitingTimes.Where(r => r.EmergencyAttendances != null), r => r.Year,
            ("Attendances", r => r.EmergencyAttendances)),
        Note = "Attendances at the Princess Elizabeth Hospital's emergency department in each calendar year. Earlier years were not published as exact figures.",
        DataFiles = ["health/waiting_times.json"]
    };

    private static ChartSpec HealthInpatientWaitingList(DataCache data) => new()
    {
        Title = "Inpatient waiting list",
        Kind = "column",
        YTitle = "People waiting",
        Series = Yearly(data.HealthWaitingTimes.Where(r => r.InpatientWaitingList != null), r => r.Year,
            ("People waiting", r => r.InpatientWaitingList)),
        Note = "Everyone waiting for an operation or procedure at the end of each year, including private patients. It was first published for the end of 2023.",
        DataFiles = ["health/waiting_times.json"]
    };

    // ---- housing supply ----

    private static ChartSpec HousingSupply(DataCache data) => new()
    {
        Title = "Homes created and removed",
        Kind = "column",
        YTitle = "Homes",
        Series = Yearly(data.HousesSupply, r => r.Year,
            ("Created", r => r.Created),
            ("Removed", r => r.Removed),
            ("Net change", r => r.NetChange)),
        Note = "Created covers new builds, conversions and subdivisions; removed covers demolitions and homes merged together. A home counts once it has been surveyed and given a postal address.",
        DataFiles = ["houses/supply.json"]
    };

    private static ChartSpec HousingSupplyTenure(DataCache data) => new()
    {
        Title = "Net new homes by tenure",
        Kind = "column",
        Stacked = true,
        YTitle = "Homes",
        Series = Yearly(data.HousesSupply, r => r.Year,
            ("Affordable", r => r.Affordable),
            ("Private", r => r.Private)),
        Note = "The net change in homes each year. Affordable housing is social rented and partial ownership homes.",
        DataFiles = ["houses/supply.json"]
    };

    private static ChartSpec HousingPipeline(DataCache data) => new()
    {
        Title = "Homes with planning permission",
        YTitle = "Homes",
        Series = Yearly(data.HousesPipeline, r => r.Year,
            ("With permission, not yet finished", r => r.Homes),
            ("Permitted in the year", r => r.Permitted)),
        Note = "With permission counts homes that had full or outline permission at the end of the year but were not finished. Permitted in the year counts full permissions only and is published from 2013.",
        DataFiles = ["houses/pipeline.json"]
    };
    // ---- visitors ----

    private const string VisitorSurveyNote = "Estimates from surveys of departing passengers. The surveys stopped between March 2020 and early 2023, so those years are missing.";

    private static ChartSpec TourismVisitors(DataCache data)
    {
        var rows = data.TourismVisitors.OrderBy(r => ParseQuarter(r.Quarter)).ToList();

        return new ChartSpec
        {
            Title = "Visitors each quarter",
            Kind = "column",
            Stacked = true,
            XFormat = "quarter",
            YTitle = "Visitors",
            Series =
            [
                Dated(rows, r => ParseQuarter(r.Quarter), "Staying visitors", r => r.StayingVisitors),
                Dated(rows, r => ParseQuarter(r.Quarter), "Day trippers", r => r.DayTrippers),
                Dated(rows, r => ParseQuarter(r.Quarter), "Cruise", r => r.Cruise),
                Dated(rows, r => ParseQuarter(r.Quarter), "Yacht", r => r.Yacht)
            ],
            Note = VisitorSurveyNote + " Staying visitors and day trippers came by air or ferry.",
            DataFiles = ["tourism/visitors.json"]
        };
    }

    private static ChartSpec TourismVisitorsYearly(DataCache data)
    {
        // only years with all four quarters, so a part year is not read as a fall
        var years = data.TourismVisitors
            .GroupBy(r => ParseQuarter(r.Quarter).Year)
            .Where(g => g.Count() == 4)
            .OrderBy(g => g.Key)
            .ToList();

        ChartSeries Total(string name, Func<Core.Guernsey.Tourism.Visitors, long?> value) => new()
        {
            Name = name,
            Data = years.Select(g => (object)g.Sum(r => value(r) ?? 0)).ToList()
        };

        return new ChartSpec
        {
            Title = "Visitors each year",
            Kind = "column",
            Stacked = true,
            XType = "category",
            XTitle = "Year",
            Categories = years.Select(g => g.Key.ToString()).ToArray(),
            YTitle = "Visitors",
            Series =
            [
                Total("Staying visitors", r => r.StayingVisitors),
                Total("Day trippers", r => r.DayTrippers),
                Total("Cruise", r => r.Cruise),
                Total("Yacht", r => r.Yacht)
            ],
            Note = "The four quarters of each year added together. " + VisitorSurveyNote,
            DataFiles = ["tourism/visitors.json"]
        };
    }

    private static ChartSpec TourismVisitorOrigin(DataCache data)
    {
        var rows = data.TourismVisitorOrigin.OrderBy(r => ParseQuarter(r.Quarter)).ToList();

        return new ChartSpec
        {
            Title = "Visitors by where they live",
            Kind = "column",
            Stacked = true,
            XFormat = "quarter",
            YTitle = "Visitors",
            Series =
            [
                Dated(rows, r => ParseQuarter(r.Quarter), "UK", r => r.Uk),
                Dated(rows, r => ParseQuarter(r.Quarter), "Jersey", r => r.Jersey),
                Dated(rows, r => ParseQuarter(r.Quarter), "France", r => r.France),
                Dated(rows, r => ParseQuarter(r.Quarter), "Rest of world", r => r.RestOfWorld)
            ],
            Note = "Visitors by air and ferry only: where cruise and yacht visitors live is not recorded. " + VisitorSurveyNote,
            DataFiles = ["tourism/visitor_origin.json"]
        };
    }

    private static ChartSpec TourismBedNights(DataCache data)
    {
        var rows = data.TourismVisitors.OrderBy(r => ParseQuarter(r.Quarter)).ToList();

        return new ChartSpec
        {
            Title = "Visitor bed nights",
            Kind = "column",
            XFormat = "quarter",
            YTitle = "Bed nights",
            Series = [Dated(rows, r => ParseQuarter(r.Quarter), "Bed nights", r => r.BedNights)],
            Note = "One visitor staying one night is one bed night. " + VisitorSurveyNote,
            DataFiles = ["tourism/visitors.json"]
        };
    }

    private static ChartSpec TourismOccupancy(DataCache data)
    {
        var rows = data.TourismOccupancy.OrderBy(r => r.Date).ToList();

        return new ChartSpec
        {
            Title = "Visitor accommodation occupancy",
            XFormat = "month",
            YTitle = "Occupancy",
            Suffix = "%",
            Decimals = 1,
            Series =
            [
                Dated(rows.Where(r => r.Method == "Historic"), r => r.Date, "To February 2022", r => r.Percent),
                Dated(rows.Where(r => r.Method == "Current"), r => r.Date, "From May 2022", r => r.Percent)
            ],
            Note = "The way occupancy is measured changed in May 2022, so the two lines are not comparable.",
            DataFiles = ["tourism/occupancy.json"]
        };
    }

    private static ChartSpec TourismAccommodationCapacity(DataCache data) => new()
    {
        Title = "Visitor accommodation capacity",
        YTitle = "People",
        Series = Yearly(data.TourismAccommodationCapacity, r => r.Year, ("Capacity", r => r.Capacity)),
        Note = "The most people the island's hotels, guest houses, self-catering and campsites can sleep, not counting extra summer-only capacity.",
        DataFiles = ["tourism/accommodation_capacity.json"]
    };

    // ---- tax ----

    private static ChartSpec EconomyTaxIncome(DataCache data) => new()
    {
        Title = "States tax income by source",
        Kind = "column",
        Stacked = true,
        YTitle = "Tax income",
        Prefix = "£",
        Suffix = "m",
        Decimals = 1,
        Series = Yearly(data.EconomyTaxIncome, r => r.Year,
            ("Income tax, individuals", r => r.IncomeTaxIndividuals),
            ("Income tax, companies", r => r.IncomeTaxCompanies),
            ("Income tax, distributed profits", r => r.IncomeTaxDistributedProfits),
            ("Excise and import duties", r => r.ExciseAndImportDuties),
            ("Property tax", r => r.PropertyTax),
            ("Document duty", r => r.DocumentDuty)),
        Note = "The main taxes only. The breakdown for 2024 has not been found. Company tax in 2025 includes the new minimum tax on large multinationals. Social security contributions are not included.",
        DataFiles = ["economy/tax_income.json"]
    };
}

using System.Text.Json;
using System.Threading.Tasks;
using DataGg.Core.Guernsey.Buses;
using DataGg.Core.Guernsey.Crime;
using DataGg.Core.Guernsey.Earnings;
using DataGg.Core.Guernsey.Education;
using DataGg.Core.Guernsey.Emissions;
using DataGg.Core.Guernsey.Employment;
using DataGg.Core.Guernsey.Energy;
using DataGg.Core.Guernsey.Finance;
using DataGg.Core.Guernsey.FireAndRescue;
using DataGg.Core.Guernsey.GovernmentSpending;
using DataGg.Core.Guernsey.Health;
using DataGg.Core.Guernsey.Houses;
using DataGg.Core.Guernsey.Inflation;
using DataGg.Core.Guernsey.OverseasAid;
using DataGg.Core.Guernsey.Population;
using DataGg.Core.Guernsey.Sailings;
using DataGg.Core.Guernsey.Tourism;
using DataGg.Core.Guernsey.Traffic;
using DataGg.Core.Guernsey.Transport;
using DataGg.Core.Guernsey.Waste;
using DataGg.Core.Guernsey.Water;
using DataGg.Core.Guernsey.Weather;
using DataGg.Core.Types;

namespace DataGg.Database;

public class GuernseyDb
{
    public async Task<DataCache> GetDataCache()
    {
        return new DataCache
        {
            BusUsage = await GetBusUsage(),
            Crime = await GetCrime(),
            CrimePrisonPopulation = await GetCrimePrisonPopulation(),
            CrimeWorried = await GetCrimeWorried(),
            EarningsAgeGroup = await GetEarningsAgeGroup(),
            EarningsSector = await GetEducationEarningsSector(),
            EarningsSex = await GetEducationEarningsSex(),
            EducationGcseOverall = await GetEducationGcseOverall(),
            EducationGcseSchool = await GetEducationGcseSchool(),
            EducationPost16Results = await GetEducationPost16Results(),
            EducationStudentsInUk = await GetEducationStudentsInUk(),
            EmissionSource = await GetEmissionSource(),
            EmissionType = await GetEmissionType(),
            EmploymentSector = await GetEmploymentSector(),
            EmploymentTotals = await GetEmploymentTotals(),
            EnergyElectricityConsumption = await GetEnergyElectricityConsumption(),
            EnergyElectricityImportVsGenerated = await GetEnergyElectricityImportVsGenerated(),
            EnergyGas = await GetEnergyGas(),
            EnergyOilImports = await GetEnergyOilImports(),
            EnergyRenewable = await GetEnergyRenewable(),
            FinanceBanking = await GetFinanceBanking(),
            FinanceFundsUnderManagement = await GetFinanceFundsUnderManagement(),
            FireAndRescueAttendances = await GetFireAndRescueAttendances(),
            GovSpendingBreakdown = await GetGovSpendingBreakdown(),
            HealthChestAndHeartConcerns = await GetHealthChestAndHeartConcerns(),
            HealthChestAndHeartTotals = await GetHealthChestAndHeartTotals(),
            HealthMedicalUnitBedDays = await GetHealthMedicalUnitBedDays(),
            HealthMedUnitBedDaysFiveYrAvg = await GetHealthMedUnitBedDaysFiveYrAvg(),
            HouseBedrooms = await GetHouseBedrooms(),
            HouseLocalPrices = await GetHouseLocalPrices(),
            HouseOpenPrices = await GetHouseOpenPrices(),
            HouseTypes = await GetHouseTypes(),
            HouseUnits = await GetHouseUnits(),
            InflationChanges = await GetInflationChanges(),
            InflationRpixGroupChanges = await GetInflationRpixGroupChanges(),
            InflationRpiGroupChanges = await GetInflationRpiGroupChanges(),
            OverseasContributions = await GetOverseasContributions(),
            PopulationAge = await GetPopulationAge(),
            PopulationAgeFemale = await GetPopulationAgeFemale(),
            PopulationAgeMale = await GetPopulationAgeMale(),
            PopulationBirthplace = await GetPopulationBirthplace(),
            PopulationChanges = await GetPopulationChanges(),
            PopulationDistrict = await GetPopulationDistrict(),
            PopulationParish = await GetPopulationParish(),
            Population = await GetPopulation(),
            SailingsCondorPunctuality = await GetSailingsCondorPunctuality(),
            SailingsCruises = await GetSailingsCruises(),
            TourismAirByMonth = await GetTourismAirByMonth(),
            TourismCruises = await GetTourismCruises(),
            TourismSeaByMonth = await GetTourismSeaByMonth(),
            TourismAirDeparturesByMonth = await GetTourismAirDeparturesByMonth(),
            TourismSeaDeparturesByMonth = await GetTourismSeaDeparturesByMonth(),
            Traffic = await GetTraffic(),
            TrafficClassifications = await GetTrafficClassifications(),
            TrafficCollisions = await GetTrafficCollisions(),
            TrafficInjuries = await GetTrafficInjuries(),
            TransportRegisteredVehicles = await GetTransportRegisteredVehicles(),
            WasteCommercialAndIndustrial = await GetWasteCommercialAndIndustrialWaste(),
            WasteConstructionAndDemolition = await GetWasteConstructionAndDemolition(),
            WasteHousehold = await GetWasteHousehold(),
            WaterDomesticConsumption = await GetWaterDomesticConsumption(),
            WaterNitrateConcentration = await GetWaterNitrateConcentration(),
            WaterPollutionIncidents = await GetWaterPollutionIncidents(),
            WaterUnaccounted = await GetWaterUnaccounted(),
            WaterConsumption = await GetWaterConsumption(),
            WaterQualityCompliance = await GetWaterQualityCompliance(),
            WaterStorage = await GetWaterStorage(),
            WeatherFrostDays = await GetWeatherFrostDays(),
            WeatherMetOfficeAnnual = await GetWeatherMetOfficeAnnual(),
            WeatherMetOfficeMonthly = await GetWeatherMetOfficeMonthly(),
            CrimeDomesticAbuse = await GetCrimeDomesticAbuse(),
            HousingAffordability = await GetHousingAffordability(),
            HousingLocalRents = await GetHousingLocalRents(),
            WeatherFog = await GetWeatherFog(),
            WeatherSeaTemperature = await GetWeatherSeaTemperature(),
            TransportElectricVehicles = await GetTransportElectricVehicles(),
            HealthLifeExpectancy = await GetHealthLifeExpectancy(),
            FishingCatches = await GetFishingCatches(),
            EnvironmentAirQuality = await GetEnvironmentAirQuality(),
            EnvironmentCattle = await GetEnvironmentCattle(),
            EnvironmentAsianHornets = await GetEnvironmentAsianHornets(),
            EconomyFreight = await GetEconomyFreight(),
            EducationGcseAttainment = await GetEducationGcseAttainment(),
            TourismVisitors = await GetTourismVisitors(),
            TourismVisitorOrigin = await GetTourismVisitorOrigin(),
            TourismOccupancy = await GetTourismOccupancy(),
            TourismAccommodationCapacity = await GetTourismAccommodationCapacity(),
            EconomyTaxIncome = await GetEconomyTaxIncome(),
            ElectionsResults = await GetElectionsResults(),
            ElectionsTurnout = await GetElectionsTurnout(),
            ElectionsReferendum = await GetElectionsReferendum(),
            DeputiesVoting = await GetDeputiesVoting(),
            DeputiesMeetings = await GetDeputiesMeetings(),
            BenefitsClaimants = await GetBenefitsClaimants(),
            BenefitsExpenditure = await GetBenefitsExpenditure(),
            BenefitsInsuranceFund = await GetBenefitsInsuranceFund(),
            HealthCausesOfDeath = await GetHealthCausesOfDeath(),
            HealthWaitingTimes = await GetHealthWaitingTimes(),
            HousesSupply = await GetHousesSupply(),
            HousesPipeline = await GetHousesPipeline(),
            EconomyCompanies = await GetEconomyCompanies(),
            EconomyGdp = await GetEconomyGdp(),
        };
    }

    private static Task<string> ReadJson(string filename)
    {
        return DataFiles.Read(filename);
    }

    public async Task<BusUsage[]> GetBusUsage()
    {
        var json = await ReadJson("buses/bus_usage.json");
        var busUsage = JsonSerializer.Deserialize<BusUsage[]>(json);
        return busUsage;
    }

    public async Task<Crime[]> GetCrime()
    {
        var json = await ReadJson("crime/crime.json");
        var crime = JsonSerializer.Deserialize<Crime[]>(json);
        return crime;
    }

    public async Task<PrisonPopulation[]> GetCrimePrisonPopulation()
    {
        var json = await ReadJson("crime/prison_population.json");
        var prisonPopulation = JsonSerializer.Deserialize<PrisonPopulation[]>(json);
        return prisonPopulation;
    }

    public async Task<Worried[]> GetCrimeWorried()
    {
        var json = await ReadJson("crime/worried.json");
        var worried = JsonSerializer.Deserialize<Worried[]>(json);
        return worried;
    }

    public async Task<EarningsAgeGroup[]> GetEarningsAgeGroup()
    {
        var json = await ReadJson("earnings/earnings_age_group.json");
        var earningsAgeGroup = JsonSerializer.Deserialize<EarningsAgeGroup[]>(json);
        return earningsAgeGroup;
    }

    public async Task<EarningsSector[]> GetEducationEarningsSector()
    {
        var json = await ReadJson("earnings/earnings_sector.json");
        var earningsSector = JsonSerializer.Deserialize<EarningsSector[]>(json);
        return earningsSector;
    }

    public async Task<EarningsSex[]> GetEducationEarningsSex()
    {
        var json = await ReadJson("earnings/earnings_sex.json");
        var earningsSex = JsonSerializer.Deserialize<EarningsSex[]>(json);
        return earningsSex;
    }

    public async Task<GcseOverall[]> GetEducationGcseOverall()
    {
        var json = await ReadJson("education/gcse_overall.json");
        var gcseOverall = JsonSerializer.Deserialize<GcseOverall[]>(json);
        return gcseOverall;
    }

    public async Task<GcseSchool[]> GetEducationGcseSchool()
    {
        var json = await ReadJson("education/gcse_school.json");
        var gcseSchool = JsonSerializer.Deserialize<GcseSchool[]>(json);
        return gcseSchool;
    }

    public async Task<Post16Results[]> GetEducationPost16Results()
    {
        var json = await ReadJson("education/post16results.json");
        var post16Results = JsonSerializer.Deserialize<Post16Results[]>(json);
        return post16Results;
    }

    public async Task<StudentsInUk[]> GetEducationStudentsInUk()
    {
        var json = await ReadJson("education/students_in_uk.json");
        var studentsInUk = JsonSerializer.Deserialize<StudentsInUk[]>(json);
        return studentsInUk;
    }

    public async Task<Source[]> GetEmissionSource()
    {
        var json = await ReadJson("emissions/source.json");
        var source = JsonSerializer.Deserialize<Source[]>(json);
        return source;
    }

    public async Task<Type[]> GetEmissionType()
    {
        var json = await ReadJson("emissions/type.json");
        var type = JsonSerializer.Deserialize<Type[]>(json);
        return type;
    }

    public async Task<Sector[]> GetEmploymentSector()
    {
        var json = await ReadJson("employment/sectors.json");
        var sector = JsonSerializer.Deserialize<Sector[]>(json);
        return sector;
    }

    public async Task<Totals[]> GetEmploymentTotals()
    {
        var json = await ReadJson("employment/totals.json");
        var totals = JsonSerializer.Deserialize<Totals[]>(json);
        return totals;
    }

    public async Task<Consumption[]> GetEnergyElectricityConsumption()
    {
        var json = await ReadJson("energy/electricity_consumption.json");
        var electricityConsumption = JsonSerializer.Deserialize<Consumption[]>(json);
        return electricityConsumption;
    }

    public async Task<ImportedVsGenerated[]> GetEnergyElectricityImportVsGenerated()
    {
        var json = await ReadJson("energy/electricity_import_vs_generated.json");
        var electricityImportVsGenerated = JsonSerializer.Deserialize<ImportedVsGenerated[]>(json);
        return electricityImportVsGenerated;
    }

    public async Task<Gas[]> GetEnergyGas()
    {
        var json = await ReadJson("energy/gas.json");
        var gas = JsonSerializer.Deserialize<Gas[]>(json);
        return gas;
    }

    public async Task<OilImports[]> GetEnergyOilImports()
    {
        var json = await ReadJson("energy/oil_imports.json");
        var oilImports = JsonSerializer.Deserialize<OilImports[]>(json);
        return oilImports;
    }

    public async Task<Renewable[]> GetEnergyRenewable()
    {
        var json = await ReadJson("energy/renewable_energy.json");
        var renewableEnergy = JsonSerializer.Deserialize<Renewable[]>(json);
        return renewableEnergy;
    }

    public async Task<Banking[]> GetFinanceBanking()
    {
        var json = await ReadJson("finance/banking.json");
        var banking = JsonSerializer.Deserialize<Banking[]>(json);
        return banking;
    }

    public async Task<FundsUnderManagement[]> GetFinanceFundsUnderManagement()
    {
        var json = await ReadJson("finance/fundsundermanagement.json");
        var fundsUnderManagement = JsonSerializer.Deserialize<FundsUnderManagement[]>(json);
        return fundsUnderManagement;
    }

    public async Task<Attendances[]> GetFireAndRescueAttendances()
    {
        var json = await ReadJson("fire_and_rescue/attendances.json");
        var attendances = JsonSerializer.Deserialize<Attendances[]>(json);
        return attendances;
    }

    public async Task<BreakdownContainer[]> GetGovSpendingBreakdown()
    {
        var json = await ReadJson("government_spending/breakdown.json");
        var breakdown = JsonSerializer.Deserialize<BreakdownContainer[]>(json);
        return breakdown;
    }

    public async Task<ChestAndHeartConcerns[]> GetHealthChestAndHeartConcerns()
    {
        var json = await ReadJson("health/chest_and_heart_concerns.json");
        var chestAndHeartConcerns = JsonSerializer.Deserialize<ChestAndHeartConcerns[]>(json);
        return chestAndHeartConcerns;
    }

    public async Task<ChestAndHeartTotals[]> GetHealthChestAndHeartTotals()
    {
        var json = await ReadJson("health/chest_and_heart_totals.json");
        var chestAndHeartTotals = JsonSerializer.Deserialize<ChestAndHeartTotals[]>(json);
        return chestAndHeartTotals;
    }

    public async Task<MedUnitBedDaysFiveYrAvg[]> GetHealthMedUnitBedDaysFiveYrAvg()
    {
        var json = await ReadJson("health/med_unit_bed_days_five_yr_avg.json");
        var medUnitBedDaysFiveYrAvg = JsonSerializer.Deserialize<MedUnitBedDaysFiveYrAvg[]>(json);
        return medUnitBedDaysFiveYrAvg;
    }
    public async Task<MedicalUnitBedDays[]> GetHealthMedicalUnitBedDays()
    {
        var json = await ReadJson("health/medical_unit_bed_days.json");
        var medUnitBedDaysFiveYrAvg = JsonSerializer.Deserialize<MedicalUnitBedDays[]>(json);
        return medUnitBedDaysFiveYrAvg;
    }
    public async Task<Bedroom[]> GetHouseBedrooms()
    {
        var json = await ReadJson("houses/bedrooms.json");
        var bedrooms = JsonSerializer.Deserialize<Bedroom[]>(json);
        return bedrooms;
    }

    public async Task<LocalPrices[]> GetHouseLocalPrices()
    {
        var json = await ReadJson("houses/local_prices.json");
        var localPrices = JsonSerializer.Deserialize<LocalPrices[]>(json);
        return localPrices;
    }

    public async Task<OpenPrices[]> GetHouseOpenPrices()
    {
        var json = await ReadJson("houses/open_prices.json");
        var openPrices = JsonSerializer.Deserialize<OpenPrices[]>(json);
        return openPrices;
    }

    public async Task<Types[]> GetHouseTypes()
    {
        var json = await ReadJson("houses/types.json");
        var types = JsonSerializer.Deserialize<Types[]>(json);
        return types;
    }

    public async Task<Units[]> GetHouseUnits()
    {
        var json = await ReadJson("houses/units.json");
        var units = JsonSerializer.Deserialize<Units[]>(json);
        return units;
    }

    public async Task<Core.Guernsey.Inflation.Changes[]> GetInflationChanges()
    {
        var json = await ReadJson("inflation/changes.json");
        var changes = JsonSerializer.Deserialize<Core.Guernsey.Inflation.Changes[]>(json);
        return changes;
    }

    public async Task<RpixGroupChanges[]> GetInflationRpixGroupChanges()
    {
        var json = await ReadJson("inflation/rpix_group_changes.json");
        var rpixGroupChanges = JsonSerializer.Deserialize<RpixGroupChanges[]>(json);
        return rpixGroupChanges;
    }

    public async Task<RpiGroupChanges[]> GetInflationRpiGroupChanges()
    {
        var json = await ReadJson("inflation/rpi_group_changes.json");
        var rpiGroupChanges = JsonSerializer.Deserialize<RpiGroupChanges[]>(json);
        return rpiGroupChanges;
    }

    public async Task<Contributions[]> GetOverseasContributions()
    {
        var json = await ReadJson("overseas_aid/contributions.json");
        var contributions = JsonSerializer.Deserialize<Contributions[]>(json);
        return contributions;
    }

    public async Task<Age[]> GetPopulationAge()
    {
        var json = await ReadJson("population/age.json");
        var age = JsonSerializer.Deserialize<Age[]>(json);
        return age;
    }

    public async Task<AgeFemale[]> GetPopulationAgeFemale()
    {
        var json = await ReadJson("population/age_female.json");
        var ageFemale = JsonSerializer.Deserialize<AgeFemale[]>(json);
        return ageFemale;
    }

    public async Task<AgeMale[]> GetPopulationAgeMale()
    {
        var json = await ReadJson("population/age_male.json");
        var ageMale = JsonSerializer.Deserialize<AgeMale[]>(json);
        return ageMale;
    }

    public async Task<Birthplace[]> GetPopulationBirthplace()
    {
        var json = await ReadJson("population/birthplace.json");
        var birthplace = JsonSerializer.Deserialize<Birthplace[]>(json);
        return birthplace;
    }

    public async Task<Core.Guernsey.Population.Changes[]> GetPopulationChanges()
    {
        var json = await ReadJson("population/changes.json");
        var changes = JsonSerializer.Deserialize<Core.Guernsey.Population.Changes[]>(json);
        return changes;
    }

    public async Task<District[]> GetPopulationDistrict()
    {
        var json = await ReadJson("population/district.json");
        var district = JsonSerializer.Deserialize<District[]>(json);
        return district;
    }

    public async Task<Parish[]> GetPopulationParish()
    {
        var json = await ReadJson("population/parish.json");
        var parish = JsonSerializer.Deserialize<Parish[]>(json);
        return parish;
    }

    public async Task<Population[]> GetPopulation()
    {
        var json = await ReadJson("population/population.json");
        var population = JsonSerializer.Deserialize<Population[]>(json);
        return population;
    }

    public async Task<CondorPunctuality[]> GetSailingsCondorPunctuality()
    {
        var json = await ReadJson("sailings/condor_punctuality.json");
        var condorPunctuality = JsonSerializer.Deserialize<CondorPunctuality[]>(json);
        return condorPunctuality;
    }

    public async Task<Core.Guernsey.Sailings.Cruises[]> GetSailingsCruises()
    {
        var json = await ReadJson("sailings/cruises.json");
        var cruises = JsonSerializer.Deserialize<Core.Guernsey.Sailings.Cruises[]>(json);
        return cruises;
    }

    public async Task<AirByMonth[]> GetTourismAirDeparturesByMonth()
    {
        var json = await ReadJson("tourism/air_departures_by_month.json");
        return JsonSerializer.Deserialize<AirByMonth[]>(json);
    }

    public async Task<SeaByMonth[]> GetTourismSeaDeparturesByMonth()
    {
        var json = await ReadJson("tourism/sea_departures_by_month.json");
        return JsonSerializer.Deserialize<SeaByMonth[]>(json);
    }

    public async Task<AirByMonth[]> GetTourismAirByMonth()
    {
        var json = await ReadJson("tourism/air_by_month.json");
        var airByMonth = JsonSerializer.Deserialize<AirByMonth[]>(json);
        return airByMonth;
    }

    public async Task<Core.Guernsey.Tourism.Cruises[]> GetTourismCruises()
    {
        var json = await ReadJson("tourism/cruises.json");
        var cruises = JsonSerializer.Deserialize<Core.Guernsey.Tourism.Cruises[]>(json);
        return cruises;
    }

    public async Task<SeaByMonth[]> GetTourismSeaByMonth()
    {
        var json = await ReadJson("tourism/sea_by_month.json");
        var seaByMonth = JsonSerializer.Deserialize<SeaByMonth[]>(json);
        return seaByMonth;
    }

    public async Task<Traffic[]> GetTraffic()
    {
        var json = await ReadJson("traffic/traffic.json");
        var traffic = JsonSerializer.Deserialize<Traffic[]>(json);
        return traffic;
    }

    public async Task<TrafficClassifications[]> GetTrafficClassifications()
    {
        var json = await ReadJson("traffic/traffic_classifications.json");
        var trafficClassifications = JsonSerializer.Deserialize<TrafficClassifications[]>(json);
        return trafficClassifications;
    }

    public async Task<TrafficCollisions[]> GetTrafficCollisions()
    {
        var json = await ReadJson("traffic/traffic_collisions.json");
        var trafficCollisions = JsonSerializer.Deserialize<TrafficCollisions[]>(json);
        return trafficCollisions;
    }

    public async Task<TrafficInjuries[]> GetTrafficInjuries()
    {
        var json = await ReadJson("traffic/traffic_injuries.json");
        var trafficInjuries = JsonSerializer.Deserialize<TrafficInjuries[]>(json);
        return trafficInjuries;
    }

    public async Task<RegisteredVehicles[]> GetTransportRegisteredVehicles()
    {
        var json = await ReadJson("transport/registered_vehicles.json");
        var registeredVehicles = JsonSerializer.Deserialize<RegisteredVehicles[]>(json);
        return registeredVehicles;
    }

    public async Task<CommericalAndIndustrial[]> GetWasteCommercialAndIndustrialWaste()
    {
        var json = await ReadJson("waste/commercial_and_industrial_waste.json");
        var commercialAndIndustrialWaste = JsonSerializer.Deserialize<CommericalAndIndustrial[]>(json);
        return commercialAndIndustrialWaste;
    }

    public async Task<ConstructionAndDemolition[]> GetWasteConstructionAndDemolition()
    {
        var json = await ReadJson("waste/construction_and_demolition_waste.json");
        var constructionAndDemolitionWaste = JsonSerializer.Deserialize<ConstructionAndDemolition[]>(json);
        return constructionAndDemolitionWaste;
    }

    public async Task<Household[]> GetWasteHousehold()
    {
        var json = await ReadJson("waste/household_waste.json");
        var householdWaste = JsonSerializer.Deserialize<Household[]>(json);
        return householdWaste;
    }

    public async Task<DomesticConsumption[]> GetWaterDomesticConsumption()
    {
        var json = await ReadJson("water/domestic_consumption.json");
        var domesticConsumption = JsonSerializer.Deserialize<DomesticConsumption[]>(json);
        return domesticConsumption;
    }

    public async Task<NitrateConcentration[]> GetWaterNitrateConcentration()
    {
        var json = await ReadJson("water/nitrate_concentration.json");
        var nitrateConcentration = JsonSerializer.Deserialize<NitrateConcentration[]>(json);
        return nitrateConcentration;
    }

    public async Task<PollutionIncidents[]> GetWaterPollutionIncidents()
    {
        var json = await ReadJson("water/pollution_incidents.json");
        var pollutionIncidents = JsonSerializer.Deserialize<PollutionIncidents[]>(json);
        return pollutionIncidents;
    }

    public async Task<UnaccountedWater[]> GetWaterUnaccounted()
    {
        var json = await ReadJson("water/unaccounted_water.json");
        var unaccountedWater = JsonSerializer.Deserialize<UnaccountedWater[]>(json);
        return unaccountedWater;
    }

    public async Task<WaterConsumption[]> GetWaterConsumption()
    {
        var json = await ReadJson("water/water_consumption.json");
        var waterConsumption = JsonSerializer.Deserialize<WaterConsumption[]>(json);
        return waterConsumption;
    }

    public async Task<WaterQualityCompliance[]> GetWaterQualityCompliance()
    {
        var json = await ReadJson("water/water_quality_compliance.json");
        var waterQualityCompliance = JsonSerializer.Deserialize<WaterQualityCompliance[]>(json);
        return waterQualityCompliance;
    }

    public async Task<WaterStorage[]> GetWaterStorage()
    {
        var json = await ReadJson("water/water_storage.json");
        var waterStorage = JsonSerializer.Deserialize<WaterStorage[]>(json);
        return waterStorage;
    }

    public async Task<FrostDays[]> GetWeatherFrostDays()
    {
        var json = await ReadJson("weather/frost_days.json");
        var frostDays = JsonSerializer.Deserialize<FrostDays[]>(json);
        return frostDays;
    }

    public async Task<MetOfficeAnnual[]> GetWeatherMetOfficeAnnual()
    {
        var json = await ReadJson("weather/metoffice_annual_report.json");
        var metofficeAnnualReport = JsonSerializer.Deserialize<MetOfficeAnnual[]>(json);
        return metofficeAnnualReport;
    }

    public async Task<MetOfficeMonthly[]> GetWeatherMetOfficeMonthly()
    {
        var json = await ReadJson("weather/metoffice_monthly_report.json");
        var metofficeMonthlyReport = JsonSerializer.Deserialize<MetOfficeMonthly[]>(json);
        return metofficeMonthlyReport;
    }

    public async Task<DataGg.Core.Guernsey.Economy.Gdp[]> GetEconomyGdp()
    {
        var json = await ReadJson("economy/gdp.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Economy.Gdp[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Economy.Companies[]> GetEconomyCompanies()
    {
        var json = await ReadJson("economy/companies.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Economy.Companies[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Elections.Results[]> GetElectionsResults()
    {
        var json = await ReadJson("elections/results.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Elections.Results[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Elections.Turnout[]> GetElectionsTurnout()
    {
        var json = await ReadJson("elections/turnout.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Elections.Turnout[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Elections.Referendum[]> GetElectionsReferendum()
    {
        var json = await ReadJson("elections/referendum.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Elections.Referendum[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Deputies.Voting[]> GetDeputiesVoting()
    {
        var json = await ReadJson("deputies/voting.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Deputies.Voting[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Deputies.Meetings[]> GetDeputiesMeetings()
    {
        var json = await ReadJson("deputies/meetings.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Deputies.Meetings[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Benefits.Claimants[]> GetBenefitsClaimants()
    {
        var json = await ReadJson("benefits/claimants.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Benefits.Claimants[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Benefits.Expenditure[]> GetBenefitsExpenditure()
    {
        var json = await ReadJson("benefits/expenditure.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Benefits.Expenditure[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Benefits.InsuranceFund[]> GetBenefitsInsuranceFund()
    {
        var json = await ReadJson("benefits/insurance_fund.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Benefits.InsuranceFund[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Health.CausesOfDeath[]> GetHealthCausesOfDeath()
    {
        var json = await ReadJson("health/causes_of_death.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Health.CausesOfDeath[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Health.WaitingTimes[]> GetHealthWaitingTimes()
    {
        var json = await ReadJson("health/waiting_times.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Health.WaitingTimes[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Houses.Supply[]> GetHousesSupply()
    {
        var json = await ReadJson("houses/supply.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Houses.Supply[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Houses.Pipeline[]> GetHousesPipeline()
    {
        var json = await ReadJson("houses/pipeline.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Houses.Pipeline[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Tourism.Visitors[]> GetTourismVisitors()
    {
        var json = await ReadJson("tourism/visitors.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Tourism.Visitors[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Tourism.VisitorOrigin[]> GetTourismVisitorOrigin()
    {
        var json = await ReadJson("tourism/visitor_origin.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Tourism.VisitorOrigin[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Tourism.Occupancy[]> GetTourismOccupancy()
    {
        var json = await ReadJson("tourism/occupancy.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Tourism.Occupancy[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Tourism.AccommodationCapacity[]> GetTourismAccommodationCapacity()
    {
        var json = await ReadJson("tourism/accommodation_capacity.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Tourism.AccommodationCapacity[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Economy.TaxIncome[]> GetEconomyTaxIncome()
    {
        var json = await ReadJson("economy/tax_income.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Economy.TaxIncome[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Education.GcseAttainment[]> GetEducationGcseAttainment()
    {
        var json = await ReadJson("education/gcse_attainment.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Education.GcseAttainment[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Economy.Freight[]> GetEconomyFreight()
    {
        var json = await ReadJson("economy/freight.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Economy.Freight[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Environment.AsianHornets[]> GetEnvironmentAsianHornets()
    {
        var json = await ReadJson("environment/asian_hornets.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Environment.AsianHornets[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Environment.Cattle[]> GetEnvironmentCattle()
    {
        var json = await ReadJson("environment/cattle.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Environment.Cattle[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Environment.AirQuality[]> GetEnvironmentAirQuality()
    {
        var json = await ReadJson("environment/air_quality.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Environment.AirQuality[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Fishing.Catches[]> GetFishingCatches()
    {
        var json = await ReadJson("fishing/catches.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Fishing.Catches[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Health.LifeExpectancy[]> GetHealthLifeExpectancy()
    {
        var json = await ReadJson("health/life_expectancy.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Health.LifeExpectancy[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Transport.ElectricVehicles[]> GetTransportElectricVehicles()
    {
        var json = await ReadJson("transport/electric_vehicles.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Transport.ElectricVehicles[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Weather.SeaTemperature[]> GetWeatherSeaTemperature()
    {
        var json = await ReadJson("weather/sea_temperature.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Weather.SeaTemperature[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Weather.Fog[]> GetWeatherFog()
    {
        var json = await ReadJson("weather/fog.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Weather.Fog[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Houses.LocalRents[]> GetHousingLocalRents()
    {
        var json = await ReadJson("houses/local_rents.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Houses.LocalRents[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Houses.Affordability[]> GetHousingAffordability()
    {
        var json = await ReadJson("houses/affordability.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Houses.Affordability[]>(json);
    }

    public async Task<DataGg.Core.Guernsey.Crime.DomesticAbuse[]> GetCrimeDomesticAbuse()
    {
        var json = await ReadJson("crime/domestic_abuse.json");
        return JsonSerializer.Deserialize<DataGg.Core.Guernsey.Crime.DomesticAbuse[]>(json);
    }
}
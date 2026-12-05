using DataGg.Core.Guernsey.Sailings;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;

namespace DataGg.Core.Live;

/// <summary>Reads today's and tomorrow's arrivals and departures from the gov.gg harbour boards.</summary>
public class HarbourScraper
{
    private const string ArrivalUrl = "https://boards.gov.gg/webservices/harbours.asmx/GetTodaysArrivals?";
    private const string ArrivalTomUrl = "https://boards.gov.gg/webservices/harbours.asmx/GetTomorrowsArrivals?";
    private const string DepartureUrl = "https://boards.gov.gg/webservices/harbours.asmx/GetTodaysDepartures?";
    private const string DepartureTomUrl = "https://boards.gov.gg/webservices/harbours.asmx/GetTomorrowsDepartures?";

    private static readonly XNamespace Ns = "http://boards.gov.gg/";

    private readonly HttpClient _client;

    public HarbourScraper(HttpClient client)
    {
        _client = client;
    }

    /// <summary>
    /// Departures first, then arrivals, today before tomorrow. Throws if any of the four boards cannot
    /// be read, so a caller never mistakes a failed read for an empty harbour.
    /// </summary>
    public async Task<Harbour[]> Get()
    {
        var arrivals1 = GetUrlArrivals(ArrivalUrl);
        var arrivals2 = GetUrlArrivals(ArrivalTomUrl);

        var departures1 = GetUrlDepartures(DepartureUrl);
        var departures2 = GetUrlDepartures(DepartureTomUrl);

        await Task.WhenAll(arrivals1, arrivals2, departures1, departures2);

        return departures1.Result.Concat(departures2.Result)
            .Concat(arrivals1.Result).Concat(arrivals2.Result)
            .ToArray();
    }

    private async Task<string> GetString(string url)
    {
        using var response = await _client.PostAsync(url, new StringContent(string.Empty, Encoding.ASCII, "application/xml"));

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"Harbour board returned {(int)response.StatusCode} {response.StatusCode} for {url}");
        }

        return await response.Content.ReadAsStringAsync();
    }

    public async Task<Harbour[]> GetUrlArrivals(string url) => Parse(await GetString(url), arrivals: true);

    public async Task<Harbour[]> GetUrlDepartures(string url) => Parse(await GetString(url), arrivals: false);

    /// <summary>
    /// Reads one board's reply. A reply that is not the expected list of port calls throws; a list with
    /// nothing in it is a quiet harbour and gives an empty result. A port call with no vessel or no
    /// scheduled time is left out rather than failing the rest.
    /// </summary>
    public static Harbour[] Parse(string xml, bool arrivals)
    {
        XDocument document;
        try
        {
            document = XDocument.Parse(xml ?? string.Empty);
        }
        catch (XmlException ex)
        {
            throw new InvalidDataException("The harbour board reply was not XML.", ex);
        }

        if (document.Root?.Name != Ns + "ArrayOfPortCall")
        {
            throw new InvalidDataException($"The harbour board reply was a '{document.Root?.Name.LocalName}', not a list of port calls.");
        }

        var calls = new List<Harbour>();

        foreach (var item in document.Root.Elements(Ns + "PortCall"))
        {
            var vessel = Text(item, "VesselName");
            var scheduled = Time(item, arrivals ? "ETA_Original" : "ETD_Original");

            if (vessel == null || scheduled == null)
            {
                continue;
            }

            var actual = Time(item, arrivals ? "ata" : "atd");

            var call = new Harbour
            {
                Id = Text(item, "PortCallNumber"),
                Vessel = vessel,
                Time = scheduled.Value,
                Type = arrivals ? "Arrival" : "Departure",
                Expected = Time(item, arrivals ? "eta" : "etd"),
                Actual = actual,
                Status = Text(item, "status"),
                Delayed = Flag(item, arrivals ? "ArrivalDelayed" : "DepartureDelayed"),
                Cancelled = Flag(item, "Cancelled")
            };

            // the "A" is not a mistake to tidy: the published apps read these fields as they are
            var clock = actual?.ToString("HH:mmA") ?? string.Empty;

            if (arrivals)
            {
                call.Source = Text(item, "from") ?? string.Empty;
                call.Arrived = clock;
            }
            else
            {
                call.Destination = Text(item, "to") ?? string.Empty;
                call.Departed = clock;
            }

            calls.Add(call);
        }

        return calls.ToArray();
    }

    private static string Text(XElement item, string name)
    {
        var value = item.Element(Ns + name)?.Value.Trim();
        return string.IsNullOrEmpty(value) ? null : value;
    }

    private static DateTimeOffset? Time(XElement item, string name) =>
        DateTimeOffset.TryParse(Text(item, name), out var time) ? time : null;

    private static bool Flag(XElement item, string name) =>
        bool.TryParse(Text(item, name), out var flag) && flag;
}

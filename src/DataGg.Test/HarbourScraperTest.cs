using DataGg.Core.Live;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;

namespace DataGg.Test
{
    /// <summary>Reading a harbour board reply, without calling the board itself.</summary>
    [TestClass]
    public class HarbourScraperTest
    {
        private const string Open = "<?xml version=\"1.0\" encoding=\"utf-8\"?>" +
            "<ArrayOfPortCall xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns=\"http://boards.gov.gg/\">";

        private const string Close = "</ArrayOfPortCall>";

        private const string Finished = @"
  <PortCall>
    <PortCallNumber>P202602089</PortCallNumber>
    <VesselName>Islander</VesselName>
    <eta>2026-12-05T04:10:00</eta>
    <ata>2026-12-05T03:54:00</ata>
    <etd>2026-12-05T06:30:00</etd>
    <atd>2026-12-05T07:05:00</atd>
    <ETA>2026-12-05T04:10:00</ETA>
    <ATA>2026-12-05T03:54:00</ATA>
    <ETA_Original>2026-12-05T04:00:00</ETA_Original>
    <ETD_Original>2026-12-05T06:30:00</ETD_Original>
    <from>PORTSMOUTH</from>
    <to>CHERBOURG/PORTSMOUTH</to>
    <status>Finalised</status>
    <Delayed>true</Delayed>
    <ArrivalDelayed>true</ArrivalDelayed>
    <DepartureDelayed>false</DepartureDelayed>
    <Cancelled>false</Cancelled>
  </PortCall>";

        private const string Due = @"
  <PortCall>
    <PortCallNumber>P202602090</PortCallNumber>
    <VesselName>Islander</VesselName>
    <eta>2026-12-06T04:00:00</eta>
    <ata xsi:nil=""true"" />
    <etd>2026-12-06T06:30:00</etd>
    <atd xsi:nil=""true"" />
    <ETA_Original>2026-12-06T04:00:00</ETA_Original>
    <ETD_Original>2026-12-06T06:30:00</ETD_Original>
    <from>PORTSMOUTH</from>
    <to>CHERBOURG/PORTSMOUTH</to>
    <status>Authorised</status>
    <ArrivalDelayed>false</ArrivalDelayed>
    <DepartureDelayed>false</DepartureDelayed>
    <Cancelled>true</Cancelled>
  </PortCall>";

        private const string Nameless = @"
  <PortCall>
    <PortCallNumber>P1</PortCallNumber>
    <ETA_Original>2026-12-06T04:00:00</ETA_Original>
    <ETD_Original>2026-12-06T06:30:00</ETD_Original>
  </PortCall>";

        [TestMethod]
        public void ReadsAnArrival()
        {
            var calls = HarbourScraper.Parse(Open + Finished + Due + Close, arrivals: true);

            Assert.AreEqual(2, calls.Length);

            var arrived = calls[0];
            Assert.AreEqual("P202602089", arrived.Id);
            Assert.AreEqual("Islander", arrived.Vessel);
            Assert.AreEqual("Arrival", arrived.Type);
            Assert.AreEqual("PORTSMOUTH", arrived.Source);
            Assert.IsNull(arrived.Destination);
            Assert.AreEqual(new DateTime(2026, 12, 5, 4, 0, 0), arrived.Time.DateTime);
            Assert.AreEqual(new DateTime(2026, 12, 5, 4, 10, 0), arrived.Expected.Value.DateTime);
            Assert.AreEqual(new DateTime(2026, 12, 5, 3, 54, 0), arrived.Actual.Value.DateTime);
            Assert.AreEqual("03:54A", arrived.Arrived);
            Assert.AreEqual("Finalised", arrived.Status);
            Assert.IsTrue(arrived.Delayed);
            Assert.IsFalse(arrived.Cancelled);

            var due = calls[1];
            Assert.IsNull(due.Actual);
            Assert.AreEqual(string.Empty, due.Arrived);
            Assert.AreEqual("Authorised", due.Status);
            Assert.IsFalse(due.Delayed);
            Assert.IsTrue(due.Cancelled);
        }

        [TestMethod]
        public void ReadsADeparture()
        {
            var left = HarbourScraper.Parse(Open + Finished + Close, arrivals: false)[0];

            Assert.AreEqual("Departure", left.Type);
            Assert.AreEqual("CHERBOURG/PORTSMOUTH", left.Destination);
            Assert.IsNull(left.Source);
            Assert.AreEqual(new DateTime(2026, 12, 5, 6, 30, 0), left.Time.DateTime);
            Assert.AreEqual(new DateTime(2026, 12, 5, 7, 5, 0), left.Actual.Value.DateTime);
            Assert.AreEqual("07:05A", left.Departed);
            Assert.IsFalse(left.Delayed);
        }

        [TestMethod]
        public void SkipsAPortCallWithNoVessel()
        {
            var calls = HarbourScraper.Parse(Open + Nameless + Due + Close, arrivals: true);

            Assert.AreEqual(1, calls.Length);
            Assert.AreEqual("P202602090", calls[0].Id);
        }

        [TestMethod]
        public void AnEmptyListIsAQuietHarbour()
        {
            Assert.AreEqual(0, HarbourScraper.Parse(Open + Close, arrivals: true).Length);
        }

        [TestMethod]
        public void AnythingElseIsAFailedRead()
        {
            Assert.ThrowsExactly<InvalidDataException>(() => HarbourScraper.Parse(null, arrivals: true));
            Assert.ThrowsExactly<InvalidDataException>(() => HarbourScraper.Parse("Service unavailable", arrivals: true));
            Assert.ThrowsExactly<InvalidDataException>(() => HarbourScraper.Parse("<html><body>Error</body></html>", arrivals: false));
        }
    }
}

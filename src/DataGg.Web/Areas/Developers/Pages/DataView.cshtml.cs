using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DataGg.Core.Types;
using DataGg.Web.Models;
using DataGg.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Newtonsoft.Json;
using Serilog;

namespace DataGg.Web.Areas.Developers.Pages
{
    public class DataViewModel : BreadcrumPageModel
    {
        private readonly CacheManager _cacheManager;

        public bool Error { get; set; } = false;
        public DataCategoryDto DataCategory { get; set; }
        public DataSetDto DataSet { get; set; }
        public DataTable DataTable { get; set; }

        /// <summary>The dataset as it is stored, for the interactive grid.</summary>
        public string Json { get; set; }

        public DataViewModel(CacheManager cacheManager)
        {
            Breadcrums.Add(new Breadcrum("Developers", "/Developers"));
            _cacheManager = cacheManager;
        }

        public async Task<IActionResult> OnGetAsync(string dataCategoryStub, string dataSetStub)
        {
            return await Load(dataCategoryStub, dataSetStub) ? Page() : NotFound();
        }

        /// <summary>The dataset as a CSV download: /Developers/{category}/{dataset}/View?handler=Csv</summary>
        public async Task<IActionResult> OnGetCsvAsync(string dataCategoryStub, string dataSetStub)
        {
            if (!await Load(dataCategoryStub, dataSetStub))
            {
                return NotFound();
            }

            if (Error || DataTable == null)
            {
                return StatusCode(500);
            }

            var csv = new StringBuilder();
            csv.AppendLine(string.Join(",", DataTable.Columns.Cast<DataColumn>().Select(c => CsvField(c.ColumnName))));

            foreach (DataRow row in DataTable.Rows)
            {
                csv.AppendLine(string.Join(",", row.ItemArray.Select(CsvField)));
            }

            // the byte order mark makes Excel read the file as UTF-8
            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();

            return File(bytes, "text/csv", $"{DataCategory.Stub}-{DataSet.Stub}.csv".ToLowerInvariant());
        }

        private static string CsvField(object value)
        {
            var text = value switch
            {
                null or DBNull => string.Empty,
                DateTime d => d.TimeOfDay == TimeSpan.Zero ? d.ToString("yyyy-MM-dd") : d.ToString("s"),
                IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
                _ => value.ToString()
            };

            return text.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? $"\"{text.Replace("\"", "\"\"")}\"" : text;
        }

        private async Task<bool> Load(string dataCategoryStub, string dataSetStub)
        {
            Breadcrums.Add(new Breadcrum(dataCategoryStub, $"/Developers/{dataCategoryStub}"));
            Breadcrums.Add(new Breadcrum("View", $"/Developers/{dataCategoryStub}/{dataSetStub}"));

            var dataCategories = await _cacheManager.DataCategories.Get();

            var stubDataCategory = dataCategories
                .FirstOrDefault(dc => dc.Stub.Equals(dataCategoryStub, StringComparison.OrdinalIgnoreCase));

            if (stubDataCategory == null)
            {
                return false;
            }

            DataCategory = stubDataCategory;

            var stubDataSet = DataCategory.DataSets
                .FirstOrDefault(ds => ds.Stub.Equals(dataSetStub, StringComparison.OrdinalIgnoreCase));

            DataSet = stubDataSet;

            if (DataSet == null)
            {
                return false;
            }

            try
            {
                if (DataSet.Live)
                {
                    var liveData = await _cacheManager.GetLiveDataCache();

                    var json = string.Empty;

                    switch (DataSet.Filename)
                    {
                        case LiveDataCache.FlightsArrivals:
                            json = System.Text.Json.JsonSerializer.Serialize(liveData.AirportArrivals);
                            break;
                        case LiveDataCache.FlightsDepartures:
                            json = System.Text.Json.JsonSerializer.Serialize(liveData.AirportDepartures);
                            break;
                        case LiveDataCache.SailingsHarbour:
                            json = System.Text.Json.JsonSerializer.Serialize(liveData.Harbour);
                            break;
                    }
                    
                    Json = json;
                    DataTable = JsonConvert.DeserializeObject<DataTable>(json);
                }
                else
                {
                    Json = DataSet.CurrentDataJson.Json;
                    DataTable = JsonConvert.DeserializeObject<DataTable>(Json);
                }
            }
            catch(Exception ex)
            {
                Log.Error(ex, "Exception parsing JSON to DataTable [{dataCategoryStub} - {dataSetStub}]",
                    dataCategoryStub, dataSetStub);
                Error = true;
            }

            return true;
        }
    }
}

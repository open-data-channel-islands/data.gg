using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DataGg.Web.Services;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;

namespace DataGg.Web.Controllers;

/// <summary>
/// Every dataset as CSV at the same address as its JSON with ".csv" on the end, e.g.
/// /api/1.0/economy/gdp.csv, so a spreadsheet can import it with one formula.
/// </summary>
[ApiController]
[EnableCors(Startup.OpenDataCors)]
public class CsvController : ControllerBase
{
    private readonly DatasetCatalog _datasets;

    public CsvController(DatasetCatalog datasets)
    {
        _datasets = datasets;
    }

    [HttpGet("api/{topic}/{name}.csv")]
    [HttpGet("api/1.0/{topic}/{name}.csv")]
    [HttpGet("api/1.1/{topic}/{name}.csv")]
    [HttpGet("api/v1/{topic}/{name}.csv")]
    public async Task<IActionResult> Get(string topic, string name)
    {
        var entry = await _datasets.Find($"{topic}/{name}");
        var csv = entry == null ? null : await _datasets.Csv(entry);

        if (csv == null)
        {
            return NotFound();
        }

        // the byte order mark makes Excel read the file as UTF-8
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();

        return File(bytes, "text/csv; charset=utf-8");
    }
}

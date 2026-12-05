using System;
using System.Threading;
using System.Threading.Tasks;
using DataGg.Web.Charts;
using DataGg.Web.Reports;
using DataGg.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace DataGg.Web.Controllers;

/// <summary>
/// The data as a branded PDF at /report.pdf. With no query it holds everything; ?t= and ?d= narrow it
/// to topics and datasets, ?show= to figures, charts or tables, and ?from= and ?to= to a span of years.
/// The picker at /Report builds these addresses.
/// </summary>
[ApiController]
public class ReportController : ControllerBase
{
    private sealed record Made(byte[] Pdf, string FileName);

    // Laying out a few hundred pages takes a few seconds of one core, so reports are made one at a
    // time and kept for a while. The size limit stops made-up requests from filling the memory.
    private static readonly SemaphoreSlim OneAtATime = new(1, 1);
    private static readonly MemoryCache Kept = new(new MemoryCacheOptions { SizeLimit = 96 * 1024 * 1024 });

    private readonly ReportBuilder _builder;
    private readonly CacheManager _cacheManager;

    public ReportController(ReportBuilder builder, CacheManager cacheManager)
    {
        _builder = builder;
        _cacheManager = cacheManager;
    }

    [HttpGet("/report.pdf")]
    public async Task<IActionResult> Get(CancellationToken cancel)
    {
        var request = ReportRequest.Parse(Request.Query);
        var now = DateTime.UtcNow;
        var key = $"{_cacheManager.DataCache.LastCache.Ticks}|{now:yyyyMMdd}|{request.Key()}";

        if (!Kept.TryGetValue(key, out Made made))
        {
            await OneAtATime.WaitAsync(cancel);
            try
            {
                if (!Kept.TryGetValue(key, out made))
                {
                    var model = await _builder.Build(request, now);
                    if (model == null)
                    {
                        return NotFound("No datasets match that choice. Pick what you want at https://data.gg/Report");
                    }

                    var pdf = await Task.Run(() => ReportDocument.Generate(model), CancellationToken.None);
                    made = new Made(pdf, $"data-gg-{Embeds.FigureId(model.Title)}-{now:yyyy-MM-dd}.pdf");

                    Kept.Set(key, made, new MemoryCacheEntryOptions { Size = pdf.Length, SlidingExpiration = TimeSpan.FromMinutes(30) });
                }
            }
            finally
            {
                OneAtATime.Release();
            }
        }

        // shown in the browser rather than saved straight to disk; the name is used if the reader saves it
        Response.Headers.ContentDisposition = $"inline; filename=\"{made.FileName}\"";
        Response.Headers["X-Robots-Tag"] = "noindex";

        return File(made.Pdf, "application/pdf");
    }
}

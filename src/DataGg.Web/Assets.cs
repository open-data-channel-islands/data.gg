using System;
using System.IO;
using System.Linq;

namespace DataGg.Web;

/// <summary>Versions for static files whose address never changes, so browsers fetch a new copy after a deploy.</summary>
public static class Assets
{
    private static readonly Lazy<string> Css = new(() =>
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "wwwroot", "css");
        if (!Directory.Exists(folder))
        {
            folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "css");
        }

        // changes whenever any stylesheet in the bundle is edited
        return Directory.Exists(folder)
            ? Directory.GetFiles(folder, "*.css").Max(File.GetLastWriteTimeUtc).Ticks.ToString("x")
            : "0";
    });

    /// <summary>The address of the stylesheet bundle, with its version.</summary>
    public static string CssBundle => "/css/bundle.css?v=" + Css.Value;
}

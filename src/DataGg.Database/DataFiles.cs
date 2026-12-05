using System;
using System.IO;
using System.Threading.Tasks;

namespace DataGg.Database;

/// <summary>
/// The data lives in the Data folder of this project: index.json describes the topics and their
/// datasets, and each dataset's rows are in the file its Filename points to. The folder is copied
/// next to the built site, so a data update is a change to those files.
/// </summary>
internal static class DataFiles
{
    public const string Index = "index.json";

    private static readonly string Root = Path.Combine(AppContext.BaseDirectory, "Data");

    public static Task<string> Read(string filename)
    {
        return File.ReadAllTextAsync(Path.Combine(Root, filename.Replace('/', Path.DirectorySeparatorChar)));
    }
}

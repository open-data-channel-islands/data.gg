using DataGg.Core.Types;
using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace DataGg.Database;

public class RootDb
{
    /// <summary>The topics and their datasets, each with its data, as described by Data/index.json.</summary>
    public async Task<DataCategoryDto[]> GetData()
    {
        var categories = JsonSerializer.Deserialize<IndexCategory[]>(await DataFiles.Read(DataFiles.Index));

        foreach (var category in categories)
        {
            category.DataSets ??= Array.Empty<IndexDataSet>();
            ((DataCategoryDto)category).DataSets = category.DataSets;

            foreach (var dataSet in category.DataSets)
            {
                // live datasets are fetched on request and have no file
                if (dataSet.Live || dataSet.Updated == null)
                {
                    continue;
                }

                dataSet.DataJsons = new[]
                {
                    new DataJson
                    {
                        Stamp = dataSet.Updated.Value,
                        DataTo = dataSet.DataTo,
                        Json = await DataFiles.Read(dataSet.Filename)
                    }
                };
            }
        }

        return categories.Cast<DataCategoryDto>().ToArray();
    }

    private class IndexCategory : DataCategoryDto
    {
        public new IndexDataSet[] DataSets { get; set; }
    }

    private class IndexDataSet : DataSetDto
    {
        /// <summary>When the data file was last changed.</summary>
        public DateTime? Updated { get; set; }

        /// <summary>The last day the data covers; null when not recorded.</summary>
        public DateTime? DataTo { get; set; }
    }
}

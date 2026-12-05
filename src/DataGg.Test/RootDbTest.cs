using DataGg.Database;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace DataGg.Test
{
    [TestClass]
    public class RootDbTest
    {
        /// <summary>The index loads and every dataset it lists has its data file, with nothing left over.</summary>
        [TestMethod]
        public async Task IndexMatchesDataFiles()
        {
            var categories = await new RootDb().GetData();
            var dataSets = categories.SelectMany(c => c.DataSets).ToList();

            Assert.IsTrue(dataSets.Count > 0);

            foreach (var dataSet in dataSets.Where(ds => !ds.Live))
            {
                Assert.IsNotNull(dataSet.CurrentDataJson, $"{dataSet.Filename} has no Updated date in the index");
                Assert.IsFalse(string.IsNullOrWhiteSpace(dataSet.CurrentDataJson.Json), $"{dataSet.Filename} is empty");
            }

            var root = Path.Combine(System.AppContext.BaseDirectory, "Data");
            var onDisk = Directory.GetFiles(root, "*.json", SearchOption.AllDirectories)
                .Select(f => Path.GetRelativePath(root, f).Replace(Path.DirectorySeparatorChar, '/'))
                .Where(f => f != "index.json")
                .OrderBy(f => f);
            var listed = dataSets.Where(ds => !ds.Live).Select(ds => ds.Filename).OrderBy(f => f);

            CollectionAssert.AreEqual(listed.ToList(), onDisk.ToList());
        }
    }
}

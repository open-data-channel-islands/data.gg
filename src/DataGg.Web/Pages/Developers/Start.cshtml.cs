using DataGg.Web.Models;

namespace DataGg.Web.Pages.Developers;

/// <summary>The starter kit: copy-and-paste ways to get a first chart out of the data.</summary>
public class StartModel : BreadcrumPageModel
{
    public const string JsonUrl = Seo.Site + "/api/1.0/economy/gdp";
    public const string CsvUrl = Seo.Site + "/api/1.0/economy/gdp.csv";

    public StartModel()
    {
        Breadcrums.Add(new Breadcrum("Developers", "/Developers"));
        Breadcrums.Add(new Breadcrum("Starter kit", string.Empty));
    }

    public string JavaScript => $$"""
        <!doctype html>
        <html>
        <body>
          <canvas id="chart"></canvas>

          <script src="https://cdn.jsdelivr.net/npm/chart.js"></script>
          <script>
            fetch('{{JsonUrl}}')
              .then(response => response.json())
              .then(rows => {
                new Chart(document.getElementById('chart'), {
                  type: 'line',
                  data: {
                    labels: rows.map(row => row['Year']),
                    datasets: [{
                      label: 'Guernsey GDP (£ million)',
                      data: rows.map(row => row['Nominal GDP'])
                    }]
                  }
                });
              });
          </script>
        </body>
        </html>
        """;

    public string Python => $$"""
        # pip install pandas matplotlib
        import pandas as pd
        import matplotlib.pyplot as plt

        gdp = pd.read_csv("{{CsvUrl}}")

        gdp.plot(x="Year", y="Nominal GDP", title="Guernsey GDP (£ million)")
        plt.show()
        """;

    public string Sheets => $"""
        =IMPORTDATA("{CsvUrl}")
        """;

    public string Curl => $"""
        curl {JsonUrl}
        """;
}

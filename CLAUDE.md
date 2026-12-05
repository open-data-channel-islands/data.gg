# data.gg

Guernsey open data as charts, facts and a JSON/CSV API. ASP.NET Core Razor Pages, solution in `src/DataGg.sln`.

## Rules

- Never print or commit `appsettings*.json` or the connection string. Never commit `.claude/` or `drafts/`.
- Downloading files (PDFs, spreadsheets) and writing to the database need the owner's go-ahead first. Subagents asked to "only read" will still save PDFs to the session cache when they fetch them, so say so afterwards.
- No tide data. The publishers are strict about licences.
- Commit and push only when asked. The owner switches branches themselves, so check `git status -sb` first. `master` and `develop` are kept level: after a commit on one, `git fetch . master:develop` (or the reverse), then push both when asked.
- Only publish figures read from a named source. A gap stays a gap (`null`, or the row left out) with a note saying why. Never estimate, and never read values off a chart that has no labels.

## Where the data is

- `src/DataGg.Database/Data/index.json` lists every topic and dataset: file, source link, unit, notes, `Updated`, `DataTo`, and `Stale` (non-null means archived and shown under "Archive").
- `src/DataGg.Database/Data/<topic>/<name>.json` holds the rows. The `Source` in the index is where each one came from, so start there when refreshing.

## Refreshing a dataset that already exists

1. Open its `Source` from `index.json` and find the latest release.
2. Add or correct rows in its JSON file, keeping the existing column names exactly.
3. In `index.json` set `Updated` to now and `DataTo` to the last period covered, and fix `Notes` if the method changed.
4. If the publisher has stopped the series, set `Stale` rather than deleting it.
5. Build, run the tests, and look at the topic's chart page.

Where the main releases are published:

| Data | Page |
|---|---|
| Population, employment, unemployment, earnings, births and deaths | https://gov.gg/population (quarterly bulletin and its supplementary spreadsheet) |
| Inflation | https://www.gov.gg/rpi |
| House prices, rents, housing stock, homes created | https://gov.gg/property |
| Homes with planning permission | https://gov.gg/amr (quarterly monitoring reports) |
| Visitors, occupancy, accommodation | https://gov.gg/travel_and_visitor (supplementary workbook) |
| Hospital waiting times and attendances | https://gov.gg/secondaryhealthcare (yearly; the August 2026 report said its format is ending) |
| Causes of death, life expectancy | https://gov.gg/publichealthinfo |
| Tax income | https://www.gov.gg/accounts and https://www.gov.gg/budget |
| Benefits and the insurance fund | Social Security fund accounts and the yearly contribution rates policy letter |
| Many yearly series in one place | https://gov.gg/ff (Guernsey Facts and Figures and its supplementary data) |
| Elections | https://election2025.gg/ |
| GCSE results | gov.gg Level 2 results page, each August |
| Banks and funds | GFSC quarterly statistics |

Known gaps worth filling when a source turns up: tax income breakdown for 2024; benefit claimants for 2013, 2014 and after 2021; fund counts from mid-2017 to early 2025; 2020 election votes and pre-2025 turnout are from Wikipedia and should be checked against the official declarations.

Looked for and not found as an official series (do not add from news reports): social housing waiting list, planning applications decided, outpatient waiting lists, waiting lists by specialty. States income against spending was left out because the accounts changed basis several times.

## Adding a new dataset

Every dataset touches the same places. Copy `education/gcse_attainment` as the pattern.

1. Data file in `src/DataGg.Database/Data/<topic>/`.
2. Entry in `index.json` (inside the topic's `DataSets`, or a new topic block with an `Image` icon class that exists in the CSS).
3. Row class in `src/DataGg.Core/Guernsey/<Topic>/` with `[JsonPropertyName]` matching the column names.
4. Property in `src/DataGg.Core/Types/DataCache.cs`.
5. `Get…` method and its line in the cache initialiser in `src/DataGg.Database/GuernseyDb.cs`.
6. Route in `src/DataGg.Web/Controllers/DataController.cs`.
7. Test in `src/DataGg.Test/GuernseyDbTest.cs`.
8. Chart in `src/DataGg.Web/Charts/ChartCatalog.More.cs` (register it in `MoreBuilders`), and a section in `ChartPages.cs`. A new topic needs its own page entry there.
9. Optionally a line in `Charts/Facts.cs`. Facts only work on charts with dates on the x axis.

Before adding, check the topic's existing files: several series (unemployment, births and deaths) already live inside broader datasets.

## Building and checking

- The running site locks the DLLs. Stop the preview, then `powershell -NoProfile -Command "Get-Process DataGg.Web -ErrorAction SilentlyContinue | Stop-Process -Force"`, then from `src`: `dotnet build DataGg.sln --nologo -v q` and `dotnet test DataGg.Test --no-build --nologo -v q`.
- Preview config is `datagg-web` on port 5000. Changes to `.cshtml`, CSS and JS need no rebuild, but the browser pane caches static files, so refetch them with `cache: 'reload'`.
- Most source files and `index.json` use CRLF line endings (`grep` and `cat -A` in Git Bash hide this). When editing with perl, convert to LF, edit, convert back. New data files can be LF.

## Other parts

- News: markdown files in `src/DataGg.Web/News/` with `title`, `date` and `summary` front matter; the file name is the address. Needs a deploy.
- 3D map: `tools/map/README.md` explains how the terrain and road files are rebuilt.

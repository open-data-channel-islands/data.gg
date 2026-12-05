# Map data for the 3D map

`convert.cs` turns three downloads into the small files in `src/DataGg.Web/wwwroot/meshes/bailiwick/`
that the Maps page loads: a grid of heights and parishes and a file of lines for each piece of the map
(Guernsey with Herm and Sark, and Alderney), and `map.json` to say where they go.

1. `tile.tif`: the Copernicus GLO-30 elevation tile for 49°N 3°W.
   `https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_N49_00_W003_00_DEM/Copernicus_DSM_COG_10_N49_00_W003_00_DEM.tif`
2. `roads.json`: roads, runways and taxiways from OpenStreetMap, through the Overpass API
   (`https://overpass-api.de/api/interpreter`):

   ```
   [out:json][timeout:120];
   (way["highway"~"^(motorway|trunk|primary|secondary|tertiary|unclassified|residential|living_street|pedestrian|primary_link|secondary_link|tertiary_link)$"](49.39,-2.71,49.74,-2.14);
    way["aeroway"~"^(runway|taxiway)$"](49.39,-2.71,49.74,-2.14););
   out tags geom;
   ```
3. `parishes.json`: the ten parish boundaries, also from Overpass:

   ```
   [out:json][timeout:120];
   relation["boundary"="administrative"]["admin_level"="8"](49.39,-2.71,49.53,-2.40);
   out geom;
   ```

Then, with the .NET SDK:

```
dotnet run convert.cs -- tile.tif roads.json parishes.json ../../src/DataGg.Web/wwwroot/meshes/bailiwick
```

The place names on the map are a short list in `src/DataGg.Web/wwwroot/js/island.js`, with positions taken
from OpenStreetMap.

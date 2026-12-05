# Map data for the 3D island

`convert.cs` turns two downloads into the three small files in `src/DataGg.Web/wwwroot/meshes/bailiwick/`
that the Maps page loads.

1. The Copernicus GLO-30 elevation tile for 49°N 3°W:
   `https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_N49_00_W003_00_DEM/Copernicus_DSM_COG_10_N49_00_W003_00_DEM.tif`
2. The roads from OpenStreetMap, through the Overpass API (`https://overpass-api.de/api/interpreter`):

   ```
   [out:json][timeout:90];
   (way["highway"~"^(motorway|trunk|primary|secondary|tertiary|unclassified|residential|living_street|service|pedestrian|track|primary_link|secondary_link|tertiary_link)$"](49.395,-2.70,49.52,-2.32);
    way["aeroway"~"^(runway|taxiway)$"](49.395,-2.70,49.52,-2.32););
   out tags geom;
   ```

Then, with the .NET SDK:

```
dotnet run convert.cs -- tile.tif roads.json ../../src/DataGg.Web/wwwroot/meshes/bailiwick
```

Service roads and tracks are downloaded but left out of the map.

// Turns a Copernicus GLO-30 tile and two Overpass replies into the small files the 3D map loads.
// dotnet run convert.cs -- <tile.tif> <roads.json> <parishes.json> <output folder>
// See README.md for where the three downloads come from.
using System.Buffers.Binary;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

// each piece of the map is its own grid of heights, placed where it really is
var regions = new (string Name, double West, double East, double South, double North)[]
{
    ("bailiwick", -2.70, -2.32, 49.395, 49.52), // Guernsey, Herm and Sark
    ("alderney", -2.27, -2.15, 49.695, 49.74)
};

// the scale is the same everywhere so the pieces fit together
const double MetresPerDegreeLat = 110574;
double metresPerDegreeLon = 111320 * Math.Cos(49.458 * Math.PI / 180);

// the names the parishes go by in the population figures
var parishKeys = new Dictionary<string, (string Name, string Key)>
{
    ["Castel"] = ("Castel", "Castel"),
    ["Forest"] = ("Forest", "Forest"),
    ["St Andrew"] = ("St Andrew", "St. Andrew"),
    ["St Martin"] = ("St Martin", "St. Martin"),
    ["St Peter Port"] = ("St Peter Port", "St. Peter Port"),
    ["St. Pierre du Bois"] = ("St Pierre du Bois", "St. Pierre Du Bois"),
    ["St Sampson"] = ("St Sampson", "St. Sampson"),
    ["St Saviour"] = ("St Saviour", "St. Saviour"),
    ["Torteval"] = ("Torteval", "Torteval"),
    ["Vale"] = ("Vale", "Vale")
};

var tif = File.ReadAllBytes(args[0]);
var outDir = args[3];
Directory.CreateDirectory(outDir);

// ---------- read the TIFF ----------
if (tif[0] != 'I' || tif[1] != 'I' || BitConverter.ToUInt16(tif, 2) != 42) throw new Exception("not a little-endian classic TIFF");
int ifd = (int)BitConverter.ToUInt32(tif, 4);
int entries = BitConverter.ToUInt16(tif, ifd);
var tags = new Dictionary<int, double[]>();
for (int i = 0; i < entries; i++)
{
    int at = ifd + 2 + i * 12;
    int tag = BitConverter.ToUInt16(tif, at), type = BitConverter.ToUInt16(tif, at + 2);
    int count = (int)BitConverter.ToUInt32(tif, at + 4);
    int size = type switch { 1 => 1, 3 => 2, 4 => 4, 12 => 8, _ => 0 };
    if (size == 0) continue;
    int data = size * count <= 4 ? at + 8 : (int)BitConverter.ToUInt32(tif, at + 8);
    var values = new double[count];
    for (int k = 0; k < count; k++)
        values[k] = type switch
        {
            1 => tif[data + k],
            3 => BitConverter.ToUInt16(tif, data + k * 2),
            4 => BitConverter.ToUInt32(tif, data + k * 4),
            _ => BitConverter.ToDouble(tif, data + k * 8)
        };
    tags[tag] = values;
}
int width = (int)tags[256][0], compression = (int)tags[259][0];
int predictor = tags.TryGetValue(317, out var p) ? (int)p[0] : 1;
int tileW = (int)tags[322][0], tileH = (int)tags[323][0];
var offsets = tags[324]; var counts = tags[325];
var scale = tags[33550]; var tie = tags[33922];
if (compression != 8 && compression != 32946) throw new Exception("only deflate is handled");
if (predictor != 3 && predictor != 1) throw new Exception("only the floating point predictor is handled");
double lon0 = tie[3] - tie[0] * scale[0], lat0 = tie[4] + tie[1] * scale[1]; // the outer corner of pixel (0,0)
int across = (width + tileW - 1) / tileW;
var tiles = new Dictionary<int, byte[]>();

byte[] Tile(int index)
{
    if (tiles.TryGetValue(index, out var done)) return done;
    using var inflate = new ZLibStream(new MemoryStream(tif, (int)offsets[index], (int)counts[index]), CompressionMode.Decompress);
    var raw = new byte[tileW * tileH * 4];
    inflate.ReadExactly(raw);
    if (predictor == 3)
        for (int y = 0; y < tileH; y++)
        {
            int line = y * tileW * 4;
            for (int i = 1; i < tileW * 4; i++) raw[line + i] += raw[line + i - 1];
        }
    return tiles[index] = raw;
}

float HeightAt(int col, int row)
{
    var raw = Tile(row / tileH * across + col / tileW);
    int x = col % tileW, line = row % tileH * tileW * 4;
    return predictor == 3
        ? BitConverter.Int32BitsToSingle(raw[line + x] << 24 | raw[line + tileW + x] << 16 | raw[line + 2 * tileW + x] << 8 | raw[line + 3 * tileW + x])
        : BitConverter.ToSingle(raw, line + x * 4);
}

// ---------- the parishes ----------
var parishes = new List<(string Name, string Key, List<(double X1, double Y1, double X2, double Y2)> Edges)>();
using (var doc = JsonDocument.Parse(File.ReadAllBytes(args[2])))
{
    foreach (var relation in doc.RootElement.GetProperty("elements").EnumerateArray().OrderBy(e => e.GetProperty("tags").GetProperty("name").GetString()))
    {
        var name = relation.GetProperty("tags").GetProperty("name").GetString() ?? "";
        if (!parishKeys.TryGetValue(name, out var known)) { Console.WriteLine($"skipped boundary {name}"); continue; }
        var edges = new List<(double, double, double, double)>();
        foreach (var member in relation.GetProperty("members").EnumerateArray())
        {
            if (member.GetProperty("role").GetString() != "outer" || !member.TryGetProperty("geometry", out var geometry)) continue;
            var nodes = geometry.EnumerateArray().Select(n => (X: n.GetProperty("lon").GetDouble(), Y: n.GetProperty("lat").GetDouble())).ToList();
            for (int i = 0; i + 1 < nodes.Count; i++) edges.Add((nodes[i].X, nodes[i].Y, nodes[i + 1].X, nodes[i + 1].Y));
        }
        parishes.Add((known.Name, known.Key, edges));
    }
}
// Herm and Jethou are counted together in the figures but have no parish boundary, so they get a box
parishes.Add(("Herm and Jethou", "Herm and Jethou",
    [(-2.478, 49.445, -2.425, 49.445), (-2.425, 49.445, -2.425, 49.495), (-2.425, 49.495, -2.478, 49.495), (-2.478, 49.495, -2.478, 49.445)]));

// ---------- each region ----------
var mainRoads = new HashSet<string> { "trunk", "primary", "secondary", "primary_link", "secondary_link" };
var minorRoads = new HashSet<string> { "tertiary", "tertiary_link", "unclassified", "residential", "living_street", "pedestrian" };
using var roadDoc = JsonDocument.Parse(File.ReadAllBytes(args[1]));
var metas = new List<string>();

foreach (var region in regions)
{
    int col0 = (int)Math.Round((region.West - lon0) / scale[0]), col1 = (int)Math.Round((region.East - lon0) / scale[0]);
    int row0 = (int)Math.Round((lat0 - region.North) / scale[1]), row1 = (int)Math.Round((lat0 - region.South) / scale[1]);
    int w = col1 - col0, h = row1 - row0;
    // the heights are at pixel centres
    double west = lon0 + (col0 + 0.5) * scale[0], east = lon0 + (col1 - 0.5) * scale[0];
    double north = lat0 - (row0 + 0.5) * scale[1], south = lat0 - (row1 - 0.5) * scale[1];

    var heights = new float[w * h];
    for (int y = 0; y < h; y++)
    for (int x = 0; x < w; x++)
        heights[y * w + x] = HeightAt(col0 + x, row0 + y);

    // which parish each square is in: along each row, a point is inside a boundary it has crossed an odd number of times
    var parishOf = new byte[w * h];
    // Herm and Jethou go first: on the map they sit inside the St Peter Port boundary, but the figures count them apart
    foreach (int index in Enumerable.Range(0, parishes.Count).OrderByDescending(i => i == parishes.Count - 1))
    for (int y = 0; y < h; y++)
    {
        double lat = north - y * (north - south) / (h - 1);
        var crossings = new List<double>();
        foreach (var (x1, y1, x2, y2) in parishes[index].Edges)
            if (y1 <= lat != y2 <= lat)
                crossings.Add((x1 + (lat - y1) / (y2 - y1) * (x2 - x1) - west) / (east - west) * (w - 1));
        crossings.Sort();
        for (int i = 0; i + 1 < crossings.Count; i += 2)
            for (int x = Math.Max(0, (int)Math.Ceiling(crossings[i])); x <= Math.Min(w - 1, (int)Math.Floor(crossings[i + 1])); x++)
                if (parishOf[y * w + x] == 0) parishOf[y * w + x] = (byte)(index + 1);
    }

    // red and green together are decimetres above -100 m; blue is the parish, or 0 for none
    var pixels = new byte[h * (1 + w * 3)];
    for (int y = 0; y < h; y++)
    for (int x = 0; x < w; x++)
    {
        int v = Math.Clamp((int)Math.Round(heights[y * w + x] * 10) + 1000, 0, 65535);
        int at = y * (1 + w * 3) + 1 + x * 3;
        pixels[at] = (byte)(v >> 8); pixels[at + 1] = (byte)(v & 255); pixels[at + 2] = parishOf[y * w + x];
    }
    using (var png = File.Create(Path.Combine(outDir, region.Name + "-height.png")))
    {
        png.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        var head = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(head, w); BinaryPrimitives.WriteInt32BigEndian(head.AsSpan(4), h);
        head[8] = 8; head[9] = 2;
        Chunk(png, "IHDR", head);
        var packed = new MemoryStream();
        using (var z = new ZLibStream(packed, CompressionLevel.SmallestSize, true)) z.Write(pixels);
        Chunk(png, "IDAT", packed.ToArray());
        Chunk(png, "IEND", []);
    }

    // the lines: 0 main road, 1 smaller road, 2 runway, 3 taxiway, 4 parish boundary
    using var lines = new BinaryWriter(File.Create(Path.Combine(outDir, region.Name + "-roads.bin")));
    int written = 0, points = 0;

    void Line(int type, IEnumerable<(double X, double Y)> nodes, double tolerance)
    {
        var run = new List<(double X, double Y)>();
        void Flush()
        {
            if (run.Count >= 2)
            {
                var keep = Simplify(run, tolerance);
                lines.Write((ushort)type); lines.Write((ushort)keep.Count);
                foreach (var (x, y) in keep)
                {
                    lines.Write((ushort)Math.Round((x - west) / (east - west) * 65535));
                    lines.Write((ushort)Math.Round((north - y) / (north - south) * 65535));
                }
                written++; points += keep.Count;
            }
            run.Clear();
        }
        foreach (var node in nodes)
        {
            if (node.X < west || node.X > east || node.Y < south || node.Y > north) { Flush(); continue; }
            run.Add(node);
        }
        Flush();
    }

    foreach (var way in roadDoc.RootElement.GetProperty("elements").EnumerateArray())
    {
        if (way.GetProperty("type").GetString() != "way" || !way.TryGetProperty("geometry", out var geometry)) continue;
        var wayTags = way.GetProperty("tags");
        var kind = wayTags.TryGetProperty("highway", out var road) ? road.GetString() ?? "" : "";
        var air = wayTags.TryGetProperty("aeroway", out var field) ? field.GetString() : null;
        int type = air == "runway" ? 2 : air == "taxiway" ? 3 : mainRoads.Contains(kind) ? 0 : minorRoads.Contains(kind) ? 1 : -1;
        if (type < 0) continue;
        Line(type, geometry.EnumerateArray().Select(n => (n.GetProperty("lon").GetDouble(), n.GetProperty("lat").GetDouble())), 2.5);
    }
    foreach (var parish in parishes.SkipLast(1)) // not the box round Herm
    {
        // the edges come in runs, one for each way of the boundary
        var run = new List<(double, double)>();
        foreach (var (x1, y1, x2, y2) in parish.Edges)
        {
            if (run.Count > 0 && run[^1] != (x1, y1)) { Line(4, run, 4); run = []; }
            if (run.Count == 0) run.Add((x1, y1));
            run.Add((x2, y2));
        }
        Line(4, run, 4);
    }

    Console.WriteLine($"{region.Name}: {w}x{h}, highest {heights.Max():0.0} m, land {heights.Count(v => v > 0)}, in a parish {parishOf.Count(v => v > 0)}, {written} lines, {points} points");
    metas.Add($"{{\"name\":\"{region.Name}\",\"width\":{w},\"height\":{h},\"west\":{west:0.000000},\"east\":{east:0.000000},\"south\":{south:0.000000},\"north\":{north:0.000000}}}");
}

File.WriteAllText(Path.Combine(outDir, "map.json"),
    $"{{\"heightOffset\":-100,\"heightStep\":0.1,\"metresPerDegreeLon\":{metresPerDegreeLon:0.0},\"metresPerDegreeLat\":{MetresPerDegreeLat:0.0}," +
    $"\"parishes\":[{string.Join(",", parishes.Select(x => $"{{\"name\":\"{x.Name}\",\"key\":\"{x.Key}\"}}"))}]," +
    $"\"regions\":[{string.Join(",", metas)}]}}");

List<(double X, double Y)> Simplify(List<(double X, double Y)> line, double tolerance)
{
    double mx = metresPerDegreeLon, my = MetresPerDegreeLat;
    var keep = new bool[line.Count];
    keep[0] = keep[^1] = true;
    var stack = new Stack<(int, int)>();
    stack.Push((0, line.Count - 1));
    while (stack.Count > 0)
    {
        var (a, b) = stack.Pop();
        double ax = line[a].X * mx, ay = line[a].Y * my, bx = line[b].X * mx, by = line[b].Y * my;
        double dx = bx - ax, dy = by - ay, length = Math.Sqrt(dx * dx + dy * dy), worst = 0;
        int at = -1;
        for (int i = a + 1; i < b; i++)
        {
            double px = line[i].X * mx - ax, py = line[i].Y * my - ay;
            double d = length == 0 ? Math.Sqrt(px * px + py * py) : Math.Abs(px * dy - py * dx) / length;
            if (d > worst) { worst = d; at = i; }
        }
        if (worst > tolerance) { keep[at] = true; stack.Push((a, at)); stack.Push((at, b)); }
    }
    return line.Where((_, i) => keep[i]).ToList();
}

static void Chunk(Stream stream, string name, byte[] data)
{
    var length = new byte[4];
    BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
    stream.Write(length);
    var body = Encoding.ASCII.GetBytes(name).Concat(data).ToArray();
    stream.Write(body);
    uint crc = 0xFFFFFFFF;
    foreach (var b in body)
    {
        crc ^= b;
        for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xEDB88320 ^ (crc >> 1) : crc >> 1;
    }
    var check = new byte[4];
    BinaryPrimitives.WriteUInt32BigEndian(check, ~crc);
    stream.Write(check);
}

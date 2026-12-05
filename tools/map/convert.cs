// Turns a Copernicus GLO-30 tile and an Overpass roads reply into the three small files the 3D map loads.
// dotnet run convert.cs -- <tile.tif> <roads.json> <output folder>
using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

const double West = -2.70, East = -2.32, South = 49.395, North = 49.52;

var tif = File.ReadAllBytes(args[0]);
var outDir = args[2];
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
    int size = type switch { 1 or 2 => 1, 3 => 2, 4 => 4, 12 => 8, 5 => 8, _ => 0 };
    if (size == 0 || type == 2 || type == 5) continue;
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
int width = (int)tags[256][0], height = (int)tags[257][0], compression = (int)tags[259][0];
int predictor = tags.TryGetValue(317, out var p) ? (int)p[0] : 1;
int tileW = (int)tags[322][0], tileH = (int)tags[323][0];
var offsets = tags[324]; var counts = tags[325];
var scale = tags[33550]; var tie = tags[33922];
Console.WriteLine($"tiff {width}x{height} compression {compression} predictor {predictor} tiles {tileW}x{tileH} bits {tags[258][0]} format {(tags.TryGetValue(339, out var f) ? f[0] : 1)}");
Console.WriteLine($"scale {scale[0]} {scale[1]} tie {string.Join(",", tie)}");
if (compression != 8 && compression != 32946) throw new Exception("only deflate is handled");
if (predictor != 3 && predictor != 1) throw new Exception("only the floating point predictor is handled");

// the tie point is the outer corner of pixel (0,0)
double lon0 = tie[3] - tie[0] * scale[0], lat0 = tie[4] + tie[1] * scale[1];
int col0 = (int)Math.Round((West - lon0) / scale[0]), col1 = (int)Math.Round((East - lon0) / scale[0]);
int row0 = (int)Math.Round((lat0 - North) / scale[1]), row1 = (int)Math.Round((lat0 - South) / scale[1]);
int w = col1 - col0, h = row1 - row0;
// the heights are at pixel centres
double west = lon0 + (col0 + 0.5) * scale[0], east = lon0 + (col1 - 0.5) * scale[0];
double north = lat0 - (row0 + 0.5) * scale[1], south = lat0 - (row1 - 0.5) * scale[1];
Console.WriteLine($"crop {w}x{h} cols {col0}-{col1} rows {row0}-{row1}");

var heights = new float[w * h];
int across = (width + tileW - 1) / tileW;
for (int ty = row0 / tileH; ty <= (row1 - 1) / tileH; ty++)
for (int tx = col0 / tileW; tx <= (col1 - 1) / tileW; tx++)
{
    int index = ty * across + tx;
    using var inflate = new ZLibStream(new MemoryStream(tif, (int)offsets[index], (int)counts[index]), CompressionMode.Decompress);
    var raw = new byte[tileW * tileH * 4];
    inflate.ReadExactly(raw);
    for (int y = 0; y < tileH; y++)
    {
        int gy = ty * tileH + y - row0;
        if (gy < 0 || gy >= h) continue;
        int line = y * tileW * 4;
        if (predictor == 3)
            for (int i = 1; i < tileW * 4; i++) raw[line + i] += raw[line + i - 1];
        for (int x = 0; x < tileW; x++)
        {
            int gx = tx * tileW + x - col0;
            if (gx < 0 || gx >= w) continue;
            float value = predictor == 3
                ? BitConverter.Int32BitsToSingle(raw[line + x] << 24 | raw[line + tileW + x] << 16 | raw[line + 2 * tileW + x] << 8 | raw[line + 3 * tileW + x])
                : BitConverter.ToSingle(raw, line + x * 4);
            heights[gy * w + gx] = value;
        }
    }
}
Console.WriteLine($"heights min {heights.Min():0.0} max {heights.Max():0.0} zero {heights.Count(v => v == 0)} below {heights.Count(v => v < 0)} to1m {heights.Count(v => v > 0 && v < 1)} land {heights.Count(v => v >= 1)}");

// ---------- the heights as a PNG: red and green together are decimetres above -100 m ----------
var pixels = new byte[h * (1 + w * 3)];
for (int y = 0; y < h; y++)
for (int x = 0; x < w; x++)
{
    int v = Math.Clamp((int)Math.Round(heights[y * w + x] * 10) + 1000, 0, 65535);
    int at = y * (1 + w * 3) + 1 + x * 3;
    pixels[at] = (byte)(v >> 8); pixels[at + 1] = (byte)(v & 255);
}
using (var png = File.Create(Path.Combine(outDir, "bailiwick-height.png")))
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

// ---------- roads ----------
var mainRoads = new HashSet<string> { "trunk", "primary", "secondary", "primary_link", "secondary_link" };
var minorRoads = new HashSet<string> { "tertiary", "tertiary_link", "unclassified", "residential", "living_street", "pedestrian" };
using var doc = JsonDocument.Parse(File.ReadAllBytes(args[1]));
using var roads = new BinaryWriter(File.Create(Path.Combine(outDir, "bailiwick-roads.bin")));
int lines = 0, points = 0, before = 0;
double mx = 111320 * Math.Cos((South + North) / 2 * Math.PI / 180), my = 110574;
foreach (var way in doc.RootElement.GetProperty("elements").EnumerateArray())
{
    var wayTags = way.GetProperty("tags");
    var kind = wayTags.TryGetProperty("highway", out var road) ? road.GetString() ?? "" : "";
    var air = wayTags.TryGetProperty("aeroway", out var field) ? field.GetString() : null;
    // 0 main road, 1 smaller road, 2 runway, 3 taxiway
    int type = air == "runway" ? 2 : air == "taxiway" ? 3 : mainRoads.Contains(kind) ? 0 : minorRoads.Contains(kind) ? 1 : -1;
    if (type < 0) continue;

    var run = new List<(double X, double Y)>();
    foreach (var node in way.GetProperty("geometry").EnumerateArray())
    {
        double lon = node.GetProperty("lon").GetDouble(), lat = node.GetProperty("lat").GetDouble();
        if (lon < west || lon > east || lat < south || lat > north) { Flush(); continue; }
        run.Add((lon, lat));
    }
    Flush();

    void Flush()
    {
        if (run.Count >= 2)
        {
            before += run.Count;
            var keep = Simplify(run, 2.5);
            roads.Write((ushort)type); roads.Write((ushort)keep.Count);
            foreach (var (x, y) in keep)
            {
                roads.Write((ushort)Math.Round((x - west) / (east - west) * 65535));
                roads.Write((ushort)Math.Round((north - y) / (north - south) * 65535));
            }
            lines++; points += keep.Count;
        }
        run.Clear();
    }
}
Console.WriteLine($"roads {lines} lines, {points} points (from {before})");

List<(double X, double Y)> Simplify(List<(double X, double Y)> line, double tolerance)
{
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

File.WriteAllText(Path.Combine(outDir, "bailiwick.json"), FormattableString.Invariant(
    $"{{\"width\":{w},\"height\":{h},\"west\":{west:0.000000},\"east\":{east:0.000000},\"south\":{south:0.000000},\"north\":{north:0.000000},\"heightOffset\":-100,\"heightStep\":0.1,\"metresPerDegreeLon\":{mx:0.0},\"metresPerDegreeLat\":{my:0.0}}}"));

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

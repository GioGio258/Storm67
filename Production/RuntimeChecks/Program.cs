// Run from the project root: dotnet run -c Release --project Production/RuntimeChecks
// These checks use only the .NET SDK. They are not a substitute for player QA.
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

static partial class Program
{
    const int Infinity = 1 << 27, Width = 305, Height = 239, Area = Width * Height;
    static readonly int[] Directions = { 1, -1, Width, -Width, Width+1, Width-1, 1-Width, -1-Width };

    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    // Mimics short reads on unseekable packaged assets. Position and Length are
    // counters just like Frontline.PackagedMap; only forward reads are possible.
    sealed class Chunked : Stream
    {
        readonly MemoryStream stream;
        public Chunked(byte[] data) => stream = new MemoryStream(data, false);
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => stream.Length;
        public override long Position { get => stream.Position; set => throw new NotSupportedException(); }
        public override int Read(byte[] b, int start, int n) => stream.Read(b, start, Math.Min(997, n));
        public override int Read(Span<byte> destination) => stream.Read(destination[..Math.Min(destination.Length, 997)]);
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long size) => throw new NotSupportedException();
        public override void Write(byte[] data, int start, int length) => throw new NotSupportedException();
        protected override void Dispose(bool disposing) { if (disposing) stream.Dispose(); base.Dispose(disposing); }
    }

    static void Map(string path, int arena, string sha256, int expectedTiles)
    {
        byte[] raw = File.ReadAllBytes(path);
        Require(Convert.ToHexString(SHA256.HashData(raw)).Equals(sha256, StringComparison.OrdinalIgnoreCase),
            $"{path}: expected restored V677 map. Check git lfs pull.");
        foreach (bool vr in new[] { false, true })
        {
            int cursor = 0, pages = 0, tileCount = 0, words = 0, byteCapacity = 0;
            int Int()
            {
                int n = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(cursor));
                cursor += 4;
                return n;
            }
            void Bytes(ReadOnlySpan<byte> data)
            {
                Require(raw.AsSpan(cursor, data.Length).SequenceEqual(data), "V67 content mismatch");
                cursor += data.Length;
            }
            var regions = new List<(int first, int bytes)>();
            void Upload(uint[] data, int count)
            {
                int offset = 0;
                var span = MemoryMarshal.AsBytes(data.AsSpan(0, count));
                foreach (var (first, length) in regions)
                {
                    Require(raw.AsSpan(first, length).SequenceEqual(span.Slice(offset, length)), "face order");
                    offset += length;
                }
                Require(offset == span.Length && offset != 0, "page length");
                regions.Clear();
                words = 0;
                pages++;
                byteCapacity = Math.Max(byteCapacity, data.Length * sizeof(uint));
            }
            using Stream input = vr ? new Chunked(raw) : File.OpenRead(path);
            using var reader = new SectorReader67(input, vr, Upload);
            const int side = 1089, cells = side * side;
            reader.Header(arena, side);
            cursor = 12;
            var heights = new short[cells];
            reader.Heights(heights);
            var ropes=arena==0&&!vr?new IslandSweep(heights):null;
            Bytes(MemoryMarshal.AsBytes(heights.AsSpan()));
            Bytes(reader.Block(cells * 3));
            Bytes(reader.Block(cells));
            Bytes(reader.Block(1280 * 1024));
            foreach (int columns in new[] { 2, 2, 3, 6, 6, 6, 4 })
            {
                var group = reader.Group(columns);
                Require(Int() == group.Length, "group length");
                if (columns == 3) Require(group.Length == 0, "numbered outposts were retired");
                foreach (float[] row in group) Bytes(MemoryMarshal.AsBytes(row.AsSpan()));
            }
            var atlas = reader.Atlas();
            Require(Int() == atlas.Length, "atlas length");
            Bytes(atlas);
            long oldStaging = ((raw.Length - cursor) / 4L + 1) * 4;
            long faceBytes = 0, contacts = 0;
            while (reader.ReadTile(out var tile))
            {
                Require(Int() == tile.type, "tile type");
                Require(Int() == BitConverter.SingleToInt32Bits(tile.x) && Int() == BitConverter.SingleToInt32Bits(tile.y)
                    && Int() == BitConverter.SingleToInt32Bits(tile.z) && Int() == BitConverter.SingleToInt32Bits(tile.scale), "tile pose");
                Require(Int() == tile.full && Int() == tile.mid && Int() == tile.far
                    && Int() == tile.solid && Int() == tile.runs, "tile header");
                Require(words == tile.first, "incorrect tile offset within page");
                int size = 8 * (tile.full + tile.mid + tile.far);
                regions.Add((cursor, size));
                words += size / 4;
                cursor += size;
                faceBytes += size;
                contacts += tile.solid;
                if (tile.solid > 0)
                {
                    var contactData = reader.Contacts(tile.solid);
                    ropes?.Observe(tile,contactData);
                    Bytes(contactData.AsSpan(0, tile.solid * 8));
                    for (int k = 3; k < tile.solid * 8; k += 8)
                        Require(contactData[k] < 6, "unexpected collision direction");
                }
                if(tile.runs>0){
                    var data=reader.Runs(tile.runs);Bytes(data);
                    int end=0;
                    for(int i=0;i<data.Length;i+=6){
                        int n=VoxelSupport67.Index(data[i],data[i+1],data[i+2]);
                        Require(end<=n,"V67 run stream is not sorted for cold access");end=n+data[i+3];
                    }
                }
                tileCount++;
            }
            Require(Int() == -1, "map terminator");
            var shoulders = reader.Finish();
            ropes?.CheckRoutes();
            Require(Int() == shoulders.Length, "shoulder data length");
            Bytes(shoulders);
            Require(cursor == raw.Length && input.Position == input.Length, "unread map data");
            Require(tileCount == expectedTiles && words == 0 && regions.Count == 0, "map tile count or last page");
            Require(byteCapacity == (vr ? 4 : 8) * 1024 * 1024 && pages > 1, "page capacity");
            Console.WriteLine($"PASS {Path.GetFileName(path)} {(vr ? "short-read VR" : "desktop")} tiles={tileCount} " +
                $"pages={pages} stagingBytes={(vr ? 4194304 : oldStaging)}->{byteCapacity} " +
                $"faceBytes={faceBytes} contacts={contacts}");
        }
    }

    static void CorruptInput()
    {
        static void Reject(byte[] bytes, Action<SectorReader67> read)
        {
            using var reader = new SectorReader67(new Chunked(bytes), false, (_, _) => { });
            try { read(reader); }
            catch (Exception e) when (e is EndOfStreamException || e is InvalidDataException) { return; }
            throw new InvalidOperationException("invalid map accepted");
        }
        Reject(Encoding.ASCII.GetBytes("version https://git-lfs.github.com/spec/v1"), r => r.Header(0, 1089));
        Reject(new byte[12], r => r.Header(0, 1089));
        Reject(new byte[3], r => r.Block(4));
        Reject(BitConverter.GetBytes(int.MaxValue), r => r.Group(6));
        Reject(BitConverter.GetBytes(-3), r => r.ReadTile(out _));
        Reject(new byte[] { 5, 2, 61, 5, 1, 0 }, r => r.Runs(1));
        var tooMany = new byte[4097 * 6];
        for (int i = 3; i < tooMany.Length; i += 6) tooMany[i] = 64;
        Reject(tooMany, r => r.Runs(4097));
        Reject(new byte[] { 0, 1 }, r => r.Finish());
        Reject(BitConverter.GetBytes(-1), r => r.Atlas());
        using var empty = new SectorReader67(new Chunked(Array.Empty<byte>()), true, (_, _) => { });
        Require(empty.Finish() == null, "optional shoulder data");
        Console.WriteLine("PASS map error paths: 9 malformed fixtures + legacy tail");
    }

    static void PageBoundaries()
    {
        // Tiny page prefix, a tile one face larger than the normal VR page,
        // then an exactly full page followed by one last face.
        int regular = (4 * 1024 * 1024) / 8;
        int[] lengths = { 1, regular + 1, regular, 1, 1 };
        using var input = new MemoryStream();
        using var writer = new BinaryWriter(input, Encoding.UTF8, true);
        for (int i = 0; i < lengths.Length; i++)
        {
            writer.Write(0);
            writer.Write(0f); writer.Write(0f); writer.Write(0f); writer.Write(1f);
            writer.Write(lengths[i] - 1); writer.Write(1); writer.Write(0);
            writer.Write(0); writer.Write(0);
            writer.Write((uint)(100 + i));
            writer.Write(new byte[8 * lengths[i] - 8]);
            writer.Write((uint)(200 + i));
        }
        writer.Write(-1);
        writer.Flush();
        input.Position = 0;
        int page = 0;
        int[] starts = { 0, 1, 2, 4 }, ends = { 0, 1, 3, 4 };
        using var reader = new SectorReader67(input, true, (words, length) =>
        {
            int a = starts[page], b = ends[page];
            Require(words[0] == 100 + a && words[length-1] == 200 + b, "lost tile at page boundary");
            Require(length == 2 * lengths[a..(b+1)].Sum(), "wrong page size");
            page++;
        });
        for (int i = 0; i < lengths.Length; i++)
        {
            Require(reader.ReadTile(out var tile), "missing tile");
            Require(tile.first == (i == 3 ? 2 * regular : 0), "tile split between pages");
        }
        Require(!reader.ReadTile(out _) && reader.Finish() == null && page == 4, "missing final flush");
        Console.WriteLine("PASS oversized tile, exact fit, carry-over and final page flush");
    }

    static void Paths()
    {
        int[] next = new int[Area + 1], previous = new int[Area];
        var queue = new CostBuckets67(next, previous, Infinity);
        int[] field = new int[Area], reference = new int[Area];
        byte[] cost = new byte[Area], links = new byte[Area];
        int[] seeds = new int[24], price = new int[24];
        var oracle = new PriorityQueue<int, int>();
        var rng = new Random(67);
        for (int pass = 0; pass < 64; pass++)
        {
            // A* leaves stale heap entries; no stale indexes may survive a flood.
            Array.Fill(next, -1);
            Require(previous.All(x => x == 0), "incomplete A* scratch cleanup");
            Array.Fill(field, Infinity);
            Array.Fill(reference, Infinity);
            for (int k = 0; k < Area; k++)
            {
                int x = k % Width, y = k / Width;
                cost[k] = x == 0 || y == 0 || x == Width-1 || y == Height-1 || rng.Next(10) < pass % 5 ?
                    (byte)0 : (byte)(rng.Next(5) switch { 0 => 8, 1 => 9, 2 => 10, 3 => 13, _ => 56 });
                links[k] = (byte)(pass % 3 == 0 ? 255 : rng.Next(256));
            }
            for (int s = 0; s < seeds.Length; s++)
            {
                int cell = seeds[s] = rng.Next(1, Width-1) + rng.Next(1, Height-1) * Width;
                price[s] = rng.Next(180) + (pass == 1 ? 17000 : 0);
                cost[cell] = 10;
            }
            // Include duplicate seeds, repeated decrease-key and ties.
            seeds[1] = seeds[2] = seeds[0];
            price[1] = price[2] = Math.Max(0, price[0] - 3);
            for (int s = 0; s < seeds.Length; s++)
            {
                int k = seeds[s], score = price[s];
                queue.Lower(k, score, field);
                if (score >= reference[k]) continue;
                reference[k] = score;
                oracle.Enqueue(k, score);
            }
            while (queue.TryTake(out int cell))
            {
                for (int i = 0; i < 8; i++)
                {
                    int k = cell + Directions[i];
                    if (cost[k] == 0 || (links[cell] & (1 << i)) == 0) continue;
                    if (i >= 4 && (cost[cell + (i % 2 == 0 ? 1 : -1)] == 0 || cost[cell + (i < 6 ? Width : -Width)] == 0)) continue;
                    int candidate = field[cell] + cost[k] * (i < 4 ? 10 : 14) / 10;
                    if (candidate < field[k]) queue.Lower(k, candidate, field);
                }
            }
            while (oracle.TryDequeue(out int cell, out int score))
            {
                if (reference[cell] != score) continue;
                for (int i = 0; i < 8; i++)
                {
                    int k = cell + Directions[i];
                    if (cost[k] == 0 || (links[cell] & (1 << i)) == 0) continue;
                    if (i >= 4 && (cost[cell + (i % 2 == 0 ? 1 : -1)] == 0 || cost[cell + (i < 6 ? Width : -Width)] == 0)) continue;
                    int candidate = score + cost[k] * (i < 4 ? 10 : 14) / 10;
                    if (candidate >= reference[k]) continue;
                    reference[k] = candidate;
                    oracle.Enqueue(k, candidate);
                }
            }
            Require(field.SequenceEqual(reference), $"incorrect navigation field {pass}");
        }
        Require(previous.All(x => x == 0), "heap cleanup on final pass");
        Console.WriteLine($"PASS reverse fields: 64 seeded grids x {Area} cells, all costs equal to priority queue oracle");
    }

    static void Glyphs()
    {
        var set = new FrameGlyphs67();
        string[] words = { "蓝方  120", "蓝方  120", "红方  001", "预判落点  ·  左键", "处理成功" };
        foreach (string word in words) set.Add(word);
        string request = set.Request();
        Require(request == new string(string.Concat(words).Distinct().ToArray()), "duplicate glyph");
        int symbols = string.Concat(words).Length;
        set.Clear();
        foreach (string word in words) set.Add(word);
        Require(ReferenceEquals(request, set.Request()), "request rebuilt without change");
        set.Clear();
        foreach (string word in words.Reverse()) set.Add(word);
        Require(set.Request() == new string(string.Concat(words.Reverse()).Distinct().ToArray()), "stale glyph order");
        set.Clear();
        string many = new string(Enumerable.Range(0x4e00, 512).Select(i => (char)i).ToArray());
        set.Add(many);
        foreach (char c in many) Require(set.Character(set.Index(c)) == c, "glyph slot mismatch");
        Require(set.Request() == many, "request after dynamic growth");
        set.Clear();
        Require(set.Request() == "", "stale glyph survived clear");
        Console.WriteLine($"PASS HUD frame: {symbols} glyph occurrences -> {request.Length} distinct; reordered and resized sets");
    }

    static int Main(string[] args)
    {
        string folder = args.Length > 0 ? args[0] : Path.Combine("Assets", "StreamingAssets");
        Transit();
        CablePaths();
        FrontRecovery();
#if !MAP_CHECKS
        Glyphs();
        SquadControl();
        CrowdNeighbors();
        KitAndWeather();
        KillConfirmations();
        PresentationTuning();
        ReloadMotion();
        AudioDesign(args.Length>1?args[1]:Path.Combine("Assets","Resources","Tide","Foley67.bytes"));
#endif
        WestShore(Path.Combine(folder,"Wake.v67"));
        CrossTileSupport();
        RoadsideCrushing();
        DistrictRefits(Path.Combine(folder,"Wake.v67"),0);
        DistrictRefits(Path.Combine(folder,"Strip.v67"),1);
        WakeArchitecture(Path.Combine(folder,"Wake.v67"),Path.Combine("Assets","Resources","Tide","Routes.json"));
        CorruptInput();
        PageBoundaries();
        Paths();
        Map(Path.Combine(folder, "Wake.v67"), 0, "5e0ec6cd3e6a943f902c28770aa5f2e421629106d447fd778970cbc954dece9b", 813);
        Map(Path.Combine(folder, "Strip.v67"), 1, "4d6f2a8ddf3d1db025cc05cd898a98e166c5554b74ab67dda47ceb66f77f5380", 2317);
        return 0;
    }
}

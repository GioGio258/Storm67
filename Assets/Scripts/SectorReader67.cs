using System;
using System.IO;

// V67 is also streamed from a non-seekable ZIP entry on Android. Never assume
// one Read fills a buffer, and never split a facade (including its LODs) across pages.
internal sealed class SectorReader67 : BinaryReader
{
    internal const int Cells = 64 * 64 * 64;
    const int MaxFaces = 6 * Cells;
    const int MaxGroup = 1 << 20;
    readonly int pageWords;
    readonly Action<uint[], int> upload;
    readonly byte[] transfer = new byte[64 * 1024];
    byte[] contacts = Array.Empty<byte>();
    uint[] page;
    int cursor;

    internal struct Tile
    {
        internal int type, full, mid, far, solid, runs, first;
        internal float x, y, z, scale;
    }

    internal SectorReader67(Stream input, bool vr, Action<uint[], int> upload) : base(input)
    {
        this.upload = upload;
        pageWords = vr ? 1 << 20 : 2 << 20;
    }

    internal void Header(int arena, int terrainSize)
    {
        uint magic = ReadUInt32();
        if (magic == 0x73726576u) // "vers" at the beginning of a Git LFS pointer.
            throw new InvalidDataException("Git LFS");
        if (magic != 0x37373656u || ReadInt32() != arena || ReadInt32() != terrainSize)
            throw new InvalidDataException("Sector version");
    }

    int Count(int max)
    {
        int n = ReadInt32();
        if ((uint)n > (uint)max) throw new InvalidDataException("Invalid sector count");
        return n;
    }

    void Require(int bytes)
    {
        if (bytes < 0 || BaseStream.Length - BaseStream.Position < bytes)
            throw new EndOfStreamException("Truncated sector");
    }

    void Fill(byte[] data, int count)
    {
        for (int offset = 0; offset < count;)
        {
            int n = Read(data, offset, count - offset);
            if (n <= 0) throw new EndOfStreamException("Truncated sector");
            offset += n;
        }
    }

    internal byte[] Block(int count)
    {
        Require(count);
        var data = new byte[count];
        Fill(data, count);
        return data;
    }

    void Copy(Array destination, int offset, int remaining)
    {
        while (remaining > 0)
        {
            int n = Math.Min(remaining, transfer.Length);
            Fill(transfer, n);
            Buffer.BlockCopy(transfer, 0, destination, offset, n);
            offset += n;
            remaining -= n;
        }
    }

    internal void Heights(short[] destination)
    {
        int bytes = checked(destination.Length * sizeof(short));
        Require(bytes);
        Copy(destination, 0, bytes);
    }

    internal float[][] Group(int columns)
    {
        int n = Count(MaxGroup);
        Require(checked(n * columns * sizeof(float)));
        var group = new float[n][];
        for (int i = 0; i < n; i++)
        {
            var row = group[i] = new float[columns];
            for (int k = 0; k < columns; k++) row[k] = ReadSingle();
        }
        return group;
    }

    internal byte[] Atlas() => Block(Count(64 * 1024 * 1024));

    internal bool ReadTile(out Tile tile)
    {
        tile = default;
        int type = ReadInt32();
        if (type == -1) return false;
        if ((uint)type > 2u) throw new InvalidDataException("Sector tile type");
        tile.type = type;
        tile.x = ReadSingle(); tile.y = ReadSingle(); tile.z = ReadSingle();
        tile.scale = ReadSingle();
        if (!(tile.scale > 0) || float.IsInfinity(tile.scale) ||
            float.IsNaN(tile.x + tile.y + tile.z) || float.IsInfinity(tile.x + tile.y + tile.z))
            throw new InvalidDataException("Sector tile transform");
        tile.full = Count(MaxFaces); tile.mid = Count(MaxFaces); tile.far = Count(MaxFaces);
        tile.solid = Count(MaxFaces); tile.runs = Count(Cells);
        int words = (tile.full + tile.mid + tile.far) * 2;
        Require(words * 4 + tile.solid * 8 + tile.runs * 6);
        if (page == null) page = new uint[Math.Max(pageWords, words)];
        if (cursor + words > page.Length)
        {
            FlushFaces();
            if (words > page.Length) page = new uint[words];
        }
        tile.first = cursor;
        Copy(page, cursor * 4, words * 4);
        cursor += words;
        return true;
    }

    // The caller consumes the first count * 8 bytes before asking for the next tile.
    internal byte[] Contacts(int count)
    {
        int size = checked(count * 8);
        if (contacts.Length < size) contacts = new byte[Math.Max(size, contacts.Length * 2)];
        Fill(contacts, size);
        return contacts;
    }

    internal byte[] Runs(int count)
    {
        var data = Block(checked(count * 6));
        int occupied = 0;
        for (int i = 0; i < data.Length; i += 6)
        {
            occupied += data[i + 3];
            if (occupied > Cells || data[i] >= 64 || data[i + 1] >= 64 || data[i + 2] >= 64 ||
                data[i + 3] == 0 || data[i + 2] + data[i + 3] > 64)
                throw new InvalidDataException("Invalid sector run");
        }
        return data;
    }

    void FlushFaces()
    {
        if (cursor != 0) upload(page, cursor);
        cursor = 0;
    }

    internal byte[] Finish()
    {
        byte[] shoulders = null;
        if (BaseStream.Position != BaseStream.Length)
        {
            int size = ReadInt32();
            if (size != 2560 * 2048 / 8 || BaseStream.Length - BaseStream.Position != size)
                throw new InvalidDataException("Shoulder data");
            shoulders = Block(size);
        }
        FlushFaces();
        page = null;
        contacts = null;
        return shoulders;
    }
}

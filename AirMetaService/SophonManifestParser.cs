using System.Buffers.Binary;
using System.Text;

namespace Fluent.RRA.Air.Meta;

internal sealed record ManifestChunk(
    string Name, string DecompressedMd5, long OnFileOffset, long CompressedSize, long DecompressedSize);

internal sealed record ManifestAsset(
    string Name, int AssetType, long AssetSize, string Md5, ManifestChunk[] Chunks);

internal sealed record ParsedManifest(ManifestAsset[] Assets);

internal sealed record ManifestDecodeSummary(
    string Region, string CategoryId, string CategoryName, string ManifestId, string ExpectedMd5, string ActualMd5,
    bool Md5Verified, long DownloadedCompressedBytes, long DeclaredCompressedBytes, int DecompressedBytes,
    long DeclaredUncompressedBytes, int AssetCount, int ChunkCount, long DeclaredAssetBytes,
    long ChunkOnDiskBytes, long ChunkDecompressedBytes, bool CountsMatchMetadata,
    int EmptyNames, int NegativeSizes, string CachePath, string Safety);

/// <summary>
/// Minimal protobuf wire decoder for SophonManifestProto. Keeps no Hutao assembly
/// dependency and treats every length/offset as untrusted input with bounds checks.
/// </summary>
internal static class SophonManifestParser
{
    public static ParsedManifest Parse(ReadOnlySpan<byte> bytes)
    {
        var reader = new ProtoReader(bytes);
        var assets = new List<ManifestAsset>();
        while (!reader.End)
        {
            int tag = reader.ReadVarint32();
            if (tag == 0) throw new InvalidDataException("protobuf 字段号 0 非法");
            int field = tag >> 3, wire = tag & 7;
            if (field == 1 && wire == 2) assets.Add(ParseAsset(reader.ReadBytes()));
            else reader.Skip(wire);
        }
        return new(assets.ToArray());
    }

    private static ManifestAsset ParseAsset(ReadOnlySpan<byte> bytes)
    {
        var reader = new ProtoReader(bytes);
        string name = "", md5 = "";
        long size = 0;
        int type = 0;
        var chunks = new List<ManifestChunk>();
        while (!reader.End)
        {
            int tag = reader.ReadVarint32(); int field = tag >> 3, wire = tag & 7;
            switch (field, wire)
            {
                case (1, 2): name = reader.ReadString(); break;
                case (2, 2): chunks.Add(ParseChunk(reader.ReadBytes())); break;
                case (3, 0): type = (int)reader.ReadVarint64(); break;
                case (4, 0): size = (long)reader.ReadVarint64(); break;
                case (5, 2): md5 = reader.ReadString(); break;
                default: reader.Skip(wire); break;
            }
        }
        return new(name, type, size, md5, chunks.ToArray());
    }

    private static ManifestChunk ParseChunk(ReadOnlySpan<byte> bytes)
    {
        var reader = new ProtoReader(bytes);
        string name = "", md5 = "";
        long offset = 0, compressed = 0, decompressed = 0;
        while (!reader.End)
        {
            int tag = reader.ReadVarint32(); int field = tag >> 3, wire = tag & 7;
            switch (field, wire)
            {
                case (1, 2): name = reader.ReadString(); break;
                case (2, 2): md5 = reader.ReadString(); break;
                case (3, 0): offset = (long)reader.ReadVarint64(); break;
                case (4, 0): compressed = (long)reader.ReadVarint64(); break;
                case (5, 0): decompressed = (long)reader.ReadVarint64(); break;
                default: reader.Skip(wire); break;
            }
        }
        return new(name, md5, offset, compressed, decompressed);
    }

    private ref struct ProtoReader
    {
        private readonly ReadOnlySpan<byte> data;
        private int position;
        public ProtoReader(ReadOnlySpan<byte> value) { data = value; position = 0; }
        public bool End => position == data.Length;

        public ulong ReadVarint64()
        {
            ulong result = 0;
            for (int shift = 0; shift < 64; shift += 7)
            {
                if (position >= data.Length) throw new InvalidDataException("protobuf varint 截断");
                byte b = data[position++];
                result |= (ulong)(b & 0x7F) << shift;
                if ((b & 0x80) == 0) return result;
            }
            throw new InvalidDataException("protobuf varint 超过 64 位");
        }

        public int ReadVarint32()
        {
            ulong n = ReadVarint64();
            if (n > uint.MaxValue) throw new InvalidDataException("protobuf 32 位字段溢出");
            return (int)(uint)n;
        }

        public ReadOnlySpan<byte> ReadBytes()
        {
            ulong length = ReadVarint64();
            if (length > int.MaxValue || length > (ulong)(data.Length - position)) throw new InvalidDataException("protobuf length-delimited 字段越界");
            var slice = data.Slice(position, (int)length);
            position += (int)length;
            return slice;
        }

        public string ReadString()
        {
            var bytes = ReadBytes();
            try { return new UTF8Encoding(false, true).GetString(bytes); }
            catch (DecoderFallbackException) { throw new InvalidDataException("protobuf 字符串不是合法 UTF-8"); }
        }

        public void Skip(int wire)
        {
            switch (wire)
            {
                case 0: _ = ReadVarint64(); break;
                case 1: Advance(8); break;
                case 2: _ = ReadBytes(); break;
                case 5: Advance(4); break;
                default: throw new InvalidDataException($"不支持的 protobuf wire type {wire}");
            }
        }

        private void Advance(int count)
        {
            if (count < 0 || count > data.Length - position) throw new InvalidDataException("protobuf 定长字段截断");
            position += count;
        }
    }
}

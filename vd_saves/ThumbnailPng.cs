using System.Buffers.Binary;
using System.IO.Compression;

namespace VerticalDistrict.Game;

/// <summary>Fixed 2:1 box reduction of an RGBA cutaway. No Godot resources cross the writer boundary.</summary>
internal static class ThumbnailPng
{
    internal const int Width = 144, Height = 72;

    internal static byte[] Encode(ReadOnlySpan<byte> pixels)
    {
        const int stride = Width * 2 * 4;
        if (pixels.Length != stride * Height * 2) throw new ArgumentException("Unexpected cutaway size.");
        using var buffer = new MemoryStream();
        using (var zlib = new ZLibStream(buffer, CompressionLevel.Fastest, leaveOpen: true))
        {
            Span<byte> row = stackalloc byte[1 + Width * 4];
            row[0] = 0; // PNG filter None
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                for (int channel = 0; channel < 4; channel++)
                {
                    int i = y * 2 * stride + x * 8 + channel;
                    row[1 + x * 4 + channel] = (byte)((pixels[i] + pixels[i + 4] +
                        pixels[i + stride] + pixels[i + stride + 4] + 2) / 4);
                }
                zlib.Write(row);
            }
        }

        using var png = new MemoryStream();
        png.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        Chunk("IHDR"u8, [0, 0, 0, Width, 0, 0, 0, Height, 8, 6, 0, 0, 0]);
        Chunk("IDAT"u8, buffer.GetBuffer().AsSpan(0, (int)buffer.Length));
        Chunk("IEND"u8, []);
        return png.ToArray();

        void Chunk(ReadOnlySpan<byte> name, ReadOnlySpan<byte> data)
        {
            Span<byte> word = stackalloc byte[4];
            BinaryPrimitives.WriteInt32BigEndian(word, data.Length);
            png.Write(word);
            int start = (int)png.Position;
            png.Write(name);
            png.Write(data);
            uint crc = uint.MaxValue;
            foreach (byte value in png.GetBuffer().AsSpan(start, name.Length + data.Length))
            {
                crc ^= value;
                for (int bit = 0; bit < 8; bit++)
                    crc = (crc >> 1) ^ ((crc & 1) == 0 ? 0u : 0xedb88320u);
            }
            BinaryPrimitives.WriteUInt32BigEndian(word, ~crc);
            png.Write(word);
        }
    }
}

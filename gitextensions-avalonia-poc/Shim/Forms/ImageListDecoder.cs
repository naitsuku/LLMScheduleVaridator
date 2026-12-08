using System.Buffers.Binary;
using System.Runtime.InteropServices;
using AMI = Avalonia.Media.Imaging;

namespace System.Windows.Forms;

/// <summary>
/// Decodes the payload of a serialized <see cref="ImageListStreamer"/>: optional "MSFt" RLE compression,
/// then the comctl32 ImageList_Write format (ILFILEHEADER, colour DIB, optional monochrome mask DIB).
/// </summary>
internal static class ImageListDecoder
{
    public static List<Bitmap> Decode(byte[] data)
    {
        byte[] raw = Decompress(data);
        ReadOnlySpan<byte> s = raw;
        if (s.Length < 28 || BinaryPrimitives.ReadUInt16LittleEndian(s) != 0x4C49) return [];
        int count = BinaryPrimitives.ReadInt16LittleEndian(s[4..]);
        int cx = BinaryPrimitives.ReadInt16LittleEndian(s[10..]);
        int cy = BinaryPrimitives.ReadInt16LittleEndian(s[12..]);
        ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(s[18..]);
        int offset = 28;
        if ((flags & 0x0800) != 0) offset += 4 * 4; // ILC_... extended overlay info in newer versions (defensive)
        uint[]? color = ReadDib(raw, ref offset, out int w, out int h, out int bpp);
        if (color is null) return [];
        uint[]? mask = (flags & 0x0001) != 0 ? ReadDib(raw, ref offset, out _, out _, out _) : null;

        int columns = Math.Max(1, w / Math.Max(1, cx));
        List<Bitmap> result = new(count);
        for (int i = 0; i < count; i++)
        {
            int ox = i % columns * cx, oy = i / columns * cy;
            uint[] pixels = new uint[cx * cy];
            bool anyAlpha = false;
            for (int y = 0; y < cy; y++)
            for (int x = 0; x < cx; x++)
            {
                int sx = ox + x, sy = oy + y;
                if (sx >= w || sy >= h) continue;
                uint p = color[sy * w + sx];
                pixels[y * cx + x] = p;
                anyAlpha |= (p >> 24) != 0;
            }

            for (int j = 0; j < pixels.Length; j++)
            {
                int x = j % cx, y = j / cx;
                bool transparent = mask is not null && ox + x < w && oy + y < h && (mask[(oy + y) * w + ox + x] & 0x00FFFFFF) != 0;
                uint p = pixels[j];
                if (bpp < 32 || !anyAlpha) p |= 0xFF000000;
                if (transparent) p = 0;
                // premultiply for Bgra8888/Premul
                uint a = p >> 24;
                if (a is > 0 and < 255)
                {
                    uint r = ((p >> 16) & 0xFF) * a / 255, g = ((p >> 8) & 0xFF) * a / 255, b = (p & 0xFF) * a / 255;
                    p = (a << 24) | (r << 16) | (g << 8) | b;
                }
                pixels[j] = p;
            }

            AMI.WriteableBitmap wb = new(new Avalonia.PixelSize(cx, cy), new Avalonia.Vector(96, 96), Avalonia.Platform.PixelFormat.Bgra8888, Avalonia.Platform.AlphaFormat.Premul);
            using (var fb = wb.Lock())
            {
                for (int y = 0; y < cy; y++)
                    Marshal.Copy(MemoryMarshal.Cast<uint, int>(pixels.AsSpan(y * cx, cx)).ToArray(), 0, fb.Address + y * fb.RowBytes, cx);
            }
            result.Add(new Bitmap(wb));
        }

        return result;
    }

    private static byte[] Decompress(byte[] input)
    {
        if (input.Length < 4 || input[0] != 'M' || input[1] != 'S' || input[2] != 'F' || input[3] != 't') return input;
        int total = 0;
        for (int i = 4; i + 1 < input.Length; i += 2) total += input[i];
        byte[] output = new byte[total];
        int o = 0;
        for (int i = 4; i + 1 < input.Length; i += 2)
            for (int j = 0; j < input[i]; j++) output[o++] = input[i + 1];
        return output;
    }

    /// <summary>Reads a BITMAPFILEHEADER + DIB and returns top-down 0xAARRGGBB pixels.</summary>
    private static uint[]? ReadDib(byte[] raw, ref int offset, out int width, out int height, out int bpp)
    {
        width = height = bpp = 0;
        ReadOnlySpan<byte> s = raw.AsSpan(offset);
        if (s.Length < 14 + 40 || s[0] != 'B' || s[1] != 'M') return null;
        int fileSize = BinaryPrimitives.ReadInt32LittleEndian(s[2..]);
        int bitsOffset = BinaryPrimitives.ReadInt32LittleEndian(s[10..]);
        ReadOnlySpan<byte> ih = s[14..];
        int headerSize = BinaryPrimitives.ReadInt32LittleEndian(ih);
        width = BinaryPrimitives.ReadInt32LittleEndian(ih[4..]);
        int rawHeight = BinaryPrimitives.ReadInt32LittleEndian(ih[8..]);
        bpp = BinaryPrimitives.ReadUInt16LittleEndian(ih[14..]);
        int clrUsed = BinaryPrimitives.ReadInt32LittleEndian(ih[32..]);
        bool bottomUp = rawHeight > 0;
        height = Math.Abs(rawHeight);
        int paletteCount = bpp <= 8 ? (clrUsed != 0 ? clrUsed : 1 << bpp) : 0;
        ReadOnlySpan<byte> pal = s.Slice(14 + headerSize, paletteCount * 4);
        int stride = ((width * bpp + 31) / 32) * 4;
        if (bitsOffset == 0) bitsOffset = 14 + headerSize + paletteCount * 4;
        ReadOnlySpan<byte> bits = s[bitsOffset..];
        uint[] px = new uint[width * height];
        for (int y = 0; y < height; y++)
        {
            ReadOnlySpan<byte> row = bits.Slice((bottomUp ? height - 1 - y : y) * stride, stride);
            for (int x = 0; x < width; x++)
            {
                uint v;
                switch (bpp)
                {
                    case 32: v = BinaryPrimitives.ReadUInt32LittleEndian(row[(x * 4)..]); break;
                    case 24: v = (uint)(row[x * 3] | (row[x * 3 + 1] << 8) | (row[x * 3 + 2] << 16)); break;
                    case 8: v = Pal(pal, row[x]); break;
                    case 4: v = Pal(pal, (row[x / 2] >> (x % 2 == 0 ? 4 : 0)) & 0xF); break;
                    case 1: v = Pal(pal, (row[x / 8] >> (7 - x % 8)) & 1); break;
                    default: v = 0; break;
                }
                px[y * width + x] = v;
            }
        }

        offset += fileSize > 0 ? fileSize : bitsOffset + stride * height;
        return px;
    }

    private static uint Pal(ReadOnlySpan<byte> pal, int index) => index * 4 + 3 < pal.Length ? (uint)(pal[index * 4] | (pal[index * 4 + 1] << 8) | (pal[index * 4 + 2] << 16)) : 0;
}

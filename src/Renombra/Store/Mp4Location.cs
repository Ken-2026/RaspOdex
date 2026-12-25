using System.Buffers.Binary;
using System.IO;

namespace Renombra.Core;

// Narrow fallback for the fixed 35-byte 3GPP loci box emitted by the sample encoder.
internal static class Mp4Location
{
    internal static (double Latitude, double Longitude)? Read(string path)
    {
        if (!string.Equals(Path.GetExtension(path), ".mp4", StringComparison.OrdinalIgnoreCase)) return null;
        try
        {
            using var file = File.OpenRead(path);
            long end = file.Length;
            Span<byte> header = stackalloc byte[8];
            int budget = 1024;
            foreach (var tag in new[] { "moov"u8.ToArray(), "udta"u8.ToArray(), "loci"u8.ToArray() })
            {
                long start = -1, limit = 0;
                while (file.Position < end)
                {
                    if (--budget < 0 || end - file.Position < 8) return null;
                    file.ReadExactly(header);
                    long size = BinaryPrimitives.ReadUInt32BigEndian(header);
                    if (size < 8 || size - 8 > end - file.Position) return null;
                    if (header[4..].SequenceEqual(tag))
                    {
                        if (start >= 0) return null;
                        start = file.Position;
                        limit = start + size - 8;
                    }
                    file.Position += size - 8;
                }
                if (start < 0) return null;
                file.Position = start;
                end = limit;
            }
            if (end - file.Position != 27) return null;
            Span<byte> payload = stackalloc byte[27];
            file.ReadExactly(payload);
            // Version/flags zero, empty name, shooting location, terrestrial body.
            if (BinaryPrimitives.ReadUInt32BigEndian(payload) != 0 || payload[6] != 0 || payload[7] != 0 ||
                !payload[20..].SequenceEqual("earth\0\0"u8)) return null;
            double lon = BinaryPrimitives.ReadInt32BigEndian(payload[8..]) / 65536d;
            double lat = BinaryPrimitives.ReadInt32BigEndian(payload[12..]) / 65536d;
            if (Math.Abs(lat) > 90 || Math.Abs(lon) > 180) return null;
            return (lat, lon);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return null;
        }
    }
}

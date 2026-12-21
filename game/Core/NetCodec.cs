using System;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace VLKT.Core;

/// <summary>
/// Nén chuỗi đồng bộ mạng (snapshot thế giới, trạng thái nhân vật). Snapshot dạng chữ lặp tên/khóa rất nhiều,
/// nén Deflate giảm khoảng 4-8 lần số mảnh gói UDP, nên ít mất khung hơn qua VPN.
/// </summary>
public static class NetCodec
{
    public static byte[] Pack(string text)
    {
        var raw = Encoding.UTF8.GetBytes(text ?? "");
        using var ms = new MemoryStream(raw.Length / 3 + 16);
        using (var z = new DeflateStream(ms, CompressionLevel.Fastest, leaveOpen: true))
            z.Write(raw, 0, raw.Length);
        return ms.ToArray();
    }

    /// <summary>Giải nén; trả null nếu dữ liệu hỏng hoặc vượt giới hạn.</summary>
    public static string? Unpack(byte[]? packed, int maxBytes = SnapshotFrames.MaxBytes * 8)
    {
        if (packed == null) return null;
        try
        {
            using var src = new MemoryStream(packed);
            using var z = new DeflateStream(src, CompressionMode.Decompress);
            using var dst = new MemoryStream();
            var buf = new byte[8192];
            int n;
            while ((n = z.Read(buf, 0, buf.Length)) > 0)
            {
                dst.Write(buf, 0, n);
                if (dst.Length > maxBytes) return null;
            }
            return new UTF8Encoding(false, true).GetString(dst.GetBuffer(), 0, (int)dst.Length);
        }
        catch (Exception ex) when (ex is InvalidDataException or DecoderFallbackException) { return null; }
    }
}

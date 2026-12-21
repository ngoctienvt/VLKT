using System.Text;

namespace VLKT.Core;

// World snapshots replace the whole visible scene. Never publish a partial frame.
public sealed class SnapshotFrames
{
    public const int PartSize = 1024, MaxBytes = 1024 * 1024;
    private static readonly UTF8Encoding Utf8 = new(false,true);
    private long _sequence;
    private byte[] _buffer = [];
    private bool[] _seen = [];
    private int _remaining;

    public static IEnumerable<byte[]> Split(byte[] frame)
    {
        if (frame.Length > MaxBytes) throw new ArgumentOutOfRangeException(nameof(frame));
        if (frame.Length == 0) yield return [];
        for (int pos=0; pos<frame.Length; pos+=PartSize)
            yield return frame[pos..Math.Min(frame.Length,pos+PartSize)];
    }

    public string? Receive(long sequence, int size, int index, byte[] part)
    {
        var bytes = ReceiveBytes(sequence, size, index, part);
        if (bytes == null) return null;
        try { return Utf8.GetString(bytes); }
        catch (DecoderFallbackException) { return null; }
    }

    /// <summary>Như Receive nhưng trả nguyên byte của khung đã đủ mảnh (dùng cho khung nén, xem NetCodec).</summary>
    public byte[]? ReceiveBytes(long sequence, int size, int index, byte[] part)
    {
        if (sequence <= 0 || sequence < _sequence || size is < 0 or > MaxBytes || part == null) return null;
        int count = Math.Max(1,(size+PartSize-1)/PartSize);
        if (index < 0 || index >= count || part.Length != Math.Min(PartSize,size-index*PartSize)) return null;
        if (sequence > _sequence)
        {
            _sequence = sequence;
            _remaining = count;
            _buffer = new byte[size];
            _seen = new bool[count];
        }
        if (_buffer.Length != size || _seen[index]) return null;
        part.CopyTo(_buffer,index*PartSize);
        _seen[index] = true;
        if (--_remaining != 0) return null;
        return _buffer;
    }
}

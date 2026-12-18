using Godot;

namespace VLKT.Presentation;

/// <summary>
/// Dựng LUT 3D cho <c>Environment.AdjustmentColorCorrection</c> từ bộ tham số chỉnh màu của hồ sơ khu
/// (tông vùng tối / tông vùng sáng, kiểu split-toning). Tông được chuẩn hoá theo độ sáng nên chỉ đổi sắc, không đổi độ sáng.
/// Dùng chung một texture và chỉ cập nhật dữ liệu khi tham số đổi, để chuyển khu mượt mà không cấp phát lại.
/// </summary>
public sealed class RegionColorGradingLut : System.IDisposable
{
    private const int Size = 24;

    /// <summary>Đặt biến môi trường VLKT_LUT_CALIBRATE=1 để vẫn dùng LUT khi tông trung tính: so ảnh với bản không LUT để kiểm tra LUT đồng nhất.</summary>
    private static readonly bool ForceLutForCalibration = System.Environment.GetEnvironmentVariable("VLKT_LUT_CALIBRATE") == "1";

    private readonly ImageTexture3D _texture = new();
    private readonly Godot.Collections.Array<Image> _slices = new();
    private readonly byte[] _buffer = new byte[Size * Size * 3];
    private bool _created;
    private Color _shadowTint = new(-1f, -1f, -1f);
    private Color _highlightTint = new(-1f, -1f, -1f);

    /// <summary>Texture LUT ứng với hai tông, hoặc null nếu cả hai đều trung tính (khỏi tốn một lượt tra LUT và sai số lượng tử).</summary>
    public Texture3D? For(Color shadowTint, Color highlightTint)
    {
        if (IsNeutral(shadowTint) && IsNeutral(highlightTint) && !ForceLutForCalibration)
            return null;
        if (_created && shadowTint.IsEqualApprox(_shadowTint) && highlightTint.IsEqualApprox(_highlightTint))
            return _texture;

        _shadowTint = shadowTint;
        _highlightTint = highlightTint;
        Color shadow = LumaNormalized(shadowTint);
        Color highlight = LumaNormalized(highlightTint);
        bool fill = _slices.Count == 0;
        for (int b = 0; b < Size; b++)
        {
            FillSlice(b, shadow, highlight);
            var img = Image.CreateFromData(Size, Size, false, Image.Format.Rgb8, _buffer);
            if (fill) _slices.Add(img);
            else _slices[b] = img;
        }

        if (_created)
        {
            _texture.Update(_slices);
        }
        else
        {
            _texture.Create(Image.Format.Rgb8, Size, Size, Size, false, _slices);
            _created = true;
        }
        return _texture;
    }

    public void Dispose()
    {
        _slices.Clear();
        _texture.Dispose();
    }

    private void FillSlice(int b, Color shadow, Color highlight)
    {
        float bf = TexelValue(b);
        int i = 0;
        for (int g = 0; g < Size; g++)
        {
            float gf = TexelValue(g);
            for (int r = 0; r < Size; r++)
            {
                float rf = TexelValue(r);
                float luma = 0.2126f * rf + 0.7152f * gf + 0.0722f * bf;
                float w = Mathf.SmoothStep(0.08f, 0.85f, luma);
                _buffer[i++] = ToByte(rf * Mathf.Lerp(shadow.R, highlight.R, w));
                _buffer[i++] = ToByte(gf * Mathf.Lerp(shadow.G, highlight.G, w));
                _buffer[i++] = ToByte(bf * Mathf.Lerp(shadow.B, highlight.B, w));
            }
        }
    }

    /// <summary>
    /// Giá trị màu đầu vào ứng với tâm texel <paramref name="i"/>: shader hậu kỳ tra LUT thẳng bằng màu 0..1
    /// (không bù nửa texel), nên texel i được lấy mẫu đúng tâm khi màu vào bằng (i + 0.5) / Size.
    /// </summary>
    private static float TexelValue(int i) => (i + 0.5f) / Size;

    private static byte ToByte(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);

    private static bool IsNeutral(Color c) =>
        Mathf.IsEqualApprox(c.R, c.G) && Mathf.IsEqualApprox(c.G, c.B);

    private static Color LumaNormalized(Color c)
    {
        float luma = 0.2126f * c.R + 0.7152f * c.G + 0.0722f * c.B;
        return luma <= 0.0001f ? Colors.White : new Color(c.R / luma, c.G / luma, c.B / luma);
    }
}

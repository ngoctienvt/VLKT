namespace VLKT.Core;

/// <summary>
/// Ngân sách VFX kỹ năng theo mức đồ hoạ: số tia lửa, số nhánh sét, đèn chớp, rung camera.
/// Cao nhắm card tầm RTX 3060; Thấp giữ được hình dạng chiêu trên máy yếu (bỏ đèn, giảm hạt).
/// </summary>
/// <param name="Detail">Hệ số số lượng tia lửa/hạt (nhân với số gốc của hiệu ứng).</param>
/// <param name="MaxForks">Số nhánh rẽ tối đa trên một tia sét.</param>
/// <param name="ParallelStreamer">Có vẽ tia phụ song song (đường ion hoá) bên cạnh thân sét.</param>
/// <param name="MaxLights">Số đèn chớp VFX sáng cùng lúc; 0 = không dùng đèn.</param>
/// <param name="CameraShake">Cho phép rung camera khi sét đánh gần.</param>
/// <param name="Decals">Vết cháy/ấn in lên mặt đất (decal) còn lại sau đòn.</param>
public sealed record VfxQualityBudget(float Detail, int MaxForks, bool ParallelStreamer, int MaxLights, bool CameraShake, bool Decals)
{
    public static VfxQualityBudget For(GraphicsQuality quality) => quality switch
    {
        GraphicsQuality.Low => new(Detail: 0.35f, MaxForks: 2, ParallelStreamer: false, MaxLights: 0, CameraShake: true, Decals: false),
        GraphicsQuality.Medium => new(Detail: 0.65f, MaxForks: 5, ParallelStreamer: true, MaxLights: 4, CameraShake: true, Decals: true),
        _ => new(Detail: 1f, MaxForks: 10, ParallelStreamer: true, MaxLights: 10, CameraShake: true, Decals: true),
    };

    /// <summary>Số hạt thật dùng cho hiệu ứng có <paramref name="baseCount"/> hạt ở mức Cao (ít nhất 1 nếu gốc &gt; 0).</summary>
    public int Count(int baseCount) => baseCount <= 0 ? 0 : System.Math.Max(1, (int)System.Math.Round(baseCount * Detail));
}

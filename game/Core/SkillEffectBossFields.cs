using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>Trường của SkillEffectDef cho các hàm boss phase 5 (dịch chuyển theo đòn, vùng nổ lặp tại chỗ).</summary>
public sealed partial class SkillEffectDef
{
    /// <summary>Mỗi đợt người thi triển dịch ngay tới tâm đòn trước khi quét (map gốc SetUnitX/Y(boss, x, y) rồi
    /// GroupEnumUnitsInRange tại đó, vd. zge, zlB, zlF).</summary>
    public bool CasterTeleportsToCenter { get; set; }
    /// <summary>&gt;= 0: sau đợt cuối chừng này giây, đưa người thi triển về vị trí lúc thi triển (zge: SetUnitX/Y(DqC, DqA)).
    /// Âm = không đưa về.</summary>
    public double CasterReturnAfterSeconds { get; set; } = -1;
    /// <summary>&gt; 0: sau mỗi đợt, tâm các đợt sau chuyển tới vị trí một anh hùng địch trong bán kính này quanh tâm vừa đánh
    /// (zlB/zlF: GroupEnumUnitsInRange 800 + IsUnitType HERO); không có ai thì giữ tâm cũ.</summary>
    public double ChaseHeroRadius { get; set; }
    /// <summary>Số lần đánh thêm tại đúng tâm đã chốt của mỗi đợt (vùng tồn tại nhiều nhịp, vd. zHU zH3: 6 nhịp mỗi 1s → 5).</summary>
    public int RepeatTicks { get; set; }
    public double RepeatInterval { get; set; }
    /// <summary>WaveAngleDeg tính theo trục X thế giới thay vì hướng thi triển (map gốc z2E(cS = 40k + 20n) góc tuyệt đối).</summary>
    public bool WaveAngleAbsolute { get; set; }
    /// <summary>[minX, minZ, maxX, maxZ] (mét): mỗi đợt chọn tâm ngẫu nhiên trong hình chữ nhật cố định của bản đồ
    /// (map gốc GetRandomReal(GetRectMinX(gA), GetRectMaxX(gA)), vd. zi3).</summary>
    public List<double> ScatterRect { get; set; } = new();
    /// <summary>Hiệu ứng con đặt tại tâm của mọi đợt, kể cả không trúng ai (map gốc mỗi bước tạo một vùng zlp).</summary>
    public List<SkillEffectDef> OnWave { get; set; } = new();
    /// <summary>Bước tiến (WaveAdvance) gặp kẻ địch trong Radius thì dừng: bỏ các đợt sau, chạy OnEnd tại tâm này
    /// (không gặp thì OnEnd tại tâm đợt cuối) (zlu gSyv: GroupClear + Dli = 0 rồi zlW).</summary>
    public bool StopAdvanceOnContact { get; set; }
    /// <summary>&gt; 0: đạn đuổi (m/s): xuất phát cách người thi triển MissileStartOffset theo hướng mặt + HomingStartAngleDeg,
    /// mỗi MissileStep bay về phía mục tiêu (đứng yên khi mục tiêu chết), chạm địch trong HomingContactRadius thì chạy OnEnd
    /// tại đó; quá HomingSteps bước thì tan (ziS → ziD/bP2i).</summary>
    public double HomingSpeed { get; set; }
    public int HomingSteps { get; set; }
    public double HomingContactRadius { get; set; }
    public double HomingStartAngleDeg { get; set; }
    /// <summary>Chỉ đánh kẻ địch mang đúng hệ này (zmk bDm4: z8c(lu) == fY, chỉ địch hệ Âm).</summary>
    public ElementType? OnlyVsElement { get; set; }
    /// <summary>Đạn phóng theo đợt xuất phát từ chỗ người thi triển đứng lúc thi triển, không theo vị trí hiện tại
    /// (z2F: D_X/D_K chốt trong z2F rồi mọi đợt z2l dùng lại).</summary>
    /// <summary>Đạo hội tụ: mỗi đợt lấy góc ngẫu nhiên 0..360° trên vòng (map gốc ziT GetRandomReal(0,360)).</summary>
    public bool RingRandomAngle { get; set; }
    /// <summary>Mỗi đạn xuất phát ở điểm ngẫu nhiên trong hình vuông cạnh 2×giá trị quanh caster, hướng ngẫu nhiên 0..360° (map gốc zLN ±800wc3).</summary>
    public double RandomOriginSquareHalf { get; set; }
    public bool LaunchFromCastOrigin { get; set; }
}

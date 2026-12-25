using System;
using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>Một vòng tâm đòn đặt đều quanh điểm gốc (map gốc: Đả Cẩu Côn Trận zcC, 6 trụ r=300wc3 và 12 trụ r=600wc3).</summary>
public sealed class RingCentreDef
{
    public int Count { get; set; }
    /// <summary>Khoảng cách từ tâm vùng tới từng tâm đòn (mét).</summary>
    public double Distance { get; set; }
    /// <summary>Góc tuyệt đối của tâm đòn đầu tiên (độ WC3); các tâm sau cách đều 360 / Count.</summary>
    public double StartDeg { get; set; }
}

/// <summary>Trường của SkillEffectDef quyết định đòn rơi ở đâu, trúng ai và dùng chỉ số nào của người thi triển.</summary>
public sealed partial class SkillEffectDef
{
    /// <summary>Mỗi đợt mở một vùng Radius tại từng tâm; kẻ đứng chỗ hai vùng chồng nhau trúng cả hai.</summary>
    public List<RingCentreDef> RingCentres { get; set; } = new();

    /// <summary>Chọn nạn nhân một lần lúc hiệu lực bắt đầu; đợt k (từ 1) đánh chính họ sau Delay + k × WaveInterval dù họ đã rời vùng
    /// (Đại Từ Đại Bi Chú zcx, Huyền Ảnh Mê Tông Kiếm zoE).</summary>
    public bool LockVictimsAtCast { get; set; }

    /// <summary>Đòn không hưởng phần tăng sát thương của buff này trên người thi triển, vì map gốc chốt sát thương trước khi gắn buff
    /// (Giáng Long Thập Bát Chưởng: fjjt tính z8U rồi mới gọi zEP).</summary>
    public string IgnoreCasterBuffId { get; set; } = "";

    /// <summary>Các tâm đòn của một đợt có tâm vùng (x, z); không khai báo vòng thì chỉ có chính nó.</summary>
    public IEnumerable<(double X, double Z)> CentresAround(double x, double z)
    {
        if (RingCentres.Count == 0) { yield return (x, z); yield break; }
        foreach (var ring in RingCentres)
            for (int i = 0; i < ring.Count; i++)
            {
                double a = (ring.StartDeg + i * 360.0 / ring.Count) * Math.PI / 180;
                yield return (x + ring.Distance * Math.Cos(a), z - ring.Distance * Math.Sin(a));
            }
    }

    /// <summary>Khoảng cách từ tâm vùng tới tâm đòn xa nhất.</summary>
    public double RingReach
    {
        get
        {
            double r = 0;
            foreach (var ring in RingCentres) r = Math.Max(r, ring.Distance);
            return r;
        }
    }
}
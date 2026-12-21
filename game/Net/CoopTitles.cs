using System;
using System.Linq;
using VLKT.Core;

namespace VLKT.Net;

/// <summary>Danh hiệu: kích hoạt (bL4s → zqb) và chọn hiển thị (zq9).</summary>
public partial class CoopNetworkManager
{
    /// <summary>ui action "danh_hieu": a = "activate" | "display", n = chỉ số danh hiệu 1..48 (display 0 = tắt).</summary>
    private string ActionTitle(PlayerSession s, string a, int n)
    {
        switch (a)
        {
            case "activate":
            {
                if (!s.Entity.IsAlive) return "Không thể thao tác khi đang trọng thương !";
                bool had = TitleRules.Owns(s.Progression, n);
                string msg = TitleRules.Activate(s.Progression, n, s.Entity.Level);
                if (!had && TitleRules.Owns(s.Progression, n))
                {
                    RefreshEntityModifiers(s);
                    OnAudioEvent?.Invoke("levelup");
                }
                return msg;
            }
            case "display": return TitleRules.Display(s.Progression, n);
            default: return "Thao tác không hợp lệ.";
        }
    }

    /// <summary>/vip &lt;tên nhân vật&gt; &lt;cấp 0..11&gt;: chỉ chủ phòng (peer 1). Thay cho danh sách người nạp của map gốc.</summary>
    private string ActionSetVip(long peerId, string text)
    {
        if (peerId != 1) return "Chỉ chủ phòng mới cấp được VIP.";
        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 3 || !int.TryParse(parts[^1], out int lv) || lv < 0 || lv > TitleRules.MaxVipLevel)
            return $"Dùng: /vip <tên nhân vật> <cấp 0..{TitleRules.MaxVipLevel}>";
        string name = string.Join(' ', parts[1..^1]);
        var target = Sessions.Values.FirstOrDefault(p => string.Equals(p.Entity.Name, name, StringComparison.OrdinalIgnoreCase));
        if (target == null) return $"Không tìm thấy nhân vật {name} trong phòng.";
        target.Progression.VipLevel = lv;
        SavePlayer(target);
        PushAllPlayerStates();
        if (target.PeerId != peerId) SendSystemMsgToPeer(target.PeerId, $"Bạn được chủ phòng cấp VIP {lv}.");
        return $"Đã đặt VIP {lv} cho {target.Entity.Name}.";
    }
}

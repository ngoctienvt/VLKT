using System.Collections.Generic;
using Godot;

namespace VLKT.UI;

/// <summary>Nhân vật được chọn/tạo ở màn ngoài game, đủ thông tin để vào game.</summary>
public sealed record CharacterChoice(string PlayerId, string Name, string SectId, string Branch, bool IsNew);

/// <summary>Ảnh chân dung theo môn phái (art gốc CharImgN). Chọn theo ngoại hình gần nhất; phái nào thiếu thì dùng ảnh mặc định.</summary>
public static class SectArt
{
    private static readonly Dictionary<string, int> PortraitBySect = new()
    {
        ["thieu_lam"] = 1, ["duong_gia"] = 3, ["nga_my"] = 5, ["vo_dang"] = 7, ["duong_mon"] = 9,
        ["cai_bang"] = 11, ["ngu_doc"] = 12, ["con_lon"] = 19, ["thuy_yen"] = 16, ["minh_giao"] = 4,
    };

    public static Texture2D? Portrait(string sectId)
    {
        int n = PortraitBySect.GetValueOrDefault(sectId, 1);
        return UiAssets.Load($"ui/portraits/CharImg{n}.png");
    }
}

using System;
using Godot;
using VLKT.Core;

namespace VLKT.World;

/// <summary>Bật bố cục "thế giới liền mạch" khi game chạy với tham số <c>-- the-gioi-lien-mach</c>. Mặc định là map gốc.</summary>
public static class SeamlessWorldSwitch
{
    private static bool _applied;

    /// <summary>Gọi trước khi nạp dữ liệu map; gọi lại không có tác dụng.</summary>
    public static void Apply()
    {
        if (_applied) return;
        _applied = true;
        if (Array.IndexOf(OS.GetCmdlineUserArgs(), WorldLayout.Argument) < 0) return;
        WorldLayout.Active = WorldLayout.Trial;
        GD.Print($"[VLKT] Seamless world layout: {WorldLayout.Trial.Id} ({WorldLayout.Trial.TilesX}x{WorldLayout.Trial.TilesY})");
    }

    public static Vector2 Map(float x, float z)
    {
        var (mx, mz) = WorldLayout.Map(x, z);
        return new Vector2((float)mx, (float)mz);
    }
}

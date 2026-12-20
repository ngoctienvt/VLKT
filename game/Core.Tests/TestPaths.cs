using System;
using System.IO;

namespace VLKT.Core.Tests;

/// <summary>Đường dẫn gốc repo cho test: biến môi trường VLKT_ROOT, không có thì dò ngược từ thư mục chạy test tới nơi có game/Content.</summary>
public static class TestPaths
{
    public static readonly string Root = Find();
    public static string Content => Root + "/game/Content";
    public static string Raw => Root + "/data/raw";
    public static string Saves => Root + "/saves";

    private static string Find()
    {
        string? env = Environment.GetEnvironmentVariable("VLKT_ROOT");
        if (!string.IsNullOrWhiteSpace(env)) return env.Replace('\\', '/').TrimEnd('/');
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "game", "Content"))) dir = dir.Parent;
        return (dir?.FullName ?? "E:/VoLamKyTruyen").Replace('\\', '/').TrimEnd('/');
    }
}

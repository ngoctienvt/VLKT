using System;
using System.IO;
using Godot;

namespace VLKT;

/// <summary>Đường dẫn gốc repo (thư mục cha của game/). Đặt biến môi trường VLKT_ROOT để ghi đè.</summary>
public static class ProjectPaths
{
    public static string Root
    {
        get
        {
            string? env = System.Environment.GetEnvironmentVariable("VLKT_ROOT");
            if (!string.IsNullOrWhiteSpace(env)) return env.Replace('\\', '/').TrimEnd('/');
            return Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..")).Replace('\\', '/').TrimEnd('/');
        }
    }

    public static string RawData => Root + "/data/raw";
    public static string Saves => Root + "/saves";
}

using System.IO;
using Godot;

namespace VLKT;

/// <summary>
/// Đường dẫn dữ liệu ngoài project Godot, tính tương đối từ res:// (thư mục game/)
/// để dự án chạy được ở bất kỳ ổ/thư mục nào sau khi clone.
/// </summary>
public static class ProjectPaths
{
    /// <summary>Thư mục gốc repo (cha của game/).</summary>
    public static string RepoRoot =>
        Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), ".."));

    /// <summary>Dữ liệu trích từ map gốc: &lt;repo&gt;/data/raw.</summary>
    public static string RawDataDir => Path.Combine(RepoRoot, "data", "raw");

    /// <summary>Thư mục save người chơi: &lt;repo&gt;/saves.</summary>
    public static string SaveRootDir => Path.Combine(RepoRoot, "saves");
}

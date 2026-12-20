using System;
using System.IO;

/// <summary>
/// Tìm thư mục gốc repo bằng cách đi ngược từ thư mục chạy test tới khi gặp game/Content,
/// để test không phụ thuộc vào ổ đĩa cố định.
/// </summary>
internal static class TestPaths
{
    public static readonly string RepoRoot = FindRepoRoot();
    public static readonly string ContentDir = Path.Combine(RepoRoot, "game", "Content");
    public static readonly string RawDir = Path.Combine(RepoRoot, "data", "raw");
    public static readonly string SavesDir = Path.Combine(RepoRoot, "saves");

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "game", "Content")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Không tìm thấy thư mục gốc repo (cần game/Content).");
    }
}

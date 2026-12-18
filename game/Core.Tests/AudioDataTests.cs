using System.IO;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public sealed class AudioDataTests
{
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "data", "raw", "audio")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    [Fact]
    public void ExtractedAudioAssetsExistOnDisk()
    {
        string root = RepoRoot();
        string audioDir = Path.Combine(root, "data", "raw", "audio");

        // BGM gốc từ VLKT23_Data_Pack
        Assert.True(File.Exists(Path.Combine(audioDir, "music", "VLKTMusic.mp3")), "Missing VLKTMusic.mp3");

        // 115 file MP3 kỹ năng gốc từ VLKT v2.396.w3x
        int mp3Count = Directory.GetFiles(Path.Combine(audioDir, "skills"), "*.mp3").Length;
        Assert.Equal(115, mp3Count);

        // UI & Combat WAV chuẩn WC3 từ CASC
        Assert.True(File.Exists(Path.Combine(audioDir, "ui", "error.wav")));
        Assert.True(File.Exists(Path.Combine(audioDir, "ui", "pickup.wav")));
        Assert.True(File.Exists(Path.Combine(audioDir, "ui", "gold.wav")));
        Assert.True(File.Exists(Path.Combine(audioDir, "ui", "quest_complete.wav")));
        Assert.True(File.Exists(Path.Combine(audioDir, "combat", "metal_slice_1.wav")));
    }

    [Fact]
    public void SkillAudioBindingsResolveToRealFiles()
    {
        string root = RepoRoot();
        string contentDir = Path.Combine(root, "game", "Content");
        string audioDir = Path.Combine(root, "data", "raw", "audio");

        var db = ContentDatabase.LoadFromDirectory(contentDir);
        var bound = db.Skills.Values.Where(s => !string.IsNullOrEmpty(s.Audio.CastSound)).ToList();

        Assert.True(bound.Count >= 45, $"Expected at least 45 skills with original MP3 bindings, got {bound.Count}");
        Assert.Equal(8, bound.Count(s => !s.Id.StartsWith("boss_") && !string.IsNullOrEmpty(s.Audio.ImpactSound)));
        Assert.Equal(5, bound.Count(s => s.Id.StartsWith("boss_") && s.Audio.ImpactSound == "skills/batquaisound2.mp3"));
        Assert.Equal(7, bound.Count(s => s.Audio.IsChannel2D));

        foreach (var s in bound)
        {
            string castPath = Path.Combine(audioDir, s.Audio.CastSound.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(castPath), $"Missing castSound for {s.Id}: {castPath}");

            if (!string.IsNullOrEmpty(s.Audio.ImpactSound))
            {
                string impPath = Path.Combine(audioDir, s.Audio.ImpactSound.Replace('/', Path.DirectorySeparatorChar));
                Assert.True(File.Exists(impPath), $"Missing impactSound for {s.Id}: {impPath}");
            }
        }
    }
}

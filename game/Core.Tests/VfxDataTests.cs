using System.Text.Json;
using System.Text.RegularExpressions;
using VLKT.Presentation.Vfx.Mdx;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Chặn lỗi dữ liệu hiệu ứng: sidecar không đọc được, thiếu texture, thiếu model mà JASS gốc hoặc kỹ năng dùng tới.</summary>
public sealed class VfxDataTests
{
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "data", "raw", "vfx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    private static string VfxDir => Path.Combine(RepoRoot(), "data", "raw", "vfx");

    /// <summary>Tên file sạch giống bộ trích xuất: chỉ giữ chữ, số và . _ - [ ].</summary>
    private static string Clean(string modelPath) =>
        Regex.Replace(Path.GetFileNameWithoutExtension(modelPath.Replace('\\', '/')), @"[^a-zA-Z0-9._\-\[\]]", "_");

    [Fact]
    public void EverySkillEffectSidecarParsesWithTheGameLoader()
    {
        var bad = new List<string>();
        foreach (var f in Directory.GetFiles(VfxDir, "*.vfx.json"))
        {
            if (MdxSidecar.TryLoad(f, out var err) == null) bad.Add($"{Path.GetFileName(f)}: {err}");
            if (!File.Exists(f.Replace(".vfx.json", ".glb"))) bad.Add($"{Path.GetFileName(f)}: thiếu .glb");
        }
        Assert.True(bad.Count == 0, string.Join("\n", bad));
    }

    [Fact]
    public void EveryTextureReferencedBySidecarsExists()
    {
        string tex = Path.Combine(VfxDir, "tex");
        var missing = new SortedSet<string>();
        foreach (var f in Directory.GetFiles(VfxDir, "*.vfx.json"))
        {
            var sc = MdxSidecar.TryLoad(f, out _);
            if (sc == null) continue;
            var keys = sc.Materials.SelectMany(m => m.Layers).Select(l => l.Texture)
                .Concat(sc.ParticleEmitters2.Select(p => p.Texture))
                .Concat(sc.RibbonEmitters.Select(r => r.Texture));
            foreach (var k in keys)
                if (!string.IsNullOrEmpty(k) && !File.Exists(Path.Combine(tex, k + ".png"))) missing.Add($"{Path.GetFileName(f)} → {k}");
        }
        Assert.True(missing.Count == 0, string.Join("\n", missing));
    }

    [Fact]
    public void EveryEffectModelInTheOriginalScriptIsExtractedOrReportedMissingFromArchive()
    {
        string root = RepoRoot();
        string jass = File.ReadAllText(Path.Combine(root, "data", "raw", "war3map.readable.j"));
        var reportFile = Path.Combine(VfxDir, "_extract-report.json");
        Assert.True(File.Exists(reportFile), "Chưa chạy tools/extract/src/extract-skill-models.mjs --force");
        using var report = JsonDocument.Parse(File.ReadAllText(reportFile));
        var notInArchive = report.RootElement.GetProperty("missing").EnumerateArray()
            .Select(e => Clean(e.GetString()!.Split(' ')[0])).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var problems = new List<string>();
        foreach (Match m in Regex.Matches(jass, "\"([^\"]+\\.md[lx])\"", RegexOptions.IgnoreCase))
        {
            string p = m.Groups[1].Value.Replace("\\\\", "\\");
            if (Regex.IsMatch(p, @"\\units\\|^units\\|hero_", RegexOptions.IgnoreCase)) continue;
            string c = Clean(p);
            if (!File.Exists(Path.Combine(VfxDir, c + ".glb")) && !notInArchive.Contains(c)) problems.Add(p);
        }
        Assert.True(problems.Count == 0, string.Join("\n", problems.Distinct()));
    }

    [Fact]
    public void EveryModelNamedBySkillDataExists()
    {
        string root = RepoRoot();
        var skills = ContentDatabase.LoadFromDirectory(Path.Combine(root, "game", "Content")).Skills.Values;
        var missing = new List<string>();
        foreach (var s in skills)
        {
            var v = s.Vfx;
            var names = new[] { v.CastModel, v.MissileModel, v.ImpactModel, v.BuffModel, v.TrapModel, v.Channel?.Model ?? "" }
                .Concat(v.Steps.SelectMany(x => new[] { x.Model, x.CentreModel, x.EndModel }));
            foreach (var n in names.Where(n => !string.IsNullOrEmpty(n)))
                if (!File.Exists(Path.Combine(VfxDir, Clean(n) + ".glb"))
                    && !(n.Contains('\\') && File.Exists(Path.Combine(Path.GetDirectoryName(VfxDir)!, "models",
                        Path.ChangeExtension(n.Replace('\\', '/'), ".glb")))))
                    missing.Add($"{s.Id}: {n}");
        }
        Assert.True(missing.Count == 0, string.Join("\n", missing));
    }

    [Fact]
    public void BuffAndTrapArt_IsReachable()
    {
        // BuffModel chỉ hiện khi một hiệu ứng của chiêu gắn buff; TrapModel chỉ hiện khi chiêu đặt bẫy.
        var skills = ContentDatabase.LoadFromDirectory(Path.Combine(RepoRoot(), "game", "Content")).Skills.Values;
        var bad = new List<string>();
        foreach (var s in skills)
        {
            if (!string.IsNullOrEmpty(s.Vfx.BuffModel) && !s.Effects.Any(e => e.Buff != null)) bad.Add($"{s.Id}: buffModel nhưng không có buff");
            if (!string.IsNullOrEmpty(s.Vfx.TrapModel) && !s.Effects.Any(e => e.Trap != null)) bad.Add($"{s.Id}: trapModel nhưng không đặt bẫy");
        }
        Assert.True(bad.Count == 0, string.Join("\n", bad));
        Assert.Equal("TLTG_kimchungbuff4.mdl", skills.Single(s => s.Id == "thieu_lam_04").Vfx.BuffModel);
        Assert.Equal("DMB_docthichcot.mdl", skills.Single(s => s.Id == "duong_mon_03").Vfx.TrapModel);
    }

    [Fact]
    public void EveryVfxStep_HasValidKindAndParameters()
    {
        var validKinds = new HashSet<string>(StringComparer.Ordinal)
            { "attach", "channelPoint", "point", "scatter", "ring", "sweep", "converge", "hit", "advance", "pulse", "wave", "launch", "homing" };
        var validDirectorArchetypes = new HashSet<string>(StringComparer.Ordinal)
            { "NoVisual", "ConeSlash", "Whirl360", "GroundSlam", "MultiWaveAoE", "LinearProjectile", "LineWave",
              "DashTrail", "PoisonCloud", "TranPhaiUltimate", "AuraBuff", "TrapDeploy" };

        string root = RepoRoot();
        var skills = ContentDatabase.LoadFromDirectory(Path.Combine(root, "game", "Content")).Skills.Values;
        var bad = new List<string>();
        foreach (var s in skills)
        {
            if (s.IsPassive) continue;
            var v = s.Vfx;
            if (v.Steps.Count == 0 && v.Channel == null)
            {
                if (!validDirectorArchetypes.Contains(v.Archetype))
                    bad.Add($"{s.Id}: không có steps và archetype '{v.Archetype}' không có trong SkillVfxDirector");
                continue;
            }
            for (int i = 0; i < v.Steps.Count; i++)
            {
                var st = v.Steps[i];
                if (!validKinds.Contains(st.Kind))
                    bad.Add($"{s.Id} step[{i}]: kind '{st.Kind}' không được SkillVfxPlayer hỗ trợ");
                if (string.IsNullOrEmpty(st.Model))
                    bad.Add($"{s.Id} step[{i}]: thiếu model");
                if ((st.Kind == "channelPoint" || st.OnChannelPulse) &&
                    (s.Cast is not { HoldFromPulses: true, PulseTimerStep: > 0, PulseAnim.Length: > 0 } channel ||
                     (uint)channel.PulseEffectIndex >= (uint)s.Effects.Count ||
                     s.Effects[channel.PulseEffectIndex].WaveInterval <= 0 || st.Scale <= 0 ||
                     st.OnChannelPulse && (st.Kind != "point" || st.Every != 0 || st.Repeat > 1)))
                    bad.Add($"{s.Id} step[{i}]: invalid channel or pulse timeline");
                if (st.Kind == "launch" && ((uint)st.EffectIndex >= (uint)s.Effects.Count ||
                    (s.Effects[st.EffectIndex] is not { LaunchFacingJitterDeg: > 0, BurstRadius: > 0, Waves: > 0 } &&
                     !(s.Cast is { HoldFromPulses: true } song && song.PulseEffectIndex == st.EffectIndex &&
                       s.Effects[st.EffectIndex] is { LaunchFacingJitterDeg: > 0, TravelSpeed: > 0,
                           Waves: > 0, ProcPerWave: true } missile && missile.Procs.Any(p => p.FanAnglesDeg.Count > 1)) &&
                     s.Effects[st.EffectIndex] is not { LaunchFacingJitterDeg: > 0, SampleMissileDisc: true, Waves: > 0 } &&
                     s.Effects[st.EffectIndex] is not { LiveFacingVolley: true, SampleMissileDisc: true, Waves: > 0 } &&
                     !(s.Effects[st.EffectIndex] is { SampleMissileDisc: true, ProcPerWave: true } fan && fan.Procs.Any(p => p.FanAnglesDeg.Count > 1)) &&
                     s.Effects[st.EffectIndex] is not { LiveFacingVolley: true, BurstRadius: > 0, Waves: > 0 } &&
                     (s.Effects[st.EffectIndex].RandomBranchAngleRangesDeg.Count < 4 ||
                      s.Effects[st.EffectIndex].BranchOriginDistance <= 0 ||
                      !s.Effects[st.EffectIndex].BranchDirectionReversed)) ||
                    st.Speed <= 0 || st.Distance <= 0 || st.Speed != s.Effects[st.EffectIndex].TravelSpeed ||
                    st.Distance != s.Effects[st.EffectIndex].Length))
                    bad.Add($"{s.Id} step[{i}]: host launch needs a matching missile trajectory");
                if (st.Kind == "ring" && st.Count > 1 && Math.Abs(st.StepDeg) < 1e-6)
                    bad.Add($"{s.Id} step[{i}]: ring count={st.Count} nhưng stepDeg=0");
                if (st.Kind == "wave" && ((uint)st.EffectIndex >= (uint)s.Effects.Count || st.WaveStride < 1 ||
                    s.Effects[st.EffectIndex].Waves < st.WaveStride)) bad.Add($"{s.Id} step[{i}]: invalid wave stride or effect");
                if (st.Kind == "pulse" && ((uint)st.EffectIndex >= (uint)s.Effects.Count ||
                    !s.Effects[st.EffectIndex].FollowCaster || st.Repeat != s.Effects[st.EffectIndex].Waves))
                    bad.Add($"{s.Id} step[{i}]: pulse không khớp vùng bám người thi triển");
                if (st.Kind == "advance")
                {
                    if ((uint)st.EffectIndex >= (uint)s.Effects.Count) bad.Add($"{s.Id} step[{i}]: sai effectIndex");
                    else
                    {
                        var e = s.Effects[st.EffectIndex];
                        if (e.Shape != SkillShape.TargetCircle || e.WaveAdvance <= 0 || e.WaveInterval <= 0 ||
                            st.Repeat != e.Waves || st.At != e.Delay || st.Every != e.WaveInterval)
                            bad.Add($"{s.Id} step[{i}]: advance không khớp nhịp nổ");
                    }
                }
                if (st.Kind == "sweep" && (st.Speed <= 0 || st.Distance <= 0))
                    bad.Add($"{s.Id} step[{i}]: sweep speed={st.Speed} distance={st.Distance}");
            }
        }
        Assert.True(bad.Count == 0, string.Join("\n", bad));
    }
}

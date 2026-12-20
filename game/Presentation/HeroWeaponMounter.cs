using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;

namespace VLKT.Presentation;

/// <summary>Một model gắn vào một điểm gắn của hero ("hand right", "hand left", "weapon"...).</summary>
public sealed class WeaponPart
{
    public string Model { get; set; } = "";
    public string Attach { get; set; } = "hand right";
}

/// <summary>Một ability vũ khí của bản gốc: có thể gồm nhiều model (vd. trảo tay trái + tay phải).</summary>
public sealed class WeaponArt
{
    public string Ability { get; set; } = "";
    public string Name { get; set; } = "";
    public List<WeaponPart> Parts { get; set; } = new();
}

/// <summary>Bộ vũ khí của một model hero: mặc định, 3 cấp nâng cấp, hiệu ứng phát sáng.</summary>
public sealed class HeroWeaponSet
{
    public WeaponArt? Default { get; set; }
    public List<WeaponArt?> Tiers { get; set; } = new();
    public WeaponArt? Glow { get; set; }
}

/// <summary>
/// Gắn model vũ khí rời vào điểm gắn của hero, như bản WC3 làm bằng TargetArt + Targetattach.
/// Bảng <c>data/raw/sect-weapons.json</c> do tools/extract/src/extract-weapon-models.mjs sinh ra,
/// khoá theo đường dẫn model hero. Điểm gắn là xương "&lt;Tên&gt; Ref" mà bộ chuyển MDX xuất ra.
/// </summary>
public static class HeroWeaponMounter
{
    private static Dictionary<string, HeroWeaponSet>? _table;

    /// <summary>
    /// Gắn vũ khí mặc định của <paramref name="heroGlbRel"/> lên <paramref name="heroModel"/>.
    /// Node chứa vũ khí được thêm vào <paramref name="parent"/> SAU model hero, để các hàm tìm
    /// AnimationPlayer theo chiều sâu vẫn gặp AnimationPlayer của hero trước.
    /// </summary>
    public static void MountDefault(Node3D parent, Node3D heroModel, string heroGlbRel, string rawDataDir)
    {
        var set = Lookup(heroGlbRel, rawDataDir);
        if (set?.Default == null) return;
        var skeleton = FindSkeleton(heroModel);
        if (skeleton == null) return;
        foreach (var part in set.Default.Parts)
            MountPart(parent, skeleton, part, rawDataDir);
    }

    private static void MountPart(Node3D parent, Skeleton3D skeleton, WeaponPart part, string rawDataDir)
    {
        string? bone = FindAttachBone(skeleton, part.Attach);
        if (bone == null)
        {
            GD.PushWarning($"[Weapon] Không thấy điểm gắn '{part.Attach}' trên {skeleton.Owner?.Name ?? skeleton.Name} cho {part.Model}");
            return;
        }
        var model = VfxSidecarLoader.LoadModelWithVfx(Path.Combine(rawDataDir, "models", part.Model));
        if (model == null) return;

        var mount = new BoneAttachment3D { Name = "Weapon_" + Path.GetFileNameWithoutExtension(part.Model), BoneName = bone };
        // Skeleton ngoài: vũ khí nằm ngoài cây con của model hero nhưng vẫn bám theo xương.
        // Phải gán khi đã vào scene tree, nếu không BoneAttachment3D không bind và đứng yên ở tư thế bind.
        mount.Ready += () =>
        {
            mount.ExternalSkeleton = mount.GetPathTo(skeleton);
            mount.UseExternalSkeleton = true;
        };
        mount.AddChild(model);
        parent.AddChild(mount);
    }

    /// <summary>"hand right" -> xương "Hand Right Ref"; "weapon" thiếu thì lùi về tay phải.</summary>
    private static string? FindAttachBone(Skeleton3D sk, string attach)
    {
        string want = Normalize(attach) + "ref";
        for (int i = 0; i < sk.GetBoneCount(); i++)
            if (Normalize(sk.GetBoneName(i)) == want) return sk.GetBoneName(i);
        return attach == "weapon" ? FindAttachBone(sk, "hand right") : null;
    }

    private static string Normalize(string s) => s.Replace(" ", "").Replace(",", "").ToLowerInvariant();

    private static HeroWeaponSet? Lookup(string heroGlbRel, string rawDataDir)
    {
        _table ??= Load(Path.Combine(rawDataDir, "sect-weapons.json"));
        return _table.GetValueOrDefault(heroGlbRel.Replace('\\', '/'));
    }

    private static Dictionary<string, HeroWeaponSet> Load(string file)
    {
        if (!File.Exists(file)) return new();
        try
        {
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var raw = JsonSerializer.Deserialize<Dictionary<string, HeroWeaponSet>>(File.ReadAllText(file), opts) ?? new();
            return new Dictionary<string, HeroWeaponSet>(raw, StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception e)
        {
            GD.PushError($"[Weapon] Đọc {file} lỗi: {e.Message}");
            return new();
        }
    }

    private static Skeleton3D? FindSkeleton(Node n)
    {
        if (n is Skeleton3D s) return s;
        foreach (var c in n.GetChildren()) { var r = FindSkeleton(c); if (r != null) return r; }
        return null;
    }
}

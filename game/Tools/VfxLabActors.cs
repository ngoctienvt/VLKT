using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using VLKT.Core;

namespace VLKT.Tools;

/// <summary>Phần nhân vật/boss của phòng thử hiệu ứng: dựng người thi triển và mục tiêu bằng model gốc, phát hoạt hoạ, chọn điểm đặt hiệu ứng.</summary>
public partial class VfxLab
{
    private sealed record ActorEntry(string Label, string Glb, float Scale, string Id = "");

    private readonly List<ActorEntry> _heroes = new(), _bosses = new();
    private OptionButton _heroPick = null!, _bossPick = null!, _anim = null!, _where = null!;
    private Node3D? _caster, _targetActor;
    private float _casterScale = 1f, _targetScale = 1f;
    private string _rawDir = "";

    private void LoadActorLists(string raw)
    {
        _rawDir = raw;
        var opt = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        // Mọi nhân vật chơi được: 19 nhánh (unit hero H000..H00I của map gốc), kỹ năng lọc theo nhánh.
        foreach (var sect in _content.Sects.Values)
            foreach (var br in sect.Branches)
            {
                int b2 = KinhMachCatalog.ResolveWc3SectIndex(sect.Id, br.Id);
                if (HeroModels.ForB2(b2) is not { } glb) continue;
                if (!_content.Skills.Values.Any(s => s.SectId == sect.Id && s.Branch == br.Id)) continue;
                if (_heroes.Any(h => h.Glb == glb)) continue;
                _heroes.Add(new ActorEntry($"{sect.Name} · {br.Name}", glb, 1f, $"{sect.Id}:{br.Id}"));
            }
        string unitFile = Path.Combine(raw, "unit-models.json");
        if (File.Exists(unitFile))
            foreach (var kv in JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(File.ReadAllText(unitFile), opt) ?? new())
            {
                if (!kv.Value.TryGetProperty("isBoss", out var b) || !b.GetBoolean()) continue;
                float sc = kv.Value.TryGetProperty("modelScale", out var s) ? s.GetSingle() : 1f;
                _bosses.Add(new ActorEntry($"{kv.Key} · {Path.GetFileNameWithoutExtension(kv.Value.GetProperty("glb").GetString())}", kv.Value.GetProperty("glb").GetString()!, sc));
            }
        _bosses.Sort((a, b) => string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase));
    }

    private void SetupActorUi(Container v)
    {
        v.AddChild(new Label { Text = "Nhân vật (phái · nhánh, kỹ năng ở thanh dưới):" });
        _heroPick = Pick(v, _heroes, i => { SetCaster(i < 0 ? null : _heroes[i]); SelectSect(i < 0 ? "" : _heroes[i].Id); });
        v.AddChild(new Label { Text = "Mục tiêu / boss (đứng cách 6 m):" });
        _bossPick = Pick(v, _bosses, i => SetTarget(i < 0 ? null : _bosses[i]));
        v.AddChild(new Label { Text = "Hoạt hoạ của người thi triển:" });
        var row = new HBoxContainer();
        v.AddChild(row);
        _anim = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddChild(_anim);
        Btn(row, "Diễn", () => PlayClip(_caster, _anim));
        v.AddChild(new Label { Text = "Đặt hiệu ứng tại:" });
        _where = new OptionButton();
        foreach (var w in new[] { "Gốc toạ độ (mặt đất)", "Ngực người thi triển", "Trên đầu người thi triển", "Chân mục tiêu", "Ngực mục tiêu" }) _where.AddItem(w);
        v.AddChild(_where);
    }

    private static OptionButton Pick(Container v, List<ActorEntry> src, Action<int> on)
    {
        var ob = new OptionButton();
        ob.AddItem("(không)");
        foreach (var e in src) ob.AddItem(e.Label);
        ob.ItemSelected += i => on((int)i - 1);
        v.AddChild(ob);
        return ob;
    }

    private Node3D? LoadActor(ActorEntry e, Vector3 pos, out float scale)
    {
        scale = e.Scale;
        string path = Path.Combine(_rawDir, "models", e.Glb.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(path)) { _status.Text = "Thiếu model " + e.Glb; return null; }
        // Nạp như trong trận: bộ nạp của game giấu mặt quầng sáng đội không ảnh, nạp thô thì mặt này hiện thành tấm trắng.
        if (VLKT.Presentation.VfxSidecarLoader.LoadModelWithVfx(path) is not { } n) return null;
        n.Position = pos; n.Scale = Vector3.One * scale;
        _stage.AddChild(n);
        return n;
    }

    private ActorEntry? _casterEntry;

    private void SetCaster(ActorEntry? e)
    {
        _casterEntry = e;
        _caster?.QueueFree(); _caster = null; _anim.Clear();
        if (_dummy != null) _dummy.Visible = e == null;
        if (e == null) { RefreshCompareActors(); return; }
        _caster = LoadActor(e, Vector3.Zero, out _casterScale);
        RefreshCompareActors();
        if (_caster == null) return;
        _caster.RotationDegrees = new Vector3(0, 90, 0);
        var ap = FindPlayer(_caster);
        if (ap == null) return;
        foreach (var a in ap.GetAnimationList()) _anim.AddItem(a);
        PlayClip(_caster, _anim, "stand");
    }

    private ActorEntry? _targetEntry;

    private void SetTarget(ActorEntry? e)
    {
        _targetEntry = e;
        _targetActor?.QueueFree(); _targetActor = null;
        if (e == null) { RefreshCompareActors(); return; }
        _targetActor = LoadActor(e, TargetPos, out _targetScale);
        RefreshCompareActors();
        if (_targetActor == null) return;
        _targetActor.RotationDegrees = new Vector3(0, -90, 0);
        var ap = FindPlayer(_targetActor);
        string? st = ap?.GetAnimationList().FirstOrDefault(a => a.Contains("stand", StringComparison.OrdinalIgnoreCase));
        if (ap != null && st != null) { ap.GetAnimation(st).LoopMode = Animation.LoopModeEnum.Linear; ap.Play(st); }
    }

    private static AnimationPlayer? FindPlayer(Node n)
    {
        if (n is AnimationPlayer ap) return ap;
        foreach (var c in n.GetChildren()) { var r = FindPlayer(c); if (r != null) return r; }
        return null;
    }

    private static void PlayClip(Node3D? actor, OptionButton pick, string? preferContains = null)
    {
        var ap = actor == null ? null : FindPlayer(actor);
        if (ap == null) return;
        string? clip = preferContains != null
            ? ap.GetAnimationList().FirstOrDefault(a => a.Contains(preferContains, StringComparison.OrdinalIgnoreCase))
            : pick.ItemCount > 0 ? pick.GetItemText(pick.Selected) : null;
        if (clip == null) return;
        bool loop = preferContains == "stand";
        ap.GetAnimation(clip).LoopMode = loop ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None;
        ap.Play(clip);
        if (preferContains != null) { for (int i = 0; i < pick.ItemCount; i++) if (pick.GetItemText(i) == clip) pick.Select(i); }
    }

    /// <summary>Vị trí đặt hiệu ứng theo lựa chọn (chân/ngực/đầu của người thi triển hoặc mục tiêu); ngực = 1.2 m, đầu = 2.2 m nhân tỉ lệ model.</summary>
    private Vector3 EffectAnchor()
    {
        float lift = (float)_height.Value;
        return _where.Selected switch
        {
            1 => new Vector3(0, 1.2f * _casterScale + lift, 0),
            2 => new Vector3(0, 2.2f * _casterScale + lift, 0),
            3 => new Vector3(6, lift, 0),
            4 => new Vector3(6, 1.2f * _targetScale + lift, 0),
            _ => new Vector3(0, lift, 0),
        };
    }
}

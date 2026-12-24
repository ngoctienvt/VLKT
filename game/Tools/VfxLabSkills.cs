using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Godot;
using VLKT.Core;
using VLKT.Presentation.Vfx.Mdx;

namespace VLKT.Tools;

/// <summary>Phần kỹ năng của phòng thử hiệu ứng: thanh kỹ năng theo phái, phím tắt giống game, bảng mô tả để đối chiếu và trình phát hiệu ứng theo dữ liệu kỹ năng.</summary>
public partial class VfxLab
{
    private ContentDatabase _content = null!;
    private string _sectId = "";
    private readonly List<SkillDefinition> _sectSkills = new();
    private HBoxContainer _bar = null!;
    private RichTextLabel _desc = null!;
    private PanelContainer _descBox = null!;
    private SkillDefinition? _shown;
    private VLKT.Presentation.Vfx.SkillVfxPlayer? _player;
    private readonly Random _rng = new();
    private readonly System.Collections.Generic.Dictionary<string, string> _sectKeys = new();

    private void SetupSkillUi(CanvasLayer layer)
    {
        _desc = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false, CustomMinimumSize = new Vector2(560, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
        var descBox = _descBox = new PanelContainer { AnchorLeft = 1, AnchorRight = 1, OffsetLeft = -590, OffsetRight = -8, OffsetTop = 8, MouseFilter = Control.MouseFilterEnum.Ignore };
        descBox.AddChild(_desc);
        layer.AddChild(descBox);
        _bar = new HBoxContainer { AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 1, AnchorBottom = 1, OffsetTop = -78, OffsetBottom = -8, OffsetLeft = -430, OffsetRight = 430, GrowHorizontal = Control.GrowDirection.Both };
        layer.AddChild(_bar);
        _desc.Text = "[i]Chọn một phái ở bảng bên trái. Thanh dưới hiện kỹ năng phái đó; bấm phím tắt (Q W E R T D F G Z C…) hoặc click để thi triển. Rê chuột lên ô để xem mô tả.[/i]";
    }

    /// <summary>Chọn nhân vật ("phái:nhánh"): chỉ nạp kỹ năng của nhánh đó lên thanh dưới.</summary>
    private void SelectSect(string sectKey)
    {
        var kp = sectKey.Split(':', 2);
        string sectId = kp[0], branch = kp.Length > 1 ? kp[1] : "";
        _sectId = sectId;
        _sectSkills.Clear();
        foreach (var c in _bar.GetChildren()) c.QueueFree();
        _shown = null;
        if (sectId == "") { _desc.Text = ""; return; }
        _sectSkills.AddRange(_content.Skills.Values.Where(s => s.SectId == sectId && (branch == "" || s.Branch == "" || s.Branch == branch)).OrderBy(s => s.Slot));
        foreach (var s in _sectSkills)
        {
            var sk = s;
            var b = new Button { Text = $"{(sk.Hotkey == "" ? "·" : sk.Hotkey)}\n{Short(sk.Name)}", CustomMinimumSize = new Vector2(60, 64), Disabled = sk.IsPassive, TooltipText = sk.Name, FocusMode = Control.FocusModeEnum.None };
            b.Pressed += () => Cast(sk);
            b.MouseEntered += () => Show(sk);
            b.MouseExited += () => { if (_shown == sk) { } };
            if (sk.IsPassive) b.MouseEntered += () => Show(sk);
            _bar.AddChild(b);
        }
        string name = _content.Sects.TryGetValue(sectId, out var sd) ? sd.Name + (sd.Branches.FirstOrDefault(b => b.Id == branch) is { } bd ? " · " + bd.Name : "") : sectId;
        _desc.Text = $"[b]Phái {name}[/b] — {_sectSkills.Count} kỹ năng. Rê chuột lên ô để xem mô tả; bấm phím tắt để thi triển.";
    }

    private static string Short(string n) => n.Length <= 9 ? n : n[..8] + "…";

    private void Show(SkillDefinition s)
    {
        _shown = s;
        var sb = new StringBuilder();
        sb.AppendLine($"[b][font_size=20]{s.Name}[/font_size][/b]  [color=#ffd36b]{(s.Hotkey == "" ? (s.IsPassive ? "bị động" : "—") : "phím " + s.Hotkey)}[/color]  ({s.Id}{(s.IsTranPhai ? ", trấn phái" : "")})");
        sb.AppendLine($"[color=#9fd]Hồi chiêu {s.Cooldown:0.#}s · Nội lực {s.ManaCost:0.#} · Tầm {s.Range:0.#} m · Thi triển {s.CastTime:0.##}s[/color]");
        sb.AppendLine(s.Description.Replace("\r", ""));
        foreach (var e in s.Effects.Where(x => x.Kind.ToString() != "None").Take(3))
            sb.AppendLine($"[color=#8cf]Dữ liệu: {e.Kind}/{e.Shape} bán kính {e.Radius:0.##} m · {e.Waves} đợt × {e.Hits} đòn · cách {e.WaveInterval:0.###}s · rơi ngẫu nhiên ±{e.ScatterRadius:0.##} m · tốc đạn {e.ProjectileSpeed:0.#}[/color]");
        var v = s.Vfx;
        if (v.Channel != null) sb.AppendLine($"[color=#ffb347]Gồng đứng {v.Channel.Seconds:0.##}s (model {Or(v.Channel.Model)} gắn {v.Channel.Attach}) rồi mới phát chiêu[/color]");
        foreach (var st in v.Steps)
            sb.AppendLine($"[color=#ffb347]• {st.Kind} {Or(st.Model)}{(st.CentreModel != "" ? " + " + Or(st.CentreModel) : "")} tại {st.Anchor}{(st.From != "target" ? " từ " + st.From : "")} — sau {st.At:0.###}s{(st.Repeat > 1 ? $", lặp {st.Repeat} lần/{st.Every:0.###}s" : "")}{(st.Count > 1 ? $", {st.Count} điểm" : "")}{(st.Radius > 0 ? $", bán kính {st.Radius:0.##} m" : "")}{(st.Speed > 0 ? $", tốc độ {st.Speed:0.#} m/s, đi {st.Distance:0.#} m" : "")}{(st.Hold > 0 ? $", giữ {st.Hold:0.#}s" : "")}[/color]");
        sb.AppendLine($"[color=#f9a]VFX gốc: cast={Or(v.CastModel)} · missile={Or(v.MissileModel)} · impact={Or(v.ImpactModel)} · buff={Or(v.BuffModel)} · gắn={v.Attach} · kiểu={Or(v.Archetype)}[/color]");
        var src = s.Effects.FirstOrDefault()?.Sources;
        if (src != null && src.Count > 0) sb.AppendLine("[color=#888]Nguồn số liệu: " + string.Join("; ", src.Select(k => $"{k.Key}={k.Value}")) + "[/color]");
        _desc.Text = sb.ToString();
    }

    private static string Or(string s) => string.IsNullOrEmpty(s) ? "—" : s.Replace(".mdl", "");

    private void TryHotkey(Key k)
    {
        string name = OS.GetKeycodeString(k).ToUpperInvariant();
        var s = _sectSkills.FirstOrDefault(x => !x.IsPassive && x.Hotkey.ToUpperInvariant() == name);
        if (s != null) Cast(s);
    }

    /// <summary>Thi triển theo mã chiêu (tham số cast-id= khi quay video).</summary>
    private void CastById(string id)
    {
        if (_content.Skills.TryGetValue(id, out var s)) Cast(s);
        else _status.Text = "Không có chiêu " + id;
    }

    private MdxEffect? Spawn(string model, Vector3 at, float hold)
    {
        if (string.IsNullOrEmpty(model)) return null;
        var fx = _lib.SpawnEffect(model, hold);
        if (fx == null) { _status.Text = "Thiếu model " + model; return null; }
        _stage.AddChild(fx);
        fx.Position = at;
        return fx;
    }

    private Vector3 Chest => new(0, 1.2f * _casterScale, 0);
    /// <summary>Khoảng cách mục tiêu (mét, mặc định 6; tham số target-dist= khi quay chiêu vùng quanh người).</summary>
    private float _targetDist = 6f;
    private Vector3 TargetPos => new(_targetDist, 0, 0);

    /// <summary>Thi triển theo dữ liệu kỹ năng: cast gắn ngực người thi triển; missile giữ ở ngực (hoặc bay tới mục tiêu nếu là đạn); impact rơi từng đợt quanh mục tiêu.</summary>
    private void Cast(SkillDefinition s)
    {
        Show(s);
        EditSkill(s);
        bool customAura = false;
        if (_lib.UseOverrides && _caster != null)
            foreach (var effect in s.Effects)
                if (effect.Buff is { } buff && _ovr.Buffs.ContainsKey(buff.Id))
                {
                    WearBuffs(buff.Id, _caster, _targetActor);
                    customAura = true;
                }
        _player ??= new VLKT.Presentation.Vfx.SkillVfxPlayer(_stage, _lib);
        if (VLKT.Presentation.Vfx.SkillVfxPlayer.Handles(s))
        {
            CastWithSpec(s);
            return;
        }
        if (_caster != null) PlayClipByContains(_caster, "spell");
        var v = s.Vfx; var e = s.Effects.FirstOrDefault(x => x.Radius > 0 || x.Waves > 0);
        Vector3 chest = Chest;
        Spawn(v.CastModel, v.Attach == "ground" ? Vector3.Zero : chest, 0.5f);
        if (!customAura) Spawn(v.BuffModel, Vector3.Zero, 3f);
        int waves = Math.Max(1, e?.Waves ?? 1), hits = Math.Max(1, e?.Hits ?? 1);
        float interval = (float)(e?.WaveInterval ?? 0), scatter = (float)(e?.ScatterRadius ?? 0), delay = (float)(e?.Delay ?? 0);
        if (v.Archetype == "LinearProjectile")
        {
            var m = Spawn(v.MissileModel, chest, -1);
            float speed = (float)Math.Max(1, e?.ProjectileSpeed ?? 16), dur = TargetPos.DistanceTo(chest) / speed;
            if (m != null) { var tw = m.CreateTween(); tw.TweenProperty(m, "position", TargetPos + Vector3.Up, dur); tw.TweenCallback(Callable.From(() => m.Destroy())); }
            After(dur, () => Impact(v.ImpactModel, TargetPos, 0));
            return;
        }
        var held = Spawn(v.MissileModel, chest, -1);
        float holdFor = Math.Max(0.5f, delay);
        if (held != null) After(holdFor + waves * interval, () => { if (IsInstanceValid(held)) held.Destroy(); });
        for (int w = 0; w < waves; w++)
        {
            int wave = w;
            After(holdFor + w * interval, () => { for (int h = 0; h < hits; h++) Impact(v.ImpactModel, TargetPos, scatter); });
        }
    }

    private void Impact(string model, Vector3 centre, float scatter)
    {
        if (string.IsNullOrEmpty(model)) return;
        var p = centre;
        if (scatter > 0) { float a = (float)(_rng.NextDouble() * Math.PI * 2), r = scatter * MathF.Sqrt((float)_rng.NextDouble()); p += new Vector3(MathF.Cos(a) * r, 0, MathF.Sin(a) * r); }
        Spawn(model, p, 0);
    }

    private void After(float seconds, Action act)
    {
        if (seconds <= 0.001f) { act(); return; }
        GetTree().CreateTimer(seconds).Timeout += act;
    }

    private static void PlayClipByContains(Node3D actor, string part)
    {
        var ap = FindPlayer(actor);
        string? clip = ap?.GetAnimationList().FirstOrDefault(a => a.Contains(part, StringComparison.OrdinalIgnoreCase));
        if (ap == null || clip == null) return;
        ap.GetAnimation(clip).LoopMode = Animation.LoopModeEnum.None;
        ap.Play(clip);
    }
}

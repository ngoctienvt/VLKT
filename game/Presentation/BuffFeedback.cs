using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;
using VLKT.Presentation.Vfx;
using VLKT.Presentation.Vfx.Mdx;
using VLKT.Presentation.Vfx.Native;

namespace VLKT.Presentation;

/// <summary>Một buff đang thấy trên một người (định nghĩa để chọn hình + số giây còn lại).</summary>
public readonly record struct SeenBuff(BuffDefinition Def, double Remaining);

/// <summary>
/// Cho thấy buff / debuff trên người: lúc vừa nhận thì loé hình riêng của loại buff + icon và tên bay lên trên đầu,
/// trong lúc còn hiệu lực thì hào quang nhẹ (<see cref="BuffMotifPreset"/>). Không dựa vào sự kiện buff của trận
/// (nhiều đường gắn buff không phát sự kiện): mỗi 0,1 s so danh sách buff của từng người với lần trước.
/// Client không có danh sách buff của quái → dùng sự kiện buff từ host (<see cref="OnBuffEvent"/>).
/// </summary>
public partial class BuffFeedback : Node3D
{
    public const double PollSeconds = 0.1;
    /// <summary>Số hào quang tối đa trên một người (ưu tiên khống chế, rồi buff mới nhất).</summary>
    public const int MaxAurasHero = 3, MaxAurasOther = 2;
    /// <summary>Tổng hào quang cùng lúc trên màn hình (bãi quái đông vẫn nhẹ).</summary>
    public const int MaxAurasTotal = 48;
    public const int MaxLabels = 8;

    private sealed class Track
    {
        public BuffLook Look;
        public BuffDefinition Def = null!;
        public double LastRemaining;
        public double AppliedAt;
        public MdxEffect? Aura;
        public bool Seen;
    }

    private sealed class Person
    {
        public readonly Dictionary<string, Track> Buffs = new(StringComparer.Ordinal);
        public Node3D Actor = null!;
        public string EntityId = "";
        public bool Baseline = true;
        public bool Seen;
    }

    private readonly Dictionary<string, Person> _people = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Dictionary<string, (double expireAt, string name)>> _eventBuffs = new(StringComparer.Ordinal);
    private BuffCatalog _catalog = new(Array.Empty<SkillDefinition>());
    private BuffIcons? _icons;
    private Func<string, Node3D?> _spawnModel = _ => null;
    private Func<string, string, bool> _hasSkillArt = (_, _) => false;
    private double _clock, _acc;
    private int _auraCount, _labelCount;

    /// <summary>Tắt được trong Cài đặt: chỉ tắt hào quang kéo dài, vẫn loé + tên lúc nhận.</summary>
    public static bool ShowAuras => VLKT.UI.UiSettings.ShowBuffAuras;

    /// <param name="hasSkillArt">(entityId, buffId) → đã có model buff gốc của chiêu (SkillVfxDirector) thì không thêm hào quang.</param>
    public void Setup(ContentDatabase content, Func<string, Node3D?> spawnModel, Func<string, string, bool> hasSkillArt)
    {
        _hasSkillArt = hasSkillArt;
        _catalog = new BuffCatalog(content.Skills.Values);
        _icons = new BuffIcons(content);
        _spawnModel = spawnModel;
    }

    /// <summary>Client: host báo buff gắn lên ai (chủ yếu debuff trên quái).</summary>
    public void OnBuffEvent(BuffEventDto b)
    {
        if (!_eventBuffs.TryGetValue(b.EntityId, out var map)) _eventBuffs[b.EntityId] = map = new(StringComparer.Ordinal);
        if (!b.Applied) { map.Remove(b.BuffId); return; }
        double dur = b.Duration > 0 ? b.Duration : 3;
        map[b.BuffId] = (_clock + dur, b.BuffId);
    }

    /// <summary>Buff (theo sự kiện) còn hạn của một người, cho client.</summary>
    public IEnumerable<SeenBuff> EventBuffsOf(string entityId)
    {
        if (!_eventBuffs.TryGetValue(entityId, out var map)) yield break;
        foreach (var (id, v) in map.ToList())
        {
            if (v.expireAt <= _clock) { map.Remove(id); continue; }
            yield return new SeenBuff(_catalog.ResolveId(id), v.expireAt - _clock);
        }
    }

    /// <summary>Gọi mỗi khung; trả true khi tới nhịp quét (lúc đó gọi <see cref="Observe"/> cho từng người rồi <see cref="EndPass"/>).</summary>
    public bool BeginPass(double delta)
    {
        _clock += delta;
        _acc += delta;
        if (_acc < PollSeconds) return false;
        _acc = 0;
        foreach (var p in _people.Values) p.Seen = false;
        return true;
    }

    /// <summary>Danh sách buff hiện có của một người. <paramref name="isLocalHero"/>: nhân vật mình (hiện tên cả buff, nhiều hào quang hơn).</summary>
    /// <param name="debuffsOnly">Quái: chỉ hiện debuff (buff của quái như hào quang Tinh Anh đã có hình riêng).</param>
    public void Observe(string entityId, Node3D actor, IEnumerable<SeenBuff> buffs, bool isLocalHero, bool showNames, bool debuffsOnly = false)
    {
        if (!IsInstanceValid(actor)) return;
        if (!_people.TryGetValue(entityId, out var person) || person.Actor != actor)
        {
            if (person != null) Drop(person);
            _people[entityId] = person = new Person { Actor = actor, EntityId = entityId };
        }
        person.Seen = true;
        foreach (var t in person.Buffs.Values) t.Seen = false;

        foreach (var sb in buffs)
        {
            var def = _catalog.Resolve(sb.Def);
            var look = BuffLooks.For(def);
            if (!look.Visible || debuffsOnly && !look.IsDebuff) continue;
            if (!person.Buffs.TryGetValue(def.Id, out var tr))
            {
                person.Buffs[def.Id] = tr = new Track { Look = look, Def = def, LastRemaining = sb.Remaining, AppliedAt = _clock };
                if (!person.Baseline) Burst(person, tr, isLocalHero, showNames);
            }
            else if (sb.Remaining > tr.LastRemaining + 0.75)
            {
                // Dùng lại / làm mới buff: loé lại (không dựng lại hào quang).
                tr.AppliedAt = _clock;
                Burst(person, tr, isLocalHero, showNames);
            }
            tr.LastRemaining = sb.Remaining;
            tr.Seen = true;
        }

        foreach (var (id, tr) in person.Buffs.ToList())
            if (!tr.Seen) { EndAura(tr); person.Buffs.Remove(id); }
        person.Baseline = false;
        RefreshAuras(person, isLocalHero ? MaxAurasHero : MaxAurasOther);
    }

    public void EndPass()
    {
        foreach (var (id, p) in _people.ToList())
            if (!p.Seen || !IsInstanceValid(p.Actor)) { Drop(p); _people.Remove(id); }
    }

    private void Drop(Person p)
    {
        foreach (var t in p.Buffs.Values) EndAura(t);
        p.Buffs.Clear();
    }

    private void EndAura(Track t)
    {
        if (t.Aura == null) return;
        if (IsInstanceValid(t.Aura)) t.Aura.Destroy();
        t.Aura = null;
        _auraCount = Math.Max(0, _auraCount - 1);
    }

    private void RefreshAuras(Person p, int max)
    {
        var want = ShowAuras
            ? p.Buffs.Values.Where(t => t.Look.HasAura && !_hasSkillArt(p.EntityId, t.Def.Id))
                .OrderByDescending(t => t.Look.Priority).ThenByDescending(t => t.AppliedAt).Take(max).ToHashSet()
            : new HashSet<Track>();
        foreach (var t in p.Buffs.Values)
        {
            if (t.Aura != null && !IsInstanceValid(t.Aura)) { t.Aura = null; _auraCount = Math.Max(0, _auraCount - 1); }
            if (!want.Contains(t)) { EndAura(t); continue; }
            if (t.Aura != null || _auraCount >= MaxAurasTotal) continue;
            t.Aura = MakeEffect(p.Actor, t.Look, burst: false);
            if (t.Aura != null) _auraCount++;
        }
    }

    /// <summary>Chiều cao người (m): thanh máu trên đầu nằm ngay trên đỉnh model.</summary>
    private static float HeightOf(Node3D actor)
    {
        if (actor.GetNodeOrNull<Node3D>(OverheadHpBar.NodeName) is { } bar)
        {
            float h = bar.GlobalPosition.Y - actor.GlobalPosition.Y - 0.25f;
            if (h > 0.6f) return h;
        }
        return 2.1f;
    }

    private MdxEffect? MakeEffect(Node3D actor, BuffLook look, bool burst)
    {
        float h = HeightOf(actor);
        Node3D content;
        Action<float>? tick;
        // Choáng giữ hình gốc của WC3 (ThunderclapTarget: sao quay trên đầu) như trước.
        if (!burst && look.Motif == BuffMotif.Stun && _spawnModel("ThunderclapTarget") is { } stars)
        {
            content = new Node3D { Name = "buff_stun" };
            content.AddChild(stars);
            stars.Position = new Vector3(0, h + 0.1f, 0);
            VfxModelLibrary.PlayFirstAnimation(stars);
            tick = null;
        }
        else
        {
            var preset = new BuffMotifPreset(look, h, burst);
            content = new Node3D { Name = (burst ? "buff_burst_" : "buff_aura_") + look.Motif };
            content.AddChild(preset.Root);
            tick = preset.Tick;
        }
        var fx = MdxEffect.Custom(content, burst ? BuffMotifPreset.BurstLife : -1f, burst ? BuffMotifPreset.BurstLife : 1f, tick);
        actor.AddChild(fx);
        return fx;
    }

    private void Burst(Person p, Track t, bool isLocalHero, bool showNames)
    {
        MakeEffect(p.Actor, t.Look, burst: true);
        if (showNames || isLocalHero) ShowName(p.Actor, t);
    }

    /// <summary>Icon + tên buff bay lên trên đầu (xanh = có lợi, đỏ = bất lợi).</summary>
    private void ShowName(Node3D actor, Track t)
    {
        if (_labelCount >= MaxLabels || string.IsNullOrWhiteSpace(t.Def.Name)) return;
        float h = HeightOf(actor);
        var root = new Node3D { Name = "BuffName", TopLevel = true };
        AddChild(root);
        root.GlobalPosition = actor.GlobalPosition + Vector3.Up * (h + 0.55f);
        var tint = BuffMotifPreset.TintFor(t.Look).Lerp(Colors.White, 0.45f);
        var lbl = new Label3D
        {
            Text = (t.Look.IsDebuff ? "▼ " : "▲ ") + t.Def.Name, Modulate = t.Look.IsDebuff ? new Color(1f, 0.55f, 0.5f).Lerp(tint, 0.35f) : tint,
            FontSize = 30, OutlineSize = 8, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, FixedSize = true,
            PixelSize = FloatingTextPool.ScreenTextPixelSize, Shaded = false, HorizontalAlignment = HorizontalAlignment.Left,
            Position = new Vector3(0, 0, 0), Offset = new Vector2(20, 0),
        };
        root.AddChild(lbl);
        if (_icons != null && VLKT.UI.UiAssets.Load(_icons.For(t.Def) ?? "") is { } tex)
        {
            var icon = new Sprite3D
            {
                Texture = tex, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, FixedSize = true, Shaded = false,
                // Icon WC3 64 px → ~30 px trên màn như chữ.
                PixelSize = FloatingTextPool.ScreenTextPixelSize * 30f / Math.Max(16, tex.GetHeight()) * 1.75f,
                Offset = new Vector2(-tex.GetWidth() * 0.5f, 0), RenderPriority = 1,
            };
            root.AddChild(icon);
        }
        _labelCount++;
        float y0 = root.GlobalPosition.Y;
        var tw = root.CreateTween().SetParallel();
        tw.TweenProperty(root, "global_position:y", y0 + 1.0f, 1.6).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        foreach (var c in root.GetChildren())
        {
            if (c is GeometryInstance3D g) tw.TweenProperty(g, "transparency", 1f, 0.45).SetDelay(1.15);
            if (c is Label3D l) tw.TweenProperty(l, "outline_modulate:a", 0f, 0.45).SetDelay(1.15);
        }
        tw.Chain().TweenCallback(Callable.From(() => { _labelCount = Math.Max(0, _labelCount - 1); root.QueueFree(); }));
    }
}

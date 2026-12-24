using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core.Wiki;

namespace VLKT.Core;

/// <summary>Một chiêu boss đã diễn giải: hình dạng, hậu quả khi trúng và cách né. Mọi số lấy từ dữ liệu chiêu đang chạy.</summary>
/// <param name="HitScale">Sát thương mỗi lần trúng = công kích boss × số này (chưa trừ phòng thủ, chưa Cuồng Bạo). 0 = chiêu không gây sát thương.</param>
/// <param name="Dangers">Hậu quả ngoài sát thương: khống chế, mất % sinh lực, trúng độc...</param>
public sealed record BossMove(string Slot, string Title, double Cooldown, string What, double HitScale, bool Internal, bool RageScales,
    IReadOnlyList<string> Dangers, string Avoid);

/// <summary>Dịch hiệu ứng chiêu boss sang câu dễ hiểu. Phân loại theo hình dạng, không theo mã boss hay mã chiêu.</summary>
public static class BossMoveText
{
    private enum Form { Support, Trap, Vanish, Dash, Pull, Homing, Split, Converge, Scatter, Spiral, Spread, Fan, Volley, Bolt, March, Rain, Zone, Blast, Burst, Pulse, Mark }

    private static string Num(double v) => WikiContext.Num(Math.Round(v, 1));

    public static IReadOnlyList<BossMove> Of(MobSkillKitDef? kit)
    {
        var moves = new List<BossMove>();
        if (kit == null) return moves;
        void Add(SkillDefinition? s, string slot) { if (s != null && Describe(s, slot) is { } m) moves.Add(m); }
        Add(kit.Instant, "Tức thì");
        Add(kit.Line, "Theo hướng");
        Add(kit.Point, "Nhắm vị trí");
        Add(kit.Attack, "Đòn đánh");
        return moves;
    }

    private static BossMove? Describe(SkillDefinition s, string slot)
    {
        var top = s.Effects.Where(e => e.Enabled).ToList();
        if (top.Count == 0) return null;
        var all = Flatten(top).ToList();
        var lead = top.FirstOrDefault(e => e.Trap != null) ?? top.FirstOrDefault(IsHit) ?? all.FirstOrDefault(IsHit) ?? top[0];
        // Đòn đầu có thể chỉ để mở đường; đòn mạnh nhất có khi nằm ở OnEnd / OnWave / OnHit.
        var strong = all.Where(IsHit).OrderByDescending(e => e.StatScale).FirstOrDefault();
        var form = FormOf(top, lead, slot);
        var (title, what) = Shape(form, top, lead);
        double wait = Warning(lead);
        if (wait >= 0.3 && form is (Form.Blast or Form.Burst)) what += $" Nổ sau {Num(wait)} giây.";
        if (top.Any(e => e.Kind == SkillEffectKind.Dash && e.DashDistance == 0 && e.DashJumpHeight > 0)) what = "Boss nhảy bổng lên rồi dậm xuống. " + what;
        return new BossMove(slot, title, s.Cooldown, what, strong?.StatScale ?? 0, strong?.DamageKind == DamageKind.Internal,
            strong is { IgnoreRage: false }, DangersOf(all), slot == "Đòn đánh" ? ProcAvoid(form, lead) : AvoidText(form, lead));
    }

    public static IEnumerable<SkillEffectDef> Flatten(IEnumerable<SkillEffectDef> effects)
        => effects.Where(e => e.Enabled).SelectMany(e => new[] { e }.Concat(Flatten(e.OnHit)).Concat(Flatten(e.OnWave)).Concat(Flatten(e.OnEnd)));

    private static bool IsHit(SkillEffectDef e) => e.TargetTeam == TargetTeam.Enemy
        && (e.Kind is SkillEffectKind.Damage or SkillEffectKind.AoE or SkillEffectKind.Projectile || e.Kind == SkillEffectKind.Dash && e.DashDamages);

    /// <summary>Thời gian từ lúc boss ra chiêu tới lần nổ đầu.</summary>
    private static double Warning(SkillEffectDef e) => Math.Max(e.Delay, e.ScatterImpactDelay);

    /// <summary>Các hướng (độ) mà chiêu bắn ra cùng lúc.</summary>
    private static List<double> Angles(List<SkillEffectDef> top, SkillEffectDef lead)
        => lead.SpreadEven ? Enumerable.Range(0, Math.Max(1, lead.Waves)).Select(i => i * 360.0 / Math.Max(1, lead.Waves)).ToList()
            : top.Where(e => e.Shape == lead.Shape && IsHit(e))
                .SelectMany(e => e.BranchAnglesDeg.DefaultIfEmpty(0).Select(b => ((b + e.WaveAngleDeg) % 360 + 360) % 360)).Distinct().Order().ToList();

    /// <summary>Góc phủ của các hướng: 360 trừ khe trống lớn nhất. Từ 240 trở lên thì không còn phía nào an toàn.</summary>
    private static double Coverage(IReadOnlyList<double> angles)
        => angles.Count < 2 ? 0 : 360 - angles.Select((a, i) => i + 1 < angles.Count ? angles[i + 1] - a : angles[0] + 360 - a).Max();

    private static Form FormOf(List<SkillEffectDef> top, SkillEffectDef lead, string slot)
    {
        if (top.Any(e => e.Kind == SkillEffectKind.Trap) || lead.Trap != null) return Form.Trap;
        if (!IsHit(lead)) return Form.Support;
        if (top.Any(e => e.Buff is { SuspendsBearer: true })) return Form.Vanish;
        if (top.Any(e => e.Kind == SkillEffectKind.Dash && e.DashDistance > 0)) return Form.Dash;
        if (lead.HomingSpeed > 0) return Form.Homing;
        if (lead.PullStopDistance != null || lead.KnockbackDistance < 0) return Form.Pull;
        if (lead.Shape == SkillShape.Single) return Form.Mark;
        if (lead.Shape is SkillShape.Line or SkillShape.Cone)
        {
            if (lead.ProbeRange > 0) return Form.Split;
            if (lead.RingRadius > 0 || lead.RandomBranchAngleRangesDeg.Count > 0) return Form.Converge;
            if (lead.RandomOriginFromCaster || lead.RandomOriginSquareHalf > 0) return Form.Scatter;
            var angles = Angles(top, lead);
            if (Coverage(angles) >= 240) return Form.Spread;
            if (angles.Count >= 2) return Form.Fan;
            bool turns = lead.VolleyRotationsDeg.Count > 1 && lead.VolleyRotationsDeg.Max() - lead.VolleyRotationsDeg.Min() >= 180;
            return turns || lead.LaunchFacingJitterDeg >= 90 ? Form.Spiral : lead.Waves > 1 ? Form.Volley : Form.Bolt;
        }
        if (lead.WaveAdvance > 0) return Coverage(Angles(top, lead)) >= 240 ? Form.Spread : Form.March;
        if (lead.ScatterSquareHalf > 0 || lead.ScatterRect.Count > 0) return Form.Rain;
        bool around = lead.Shape == SkillShape.SelfCircle || lead.FollowCaster || slot == "Tức thì" && lead.CenterForward == 0;
        if (lead.Waves > 1) return around ? Form.Pulse : Form.Zone;
        return around ? Form.Burst : Form.Blast;
    }

    private static (string Title, string What) Shape(Form f, List<SkillEffectDef> top, SkillEffectDef e)
    {
        // Đòn dẫn đường có bán kính gần 0; vụ nổ thật nằm trong OnWave.
        double radius = e.Radius >= 0.1 ? e.Radius : e.OnWave.Where(IsHit).Select(x => x.Radius).DefaultIfEmpty(0).Max();
        string r = Num(radius), len = Num(e.Length > 0 ? e.Length + e.MissileStartOffset : 0);
        string beat = e.Waves > 1 ? $"{e.Waves} nhịp, cách nhau {Num2(e.WaveInterval)} giây" : "một nhịp";
        string shots = e.WaveInterval > 0 ? $"{e.Waves} viên, cách nhau {Num2(e.WaveInterval)} giây" : $"{e.Waves} viên cùng lúc";
        string rounds = e.Waves > 1 && !e.SpreadEven && e.WaveAdvance == 0 ? $" Bắn {e.Waves} loạt, cách nhau {Num2(e.WaveInterval)} giây." : "";
        string curve = e.TurnPerStepDeg != 0 ? " Đạn bay cong." : "";
        double reach = e.WaveAdvance * e.Waves + radius;
        int rays = Angles(top, e).Count;
        return f switch
        {
            Form.Support => SupportText(top),
            Form.Trap => ("Đặt bẫy", $"Đặt bẫy ngay chỗ boss đứng, tồn tại {Num(e.Trap?.Lifetime ?? 0)} giây. Ai lại gần {Num(e.Trap?.TriggerRadius ?? 0)} m thì bẫy nổ, trúng cả vùng {r} m."),
            Form.Vanish => ("Ẩn thân", $"Boss biến mất và bất tử {Num(top.Max(x => x.Buff?.Duration ?? 0))} giây, rồi hiện ra ngay trên người một người chơi trong {r} m."),
            Form.Homing => ("Đạn đuổi", e.HomingRandomTargetRadius > 0 ? $"{(e.Waves > 1 ? shots + ", đạn" : "Đạn")} đuổi theo người chơi ngẫu nhiên và nổ khi chạm." : "Đạn đuổi theo mục tiêu và nổ khi chạm."),
            Form.Split => ("Đạn tách tia", $"Một viên bay thẳng tối đa {Num(e.ProbeRange)} m, chạm người đầu tiên thì tách thành {rays} tia xoè tới trước, mỗi tia dài {len} m."),
            Form.Converge => ("Đạn dồn về tâm", $"{shots}, xuất phát quanh một vòng tròn rồi bay dồn vào giữa."),
            Form.Scatter => ("Màn đạn", $"{shots}, xuất phát ngẫu nhiên quanh boss, mỗi viên bay {len} m."),
            Form.Spiral => ("Xoáy đạn", $"{shots}, hướng bắn quét vòng quanh boss, bay xa {len} m."),
            Form.Dash => ("Lao tới", $"Boss lao tối đa {Num(top.Max(x => x.Kind == SkillEffectKind.Dash ? x.DashDistance : 0))} m về phía mục tiêu và đánh những ai ở gần đường lao hoặc điểm dừng."),
            Form.Pull => ("Lôi kéo", e.Shape == SkillShape.Single ? "Lôi một người về sát boss."
                : e.Shape == SkillShape.Line ? $"Lôi mọi người trên đường thẳng dài {len} m." : $"Dời mọi người trong {r} m tới chỗ khác quanh boss."),
            Form.Spread => ("Toả ra mọi hướng", $"{rays} tia toả ra quanh boss, xa {(e.WaveAdvance > 0 ? Num(reach) : len)} m.{rounds}{curve}"),
            Form.Fan => ("Quạt nhiều tia", $"{rays} tia xoè về phía mục tiêu, mỗi tia dài {len} m, rộng {Num(e.LineWidth)} m.{rounds}{curve}"),
            Form.Volley => ("Bắn liên tiếp", $"{shots}, bay về phía mục tiêu, xa {len} m."),
            Form.Bolt when e.LateralOffsets.Count > 1 => ("Bắn song song", $"{e.LateralOffsets.Count} đường đạn song song, mỗi đường dài {len} m, rộng {Num(e.LineWidth)} m."),
            Form.Bolt => ("Bắn thẳng", $"Một đường thẳng dài {len} m, rộng {Num(e.LineWidth)} m."),
            Form.March => ("Nổ nối tiếp", $"{(rays > 1 ? $"{rays} chuỗi" : "Một chuỗi")} vụ nổ{(radius > 0 ? $" bán kính {r} m" : "")} tiến dần ra xa, tổng cộng khoảng {Num(reach)} m."),
            Form.Rain => ("Mưa nổ", $"{Math.Max(1, e.Waves)} vụ nổ bán kính {r} m rơi ngẫu nhiên trong một vùng rộng."),
            Form.Zone => ("Vùng nguy hiểm", $"Vùng bán kính {r} m tại chỗ mục tiêu đứng, {beat}."),
            Form.Blast => ("Nổ tại chỗ mục tiêu", $"Vùng bán kính {r} m tại chỗ mục tiêu đứng."),
            Form.Burst => ("Nổ quanh boss", $"Trúng mọi người trong {r} m quanh boss."),
            Form.Pulse => ("Nổ liên hồi quanh boss", $"Vùng {r} m quanh boss, {beat}."),
            _ => ("Đánh dấu một người", e.Waves > 1 ? $"Bám theo một người, {beat}." : "Trúng thẳng một người."),
        };
    }

    private static string Num2(double v) => WikiContext.Num(v);

    private static (string, string) SupportText(List<SkillEffectDef> top)
    {
        if (top.FirstOrDefault(e => e.HealPctMaxHp > 0) is { } heal) return ("Hồi máu", $"Boss hồi ngay {Num(heal.HealPctMaxHp * 100)}% sinh lực tối đa.");
        if (top.FirstOrDefault(e => e.Buff != null)?.Buff is not { } b) return ("Trợ lực", "Boss tự trợ lực.");
        var parts = b.Modifiers.Select(m => m.Stat switch
        {
            StatKey.TangStNgoaiPct or StatKey.TangStNoiPct => $"sát thương ×{Num(1 + m.Value)}",
            StatKey.NgoaiPhong or StatKey.NoiPhong => $"phòng thủ +{WikiContext.N((long)m.Value)}",
            StatKey.NeTranh => "gần như né hết đòn",
            StatKey.ChinhXac => "đánh gần như không trượt",
            StatKey.KhangDocPct => $"kháng độc +{Num(m.Value * 100)}%",
            _ => "",
        }).Where(t => t.Length > 0).Distinct();
        return ("Tự cường hoá", $"Trong {Num(b.Duration)} giây: {string.Join(", ", parts)}.");
    }

    private static List<string> DangersOf(List<SkillEffectDef> all)
    {
        var d = new List<string>();
        foreach (var e in all.Where(IsHit))
        {
            foreach (var b in e.HitBuffs.Concat(e.Buff is { IsDebuff: true } own ? new[] { own } : Array.Empty<BuffDefinition>()))
                foreach (ControlStatus c in Enum.GetValues<ControlStatus>())
                    if (c != ControlStatus.None && (b.Control & c) != 0) d.Add($"{WikiBuilder.ControlName(c)} {Num(b.Duration)} giây");
            foreach (var m in e.HitBuffs.SelectMany(b => b.Modifiers))
                if (m.Stat is StatKey.TakeExtraNgoaiPct or StatKey.TakeExtraNoiPct && m.Value > 0) d.Add($"Chịu thêm {Num(m.Value * 100)}% sát thương");
            if (e.StunSeconds > 0) d.Add($"Choáng {Num(e.StunSeconds)} giây");
            if (e.TargetHpLossPct > 0) d.Add($"Mất {Num(e.TargetHpLossPct * 100)}% sinh lực hiện có" + (e.Waves > 1 ? " mỗi nhịp" : ""));
            if (e.PostDamageHpLossPct > 0) d.Add($"Mất thêm {Num(e.PostDamageHpLossPct * 100)}% sinh lực còn lại");
            if (e.TargetManaLossPct > 0) d.Add(e.TargetManaLossPct >= 1 ? "Mất hết nội lực" : $"Mất {Num(e.TargetManaLossPct * 100)}% nội lực hiện có");
            if (e.KnockbackDistance > 0 && e.KnockbackChancePct > 0) d.Add($"Đẩy lùi {Num(e.KnockbackDistance)} m");
            if (e.KnockbackDistance < 0 || e.PullStopDistance != null) d.Add("Bị lôi đi");
        }
        foreach (var e in all.Where(IsHit).SelectMany(e => e.OnHit).Where(e => e.Enabled && e.Shape == SkillShape.Single && e.StatScale > 0))
            d.Add($"{(e.DamageKind == DamageKind.Poison ? "Trúng độc" : "Mất máu dần")} {Math.Max(1, e.Waves)} nhịp");
        return d.Distinct().ToList();
    }

    private static string ProcAvoid(Form f, SkillEffectDef e) => "Đi kèm mỗi đòn đánh thường. " + (f switch
    {
        Form.Blast or Form.Zone => $"Đừng đứng trong {Num(e.Radius)} m quanh người đang bị boss đánh.",
        Form.Burst or Form.Pulse => $"Ai không giữ boss thì đứng xa hơn {Num(e.Radius)} m.",
        Form.Mark or Form.Homing => "Chỉ trúng người đang bị đánh, người giữ boss cần sinh lực cao.",
        _ => "Đừng đứng cùng hướng với người đang bị boss đánh.",
    });

    private static string AvoidText(Form f, SkillEffectDef e) => f switch
    {
        Form.Vanish => $"Hồi đầy sinh lực trong lúc boss biến mất, hoặc chạy xa hơn {Num(e.Radius)} m.",
        Form.Homing => "Đạn bám theo bạn. Chạy xa khỏi đồng đội để không ai trúng lây.",
        Form.Split => "Đừng đứng sau lưng người gần boss nhất. Người đứng đầu bước ngang để đạn bay qua.",
        Form.Converge => "Rời khỏi tâm vòng tròn, lách qua khe giữa hai viên đạn.",
        Form.Scatter => "Đi ngang liên tục, tránh đứng ngay trước mặt boss.",
        Form.Spiral => $"Đi vòng quanh boss cùng chiều quét, hoặc lùi quá {Num(e.Length + e.MissileStartOffset)} m.",
        Form.Support => e.HealPctMaxHp > 0 ? "Không né được, dồn sát thương để bù phần boss hồi." : "Giữ khoảng cách và để dành chiêu mạnh tới khi hiệu ứng hết.",
        Form.Trap => "Không đi vào chỗ boss vừa đặt bẫy. Kéo boss ra chỗ khác để đánh.",
        Form.Dash => "Bước ngang khỏi đường lao, đừng lùi thẳng.",
        Form.Pull => "Khó né khi đang ở trong tầm. Giữ sinh lực cao trước khi boss hồi chiêu này.",
        Form.Spread => $"Đứng xa để khe giữa các tia rộng hơn, rồi lách vào khe{(e.Length > 0 && e.WaveAdvance == 0 ? $", hoặc lùi quá {Num(e.Length + e.MissileStartOffset)} m" : "")}.",
        Form.Fan => "Vòng sang bên hông hoặc ra sau lưng boss. Đứng sát boss dễ trúng nhiều tia cùng lúc.",
        Form.Volley => "Bước ngang liên tục, đừng chạy thẳng theo đường đạn.",
        Form.Bolt => "Bước ngang sang bên khi boss quay về phía bạn.",
        Form.March => "Chạy ngang khỏi đường nổ. Vụ nổ đi từ boss ra xa nên lùi thẳng vẫn trúng.",
        Form.Rain => "Di chuyển liên tục, tránh chỗ có dấu hiệu sắp nổ.",
        Form.Zone => $"Chạy ra khỏi vùng ngay, đừng đứng lại chịu hết {e.Waves} nhịp.",
        Form.Blast => Warning(e) >= 0.3 ? $"Rời chỗ đang đứng trong {Num(Warning(e))} giây." : "Nổ gần như tức thì. Di chuyển liên tục khi boss sắp hồi chiêu.",
        Form.Burst => $"Lùi quá {Num(e.Radius)} m khỏi boss khi chiêu sắp hồi.",
        Form.Pulse => $"Lùi quá {Num(e.Radius)} m khỏi boss, đợi hết nhịp rồi vào lại.",
        _ => "Không né được bằng di chuyển. Giữ sinh lực cao và chuẩn bị hồi máu.",
    };
}

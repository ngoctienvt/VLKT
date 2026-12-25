#if DEBUG
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using VLKT.Core;

namespace VLKT.Net;

public partial class CoopNetworkManager
{
    /// <summary>Đặt số liệu mẫu để chụp giao diện bảng DPS.</summary>
    internal void PreviewBossMeters(IReadOnlyList<BossMeterDto> meters)
    {
        BossMeters = meters;
        OnBossMetersChanged?.Invoke();
    }

    /// <summary>In số liệu mỗi lần đổi, để so máy chủ với máy khách.</summary>
    internal void PrintBossMeters(string side) =>
        OnBossMetersChanged += () => GD.Print($"[MeterNet] {side} {BossMeterDto.Serialize(BossMeters)}");

    /// <summary>host-dedicated boss-meter-net: chờ một khách vào phòng, đưa vào ải, đánh rồi hạ boss; dòng cuối hai bên phải giống nhau.</summary>
    internal async void RunBossMeterHostSmoke()
    {
        async Task Wait(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
        PrintBossMeters("host");
        PlayerSession? guest = null;
        for (int i = 0; i < 80 && guest == null; i++) { await Wait(0.25); guest = Sessions.Values.FirstOrDefault(s => s.PeerId != 1); }
        if (guest == null) { GD.Print("[MeterNet] không có khách"); GetTree().Quit(1); return; }
        await Wait(1);
        guest.IsDebugTestMode = true;
        GD.Print("[MeterNet] " + ActionStartDungeon(guest.PeerId, "tan_lang", 0));
        var boss = AliveDungeonBoss();
        if (boss == null) { GetTree().Quit(1); return; }
        for (int i = 0; i < 6; i++)
        {
            Combat!.Sink.Apply(guest.Entity, boss, 100 + i, "", tag: new DamageTag(DamageOrigin.Skill, "con_lon_01", ElementMult: 1.25));
            await Wait(0.5);
        }
        Combat!.Sink.Apply(guest.Entity, boss, 1e15, "");
        await Wait(2);
        GetTree().Quit(0);
    }

    /// <summary>
    /// boss-meter-smoke: đánh boss phụ bản thật bằng đánh thường, kỹ năng, cương thi và Hiệp Khách; tổng bảng phải bằng số máu boss mất.
    /// Sau đó hạ boss (bảng đứng yên), vào phụ bản khác (bảng xoá) và để boss biến mất (dừng, không tính là hạ).
    /// </summary>
    internal async Task<bool> RunBossMeterSmoke(PlayerSession hero)
    {
        bool ok = true;
        void Check(string name, bool pass) { ok &= pass; GD.Print($"[MeterSmoke] {(pass ? "PASS" : "FAIL")} {name}"); }
        async Task Wait(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
        bool Has(DamageOrigin origin) => BossMeters[^1].Players.Any(p => p.PlayerId == hero.PlayerId && p.Sources.Any(s => s.Tag.Origin == origin));

        EnsureCombatWorld();
        hero.IsDebugTestMode = true;
        var e = hero.Entity;
        GD.Print("[MeterSmoke] " + ActionStartDungeon(hero.PeerId, "tan_lang", 0));
        Check("mới vào ải thì chưa có bảng", BossMeters.Count == 0);
        var boss = AliveDungeonBoss()!;
        boss.BaseStats.MaxHp = boss.CurrentHp = 1e12;
        boss.BaseStats.NeTranh = 0;
        foreach (var id in Mobs.Keys.Where(k => k.StartsWith("dg_mob_")).ToList()) Mobs.Remove(id);

        double healed = 0, last = boss.CurrentHp;
        void Follow() { if (boss.CurrentHp > last) healed += boss.CurrentHp - last; last = boss.CurrentHp; }
        async Task Fight(double seconds)
        {
            for (double t = 0; t < seconds; t += 0.05)
            {
                (e.X, e.Z) = (boss.X + 1.5, boss.Z);
                e.BaseStats.MaxHp = e.CurrentHp = 1e12;
                e.CurrentMp = e.BaseStats.MaxMp = 1e9;
                await Wait(0.05);
                Follow();
            }
        }

        hero.AutoAttackTargetMobId = boss.Id;
        await Fight(3);
        foreach (var skill in Content.Skills.Values.Where(s => s.Id.StartsWith("ngu_doc_")))
        {
            e.SkillLevels[skill.Id] = 1;
            e.SkillCooldowns.Clear();
            e.ActionLockTimer = 0;
            Combat!.TryCast(e, skill, boss, boss.X, boss.Z, out _, out _);
            await Fight(0.2);
        }
        var type = CuongThiData.ByTier(1)!;
        if (Combat!.PetOf(e, "cuong_thi") == null)
        {
            var pet = CuongThiRules.Build(type, e, 1, "smoke_pet");
            (pet.X, pet.Z) = (boss.X - 1, boss.Z);
            Combat.Register(pet);
            Combat.Summons.Add(pet);
        }
        await Fight(6);
        Follow();
        SendBossMeters();
        var m = BossMeters.Single();
        double lost = 1e12 + healed - boss.CurrentHp;
        foreach (var p in m.Players)
            foreach (var s in p.Sources) GD.Print($"[MeterSmoke]   {p.Name} | {s.Tag} | {s.Damage:N1}");
        Check($"tổng bảng {m.TotalDamage:N2} = máu boss mất {lost:N2}", Math.Abs(m.TotalDamage - lost) < 1);
        Check("có đánh thường", Has(DamageOrigin.BasicAttack));
        Check("có kỹ năng", Has(DamageOrigin.Skill));
        Check("có cương thi", Has(DamageOrigin.Pet));
        Check($"đang đo ({m.Seconds:0.0}s)", !m.Ended && m.Seconds > 5);

        int kills = 0;
        Combat.Sink.OnKilled += (_, v, _) => { if (v == boss) kills++; };
        Combat.Sink.Apply(e, boss, 1e15, "");
        var final = BossMeters.Single();
        Check("hạ boss thì chốt bảng", final is { Ended: true, Killed: true } && kills == 1);
        Check("đòn cuối không tính dư", Math.Abs(final.TotalDamage - (1e12 + healed)) < 1);
        await Wait(1.5);
        Check("bảng giữ nguyên sau khi boss chết", BossMeters.Single().Seconds == final.Seconds);

        // Lương Sơn Bạc ải 7: Lý Quỳ rồi Lỗ Trí Thâm.
        ActionLeaveDungeon(hero.PeerId);
        Check("về thành vẫn xem lại được", BossMeters.Count == 1);
        ActionStartDungeon(hero.PeerId, "luong_son_bac", 6);
        Check("vào phụ bản mới thì xoá", BossMeters.Count == 0);
        for (double t = 0; t < 50; t += 0.5) TickDungeonMechanics(0.5);
        var first = AliveDungeonBoss()!;
        Combat.Sink.Apply(e, first, 1e15, "");
        for (double t = 0; t < 2; t += 0.5) TickDungeonMechanics(0.5);
        var second = Mobs.Values.First(x => x.entity.IsAlive && x.entity.Id.StartsWith(DungeonBossPrefix)).entity;
        Check("boss sau ra nhưng chưa bị đánh thì bảng cũ còn", BossMeters.Single().Killed);
        Combat.Sink.Apply(e, second, 123, "");
        SendBossMeters();
        Check($"đánh boss sau thì đo lại từ 0 ({BossMeters[^1].TotalDamage})", BossMeters.Single().TotalDamage == 123);
        ActionLeaveDungeon(hero.PeerId);
        Check("rời ải giữa trận thì dừng, không tính là hạ", BossMeters.Single() is { Ended: true, Killed: false });

        // Thái Hư không có boss: cả đợt quái của ải là một bảng, ải sau đo lại từ đầu.
        List<CombatEntity> Wave() => Mobs.Values.Select(x => x.entity).Where(x => x.IsAlive && x.Id.StartsWith("dg_mob_")).ToList();
        ActionStartDungeon(hero.PeerId, "thai_hu", 0);
        Check("vào Thái Hư thì chưa có bảng", BossMeters.Count == 0);
        var wave = Wave();
        double waveHp = wave.Sum(x => x.CurrentHp);
        Combat.Sink.Apply(e, wave[0], 100, "");
        Combat.Sink.Apply(e, wave[1], 50, "");
        SendBossMeters();
        Check($"hai con quái chung một bảng ({BossMeters.Single().BossName}: {BossMeters.Single().TotalDamage})",
            BossMeters.Single() is { TotalDamage: 150, Ended: false } && BossMeters.Single().BossName.EndsWith("[Quái Ải 1]"));
        foreach (var x in wave) Combat.Sink.Apply(e, x, 1e15, "");
        var waveMeter = BossMeters.Single();
        Check($"dọn hết đợt thì chốt bảng, tổng {waveMeter.TotalDamage:N0} = máu cả đợt {waveHp:N0}",
            waveMeter is { Ended: true, Killed: true } && Math.Abs(waveMeter.TotalDamage - waveHp) < 1);
        for (double t = 0; t < 15 && ActiveDungeon!.CurrentStageIndex == 0; t += 0.5) await Wait(0.5);
        Check("ải 2 chưa đánh thì bảng ải 1 còn", BossMeters.Single().Killed);
        Combat.Sink.Apply(e, Wave()[0], 77, "");
        SendBossMeters();
        Check("đánh ải 2 thì đo lại từ 0", BossMeters.Single() is { TotalDamage: 77 } && BossMeters.Single().BossName.EndsWith("[Quái Ải 2]"));
        ActionLeaveDungeon(hero.PeerId);
        Check("rời Thái Hư giữa đợt thì dừng, không tính là hạ", BossMeters.Single() is { Ended: true, Killed: false });
        return ok;
    }
}
#endif

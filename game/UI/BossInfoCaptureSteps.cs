#if DEBUG
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Chụp cẩm nang boss khi chọn boss: ải có cơ chế riêng, lúc Cuồng Bạo, cuộn xuống cuối bảng, thu gọn, bỏ chọn, trang wiki.
/// Chạy: Godot --path game -- ui-capture boss-info
/// </summary>
public static class BossInfoCaptureSteps
{
    public static void Append(List<(string name, Action setup, double wait)> steps, MainController main)
    {
        CombatEntity Boss() => main.Net.Mobs.Values.First(m => m.entity.IsBoss && m.entity.IsAlive && m.entity.Id.StartsWith("dg_boss_")).entity;
        void Enter(string dungeon, int stage)
        {
            main.Net.ActionLeaveDungeon(1);
            GD.Print("[BossInfo] " + main.Net.ActionStartDungeon(1, dungeon, stage));
        }
        void Select() => main.SelectActor("M_" + Boss().Id);
        ScrollContainer Scroll() => main.Hud.NewHud!.BossInfo.FindChildren("*", "ScrollContainer", true, false).OfType<ScrollContainer>().First();

        main.Net.SaveRootDir = Path.Combine(Path.GetTempPath(), "vlkt-bossinfo-" + Guid.NewGuid().ToString("N"));
        steps.Add(("", () => main.StartHostGame("boss_ui", "HiepKhach", "thieu_lam", "tuc_gia", false), 6));
        steps.Add(("", () =>
        {
            main.Hud.NewHud?.HideTutorial();
            UiSettings.BossInfoCollapsed = false;
            var hero = main.Net.LocalSession!;
            hero.IsDebugTestMode = true;
            hero.Entity.BaseStats.MaxHp = hero.Entity.CurrentHp = 1e12;
            Enter("tu_quang_cac", 0);
        }, 5));
        steps.Add(("boss-1-li-yen", Select, 1.0));
        steps.Add(("boss-1b-hon-1-cs", () => main.Net.LocalSession!.Progression.ChuyenSinh = Boss().ChuyenSinh - 1, 1.0));
        steps.Add(("boss-1c-hon-2-cs", () => main.Net.LocalSession!.Progression.ChuyenSinh = Boss().ChuyenSinh - 2, 1.0));
        steps.Add(("boss-2-enraged", () => { var b = Boss(); b.CurrentHp = b.GetEffectiveStats().MaxHp * 0.4; }, 1.0));
        steps.Add(("boss-3-bottom", () => Scroll().ScrollVertical = 100000, 0.6));
        steps.Add(("boss-4-collapsed", () => { UiSettings.BossInfoCollapsed = true; }, 0.6));
        steps.Add(("boss-5-cleared", () => { UiSettings.BossInfoCollapsed = false; main.ClearSelection(); }, 0.6));
        steps.Add(("", () => Enter("tu_quang_cac", 2), 5));
        steps.Add(("boss-6-phong-duong", Select, 1.0));
        // Nhãn chuyển sinh trên đầu: đứng cạnh boss, rồi cạnh bầy quái.
        void StandBy(string prefix)
        {
            var foe = main.Net.Mobs.Values.First(m => m.entity.IsAlive && m.entity.Id.StartsWith(prefix)).entity;
            var hero = main.Net.LocalSession!;
            hero.Progression.ChuyenSinh = foe.ChuyenSinh - 1;
            (hero.Entity.X, hero.Entity.Z) = (foe.X + 5, foe.Z + 3);
        }
        steps.Add(("", main.ClearSelection, 0.2));
        steps.Add(("boss-8-overhead-boss", () => StandBy("dg_boss_"), 2));
        steps.Add(("", () => Enter("thai_hu", 0), 5));
        steps.Add(("boss-9-overhead-mobs", () =>
        {
            StandBy("dg_mob_");
            var hero = main.Net.LocalSession!.Entity;
            foreach (var m in main.Net.Mobs.Values.Where(m => m.entity.Id.StartsWith("dg_mob_")).Take(5))
                main.Net.Combat!.Sink.Apply(hero, m.entity, 40_000, "", tag: new DamageTag(DamageOrigin.BasicAttack, ElementMult: 1.25));
        }, 2.5));
        steps.Add(("", () => Enter("tu_quang_cac", 2), 5));
        steps.Add(("boss-7-wiki", () => main.Hud.NewHud!.BossInfo.OpenWiki!(Boss().UnitTypeId), 1.5));
    }
}
#endif

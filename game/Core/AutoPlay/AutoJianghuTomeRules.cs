using System;
using System.Linq;

namespace VLKT.Core.AutoPlay;

/// <summary>
/// Giai đoạn 3: Luật bấm phím V cho Mật Tịch Giang Hồ, gom theo hiệu ứng từ JianghuTomeRules.Activate.
/// </summary>
public static class AutoJianghuTomeRules
{
    public const string CooldownKey = "jianghu_tome";
    public const double LangBaTravelMinDistance = 10.0;

    public static AutoIntent? Decide(
        AutoPlaySnapshot snap,
        AutoPlayConfig config,
        AutoPlayState state,
        AutoEntityInfo? target,
        double plannedTravelDistance,
        out string warningKey,
        out string warningMsg)
    {
        warningKey = "";
        warningMsg = "";
        var self = snap.Self;
        if (!self.IsAlive || !self.CanCast || self.IsChanneling) return null;

        int c8 = self.JianghuEquipped;
        int lv = self.JianghuEquippedLevel;
        if (c8 <= 0 || lv <= 0) return null;

        double cd = JianghuTomeRules.Cooldown(c8);
        if (cd <= 0)
        {
            // Cuốn 1–4 là phổ đánh thường: báo một lần nếu dùng sai cận chiến / tầm xa
            if (c8 is >= 1 and <= 4)
            {
                bool tomeForMelee = c8 <= 2;
                if (tomeForMelee != self.IsMeleeBranch)
                {
                    warningKey = $"jh_mismatch_{c8}";
                    warningMsg = $"Mật tịch {JianghuTomeRules.Name(c8)} không hợp tầm đánh của nhánh hiện tại.";
                }
            }
            return null;
        }

        if (self.SkillCooldowns.GetValueOrDefault(CooldownKey, 0) > 1e-9)
            return null;

        string buffId = JianghuTomeRules.BuffId(c8);
        bool hasBuff = self.HasBuff(buffId);

        // Cuốn 20 (Lăng Ba Vi Bộ): mặc định tắt; chỉ dùng khi người chơi bật trong cấu hình
        if (c8 == JianghuTomeRules.LangBaVuBo)
        {
            if (!config.EnableLangBaAuto) return null;

            if (hasBuff)
            {
                // Bấm tắt khi mana dưới ngưỡng, hoặc đã tới nơi / đang đánh quái
                bool lowMana = self.MpPct < config.MpPotionThresholdPct;
                bool arrived = config.Tier != AutoPlayTier.Afk || plannedTravelDistance < 3.0;
                if (lowMana || arrived)
                    return AutoIntent.PressTomeV(lowMana ? "Tắt Lăng Ba Vi Bộ (nội lực thấp)" : "Tắt Lăng Ba Vi Bộ (đã tới nơi)");
                return null;
            }

            // Chưa có buff: chỉ bật khi đang treo máy chạy đường dài và dư nội lực
            if (config.Tier == AutoPlayTier.Afk
                && plannedTravelDistance >= LangBaTravelMinDistance
                && self.MpPct > config.MpPotionThresholdPct + 15.0)
            {
                return AutoIntent.PressTomeV("Bật Lăng Ba Vi Bộ (chạy đường dài)");
            }
            return null;
        }

        // Các cuốn chủ động còn lại: đọc hiệu ứng từ JianghuTomeRules.Activate
        var probeStats = new CombatStats { MaxHp = self.MaxHp, MaxMp = self.MaxMp };
        var res = JianghuTomeRules.Activate(c8, lv, probeStats, hasBuff);
        if (res == null) return null;

        // Cuốn hồi máu tức thời (cuốn 5 Khí Liệu Thuật): đã xử lý ở tầng Sinh tồn (AutoSurvivalRules)
        if (res.Heal > 0 && res.Buff == null)
            return null;

        var buff = res.Buff;
        if (buff == null) return null;

        // 1. Buff duy trì (thời gian >= hồi chiêu: cuốn 8 Kim Thiền, 11 Thiên Hà, 12 Tử Hà)
        // Dùng thoải mái cả khi không có quái!
        if (buff.Duration >= cd - 1e-6)
        {
            if (self.BuffRemaining(buffId) < 1.5)
                return AutoIntent.PressTomeV($"Duy trì {JianghuTomeRules.Name(c8)}");
            return null;
        }

        // 2. Buff có khoảng trống (thời gian < hồi chiêu): chỉ dùng khi có mục tiêu sống
        if (target == null || !target.IsAlive) return null;
        if (hasBuff) return null;

        bool isRiskyBurst = buff.Modifiers.Any(m => m.Stat is StatKey.TakeExtraNgoaiPct or StatKey.TakeExtraNoiPct);
        bool isOffensive = isRiskyBurst || buff.Modifiers.Any(m => m.Stat is StatKey.TangStNgoaiPct or StatKey.TangStNoiPct);
        bool isDefensive = !isOffensive && (buff.DamageNegateChancePct > 0
            || buff.Modifiers.Any(m => m.Stat is StatKey.ControlImmunePct or StatKey.KnockbackResistPct));

        bool isEliteOrBoss = target.IsBoss || target.IsElite;

        if (isOffensive)
        {
            // Cuốn 9 Tu La Mật Tịch: luật Để dành: bộc phát + điều kiện máu > 70%
            if (isRiskyBurst && self.HpPct <= 70.0) return null;
            if (target.HpPct < AutoRotationRules.BurstMinTargetHpPct) return null;
            if (state.CombatElapsedSeconds(snap.NowSeconds) < AutoRotationRules.BurstMinCombatSeconds - 1e-9) return null;

            int enemiesIn6m = AutoRotationRules.CountEnemiesNear(snap.NearbyEnemies, target.X, target.Z, AutoRotationRules.BurstClusterRadius);
            if (!isEliteOrBoss && enemiesIn6m < config.BurstAoeThreshold) return null;

            return AutoIntent.PressTomeV($"Bộc phát {JianghuTomeRules.Name(c8)}");
        }

        if (isDefensive)
        {
            // Cuốn 13 Triêm Y Phổ: luật Để dành: phòng thủ
            bool needDefense = self.HpPct < config.EmergencyHpThresholdPct
                || state.RecentHpLossPct3s(self.HpPct) >= 25.0 - 1e-9
                || (isEliteOrBoss && self.HpPct < 60.0);
            if (needDefense)
                return AutoIntent.PressTomeV($"Phòng thủ {JianghuTomeRules.Name(c8)}");
        }

        return null;
    }
}

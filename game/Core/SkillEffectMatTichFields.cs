namespace VLKT.Core;

/// <summary>Số đợt theo buff của người thi triển: có buff thì đợt = 1 + min(Cap, Base + Stacks / StacksDiv).</summary>
public sealed class WavesFromCasterBuffDef
{
    public string BuffId { get; set; } = "";
    public int Base { get; set; }
    public int StacksDiv { get; set; } = 1;
    public int Cap { get; set; } = 10;
}

public sealed partial class SkillEffectDef
{
    /// <summary>Buff tự thân: số tầng = số kẻ địch trong bán kính này (m) quanh điểm thi triển (zFE đếm mục tiêu cho zFd).</summary>
    public double BuffStacksFromEnemiesRadius { get; set; }
    /// <summary>Số đợt đổi theo buff của người thi triển (Cà Sa Phục Ma trong cửa sổ DSd: Fj = 3 + DSm/4 + 2, trần 10).</summary>
    public WavesFromCasterBuffDef? WavesFromCasterBuff { get; set; }
    /// <summary>Mục tiêu mang ngũ hành này thì sát thương × BonusVsElementMult (vd. TLTT Minh Chú Quyết: mục tiêu Âm ×1.5).</summary>
    public ElementType? BonusVsElement { get; set; }
    /// <summary>Chỉ phát khi gồng bị ngắt (cùng FireOnInterrupt), không phát khi thi triển bình thường.</summary>
    public bool InterruptOnly { get; set; }
    /// <summary>Số lần phát khi khúc bị ngắt vì thiếu nội lực (jMvv: nhánh thiếu nội lực gây sát thương rồi lệnh "stop"
    /// làm nhánh đổi lệnh gây thêm lần nữa trong cùng nhịp).</summary>
    public int OutOfManaInterruptFires { get; set; } = 1;
    public double BonusVsElementMult { get; set; } = 1;
    /// <summary>Cộng thẳng vào hệ số bù phòng ngự (sau trần ArmorCompensationCap) khi mục tiêu mang hệ BonusVsElement (tm7i9: mH + .01 × qd).</summary>
    public double BonusVsElementAdd { get; set; }
    /// <summary>Hiệu ứng con không kế thừa hệ số phụ hiệu của đòn cha (map gốc DpI = Dpf × qo% tính trước ×1.7).</summary>
    public bool OwnDamageMult { get; set; }
    /// <summary>"hit"/"miss": chỉ dựng hiệu ứng khi phụ hiệu (Procs, lăn chung theo SharedProcKey) phát động / không phát động
    /// (vd. Toái Kim Tiễn: không phát động thì dừng ở mục tiêu đầu và nổ, phát động thì xuyên thấu ×2).</summary>
    public string ProcGate { get; set; } = "";
    /// <summary>Xác suất (%) của TargetHpLossPct (vyeh: GetRandomReal(0,100) &lt; qo).</summary>
    public double TargetHpLossChancePct { get; set; } = 100;
    /// <summary>TargetHpLossPct không áp lên boss (map gốc: not IsUnitType(u, UNIT_TYPE_TAUREN)).</summary>
    public bool TargetHpLossNonBoss { get; set; }
    /// <summary>Nạn nhân (hoặc mục tiêu neo của hiệu ứng con nếu BonusVsTargetBuffFromAnchor) mang buff này thì sát thương × BonusVsTargetBuffMult
    /// (vd. Dương Gia Cung: mục tiêu dính Triền Vân Tiễn Dz1 ×1.5).</summary>
    public string BonusVsTargetBuff { get; set; } = "";
    public double BonusVsTargetBuffMult { get; set; } = 1;
    public bool BonusVsTargetBuffFromAnchor { get; set; }
    /// <summary>Hệ số trên cộng thêm PerLevel × cấp kỹ năng BonusVsTargetBuffLevelSkill của người thi triển
    /// (VWz/zwv Thúy Yên Linh Nữ: mục tiêu có B043 thì ×(1.1 + .02 × cấp ô 14)).</summary>
    public double BonusVsTargetBuffMultPerLevel { get; set; }
    public string BonusVsTargetBuffLevelSkill { get; set; } = "";
    /// <summary>Mỗi nạn nhân lăn HitMultChancePct (%) để nhân sát thương HitMult (vd. Ngọc Nữ Kiếm W9: qd% ×2).</summary>
    public double HitMultChancePct { get; set; }
    public double HitMult { get; set; } = 1;
    /// <summary>Heal: phần % tính theo sinh lực tối đa của người thi triển (Phổ Tế vwav: (.13+.02L) × MaxHp người thi triển).</summary>
    public bool HealPctOfCasterMaxHp { get; set; }
    /// <summary>Heal: nhân tổng lượng hồi (yếu quyết Phổ Tế W9 ×(1+qd%)).</summary>
    public double HealMult { get; set; } = 1;
    /// <summary>ApplyBuff: mỗi người nhận lăn (Base + PerLevel × cấp)% để gỡ mọi trạng thái xấu (UnitRemoveBuffs(u,false,true)).</summary>
    public double CleanseDebuffChanceBase { get; set; }
    public double CleanseDebuffChancePerLevel { get; set; }
    /// <summary>Chỉ gỡ debuff độc (TickDamage hệ Poison), như UnitRemoveAbility(uW) của Lục Khí Hóa Ngọc Công.</summary>
    public bool CleansePoisonOnly { get; set; }

    /// <summary>&gt; 0: buff chỉ gắn khi còn ít nhất chừng này nội lực tối đa (phần) và có người chưa mang buff, rồi trừ đúng chừng đó một lần
    /// (Lục Hóa Quyết Cao Cấp: hpjb z8G ≥ 30 → −.3 × nội lực tối đa).</summary>
    public double CasterMpCostPctMax { get; set; }

    /// <summary>Đạn chỉ bay một lần; Waves − 1 đòn còn lại đánh tiếp lên từng nạn nhân mỗi WaveInterval sau khi đạn chạm
    /// (Cà Sa Phục Ma: iM80c gọi zFp cho mỗi mục tiêu).</summary>
    public bool WavesRepeatOnVictim { get; set; }

    /// <summary>&gt; 0: vùng tồn tại chừng này giây, quét mỗi MissileInterval và chỉ đánh mỗi kẻ địch một lần lúc vừa vào;
    /// đi cùng WavesRepeatOnVictim để cháy tiếp trên người dù đã rời vùng (Chính Khí Tiễn: jhlwc gọi zEO).</summary>
    public double EntryZoneSeconds { get; set; }

    /// <summary>Bản sao cho đòn đánh tiếp: đơn mục tiêu, không bay, không đẩy lui.</summary>
    public SkillEffectDef CloneAsVictimRepeat()
    {
        var c = (SkillEffectDef)MemberwiseClone();
        (c.Kind, c.Shape, c.Waves, c.Delay, c.TravelSpeed, c.MissileStartOffset, c.KnockbackDistance) =
            (SkillEffectKind.Damage, SkillShape.Single, 1, 0, 0, 0, 0);
        c.SampleMissileDisc = false;
        c.WavesRepeatOnVictim = false;
        c.WavesFromCasterBuff = null;
        c.EntryZoneSeconds = 0;
        return c;
    }

    /// <summary>Bản sao cho đòn lặp của phụ hiệu (ProcDef.VictimRepeats): chỉ gây sát thương, không kèm khống chế hay hiệu ứng con.</summary>
    public SkillEffectDef CloneAsProcRepeat()
    {
        var c = CloneAsVictimRepeat();
        c.StunSeconds = 0;
        c.Buff = null;
        c.OnHit = new();
        return c;
    }

    /// <summary>Bản sao nông với Delay mới (đòn phát ngay khi gồng bị ngắt).</summary>
    public SkillEffectDef CloneWithDelay(double delay)
    {
        var c = (SkillEffectDef)MemberwiseClone();
        c.Delay = delay;
        return c;
    }
}

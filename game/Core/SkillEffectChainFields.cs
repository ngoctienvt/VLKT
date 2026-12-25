using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>
/// Trường của SkillEffectDef cho hiệu ứng nối tiếp và dời vị trí (map gốc: đẩy lùi zzy → zzk, nhảy Ven,
/// đạn dừng ở địch đầu tiên rồi nổ, DoT gọi VrK mỗi nhịp lên đúng nạn nhân).
/// </summary>
public sealed partial class SkillEffectDef
{
    /// <summary>Đẩy nạn nhân chừng này mét trong KnockbackSeconds (âm = kéo về phía tâm). Boss kháng 90% (ControlResistRules).</summary>
    public double KnockbackDistance { get; set; }
    public double? PullStopDistance { get; set; }
    public double KnockbackSeconds { get; set; }
    /// <summary>Hướng đẩy: "cast" = hướng thi triển / hướng đạn bay (zzy(…, cS)); "facing" = hướng mặt người thi triển
    /// ngay lúc trúng (zzy(…, GetUnitFacing), Mị Hoa); "away" = từ tâm đòn ra nạn nhân.</summary>
    public string KnockbackDirection { get; set; } = "away";
    /// <summary>Tỉ lệ đẩy lùi (0–100, mặc định 100; vd. Chích Phong Tuyền 80%, nâng lên 100% khi phát động phụ hiệu).</summary>
    public double KnockbackChancePct { get; set; } = 100;
    /// <summary>Chỉ đẩy lùi ở đợt cuối cùng (vd. Chích Phong Tuyền đợt 5/5).</summary>
    public bool KnockbackFinalWaveOnly { get; set; }
    /// <summary>Chỉ đẩy / kéo nạn nhân cách tâm đòn ít nhất chừng này mét (Thiên Âm W9: kéo kẻ ở xa ≥ 200wc3).</summary>
    public double KnockbackMinDistance { get; set; }

    /// <summary>Dash: thời gian lướt/nhảy tới điểm đích (0 = dịch ngay). Map gốc Ven(lA, x, y, cao, giây).</summary>
    public double DashSeconds { get; set; }
    /// <summary>Dash: tốc độ bay ngang (m/s); >0 thì thời gian = cự li thực tế / DashSpeed (Khinh Công: 48 wc3 / 0.03125s = 24 m/s).</summary>
    public double DashSpeed { get; set; }
    /// <summary>Khoảng cách mỗi nhịp; 0 nếu di chuyển liên tục.</summary>
    public double DashStep { get; set; }
    public bool AfterDash { get; set; }
    public double DashForwardOffset { get; set; }
    public string WaveAnim { get; set; } = "";
    public double WaveAnimSpeed { get; set; } = 1;
    public bool PreventProcRefresh { get; set; }
    // zFO: one proc roll shared by both strikes, with an optional buff gate.
    public string SecondStrikeBuff { get; set; } = "";
    public string SecondStrikeSkill { get; set; } = "";
    public double SecondStrikeScale { get; set; } = 1;
    public double SecondStrikePerLevel { get; set; }
    public bool ProcReplacesStun { get; set; }
    public double DamagePerPreviousTarget { get; set; }
    public double StopOrderPct { get; set; }
    public double StopOrderPerLevel { get; set; }
    /// <summary>Dash: độ cao đỉnh cung nhảy parabol (m); Khinh Công map gốc: 1280×0.25 wc3 = 320 wc3 = 5.0m.</summary>
    public double DashJumpHeight { get; set; }
    /// <summary>Đạn lấy mẫu đĩa kéo người thi triển theo đầu đạn mỗi nhịp (JASS SetUnitX/Y nếu Vel);
    /// điểm không đi được thì vẫn quét nhịp đó rồi dừng đạn.</summary>
    public bool MissileCarriesCaster { get; set; }
    /// <summary>
    /// zmM/zmv/xgul (NDCS ô 4, Xg&gt;0): đạn lấy mẫu đĩa đuổi kẻ địch gần điểm ngắm (zLL ≤ SteerPointMaxRange, zmP r SteerPickRadius,
    /// ưu tiên boss); mỗi nhịp quay về mục tiêu rồi bay, tối đa SteerMaxTicks nhịp; tới gần SteerArrivalRadius hoặc mục tiêu chết thì
    /// còn SteerTailTicks nhịp. Không có mục tiêu thì bay thẳng như thường.
    /// </summary>
    public bool SteerToAimTarget { get; set; }
    /// <summary>zdv: mỗi người nhận buff có Xg &gt; 0 cộng cho người thi triển TiLePhatDongPhuPct = hệ số × Xg người nhận (KP[lk] += 15Xg).</summary>
    public double CasterKpPerReceiverXg { get; set; }
    public double SteerPointMaxRange { get; set; } = 800 / 64.0;
    public double SteerPickRadius { get; set; } = 120 / 64.0;
    public int SteerMaxTicks { get; set; } = 250;
    public double SteerArrivalRadius { get; set; } = 50 / 64.0;
    public int SteerTailTicks { get; set; } = 50;
    /// <summary>Chỉ kéo người thi triển khi đầu đạn còn trong cự li này (m); 0 = suốt đường (zo7: Dob>=2 → 6/7 nhịp).</summary>
    public double MissileCarryMaxDistance { get; set; }

    /// <summary>Đạn bay dần dừng ngay ở lượt trúng đầu tiên (map gốc GroupClear + đặt bộ đếm về 0).</summary>
    public double CoatingChancePct { get; set; }
    public string SharedProcKey { get; set; } = "";
    public double BurstRadius { get; set; }
    public bool BurstOnVictimOnly { get; set; }
    // Trigger on contact without snapping the explosion to the victim.
    public bool BurstOnContactOnly { get; set; }
    public double RepeatOriginRadius { get; set; }
    public double FirstTargetDamageMult { get; set; }
    public bool BranchWaves { get; set; }
    public double ScatterOriginOffset { get; set; }
    /// <summary>Discrete JASS origin sampling: along value and a discrete angle offset.</summary>
    public double RandomOriginAlongMin { get; set; }
    public double RandomOriginAlongMax { get; set; }
    public double RandomOriginAlongStep { get; set; }
    public List<double> RandomOriginAnglesDeg { get; set; } = new();
    public bool RandomOriginFromCaster { get; set; }
    public double RandomOriginBaseAlong { get; set; }
    /// <summary>Absolute JASS angle ranges, stored as min/max pairs.</summary>
    public List<double> RandomBranchAngleRangesDeg { get; set; } = new();
    /// <summary>Distance from the caster at which a random branch is spawned.</summary>
    public double BranchOriginDistance { get; set; }
    /// <summary>Reverse the branch direction after spawning at BranchOriginDistance.</summary>
    public bool BranchDirectionReversed { get; set; }
    public bool LockCastDirection { get; set; }
    public bool StopOnFirstHit { get; set; }

    /// <summary>Hiệu ứng con chạy riêng trên từng nạn nhân trúng đòn (không bị né): tâm và mục tiêu là nạn nhân,
    /// dùng cho DoT qua phòng thủ (shape Single, Waves/WaveInterval) hoặc nổ quanh nạn nhân.</summary>
    public double OnHitChancePct { get; set; } = 100;
    /// <summary>OnHitChancePct lăn một lần cho cả lần thi triển (zo7 DoP, zOF DBf) thay vì mỗi nạn nhân.</summary>
    public bool OnHitChanceOncePerCast { get; set; }
    /// <summary>OnHit chỉ chạy khi phụ hiệu của đợt (ProcPerWave) phát động (zo7 DoP → zoS).</summary>
    public bool OnHitRequiresProc { get; set; }
    public bool OnHitAtMissileCenter { get; set; }
    public bool OnHitOnDodge { get; set; }
    public List<SkillEffectDef> OnHit { get; set; } = new();
    /// <summary>Hiệu ứng con OnHit chỉ gắn một lần cho mỗi nạn nhân trong một lần thi triển (vd. Vô Ảnh Ma Cổ znl).</summary>
    public bool OnHitOncePerTarget { get; set; }
    /// <summary>Xác suất (%) trộm vật phẩm thu thập của quái khu luyện công (Diệu Thủ Quyết z1H: 25).</summary>
    public double StealItemChancePct { get; set; }

    /// <summary>Hiệu ứng con chạy tại điểm cuối của đạn bay dần (điểm dừng hoặc hết tầm).</summary>
    public List<SkillEffectDef> OnEnd { get; set; } = new();
}

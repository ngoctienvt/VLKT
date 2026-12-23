# Giai đoạn 1: Ghi nhận sát thương trong Core

## File

- Tạo `game/Core/DamageReport.cs`: kiểu dữ liệu một lần gây sát thương.
- Tạo `game/Core/BossDamageMeter.cs`: cộng dồn cho một boss.
- Tạo `game/Core.Tests/BossDamageMeterTests.cs`, `game/Core.Tests/DamageReportSourceTests.cs`.
- Sửa `CombatDamageSink.cs`, `CombatEntity.cs`, `StatusAndBuffs.cs`, `CombatWorld.Strike.cs`, `CombatWorld.Cast.cs`, `CombatWorld.SkillRules.cs`, `MobAiController.cs`.

## Kiểu dữ liệu

```csharp
public enum DamageOrigin { Skill, BasicAttack, JianghuTome, Pet, Companion, Reflect, Mechanic }
public enum ElementRelation { None, Neutral, Advantage, Disadvantage }

/// PetUnit: mã loại thú khi Origin = Pet. ElementMult = null khi đòn không xét hệ.
public readonly record struct DamageTag(DamageOrigin Origin, string SkillId, string PetUnit = "",
    bool IsDot = false, bool IsHpLoss = false, double? ElementMult = null);

public sealed record DamageReport(CombatEntity? Credited, CombatEntity Victim, double HpLost, DamageTag Tag);
```

## Các bước

1. `CombatDamageSink`: thêm sự kiện `OnReported` và `Report(source, victim, hpLost, tag)`. `Report` dùng `ResolveCredit` để quy về chủ, bỏ qua `hpLost <= 0`, không trừ máu.
2. `Apply` nhận thêm `DamageTag? tag = null`. Sau khi trừ máu, gọi `Report` với `máu trước − máu sau`, **trước** `OnKilled` để đòn kết liễu kịp vào bảng. Giữ nguyên `OnDamaged` và `OnKilled`. Thiếu tag thì suy từ `skillId` (`reflect` → `Reflect`, còn lại → `Skill`).
3. `ExecuteStrikeCore`: tạo tag từ `p.Skill.Id`, `p.SourcePet ?? p.VisualPet` và `dr.ElementMultiplier`. Đặt `ElementMult = null` khi `eff.Quang` hoặc `DamageKind.Poison`, vì khi đó hệ số trả về 1,0 không có nghĩa "trung tính".
4. Ba chỗ trừ % sinh lực (dòng 399, 464, 467) gọi `Report` với `IsHpLoss = true`.
5. Độc theo nhịp: thêm `SourceSkillId` và `SourcePetUnit` vào `BuffInstance`; truyền qua `BuffManager.Apply/Replace` và `GiveBuff` bằng tham số tuỳ chọn. Các lời gọi `GiveBuff` trong Strike dùng `p.Skill.Id` và `p.SourcePet`. `ApplyDotTick` nhận thêm tag tuỳ chọn; `CombatEntity.Tick` (dòng 405) dựng tag từ `BuffInstance`. Không có mã kỹ năng thì dùng mã buff, giao diện hiện tên buff.
6. Độc dạng `PendingStrike` có `EffectIndex == -1` (Strike.cs:630) đánh dấu `IsDot = true`.
7. `MobAiController.RollBasicHit`: đo máu trước và sau, gọi `target.DamageSink?.Report(mob, target, ...)` với `Origin = Pet` khi `mob.IsSummon`.
8. `BossDamageMeter`: `Record(now, playerKey, name, report)`, `Freeze(now)`, `Snapshot(now)`.
   - Khoá dòng: `(Origin, SkillId, PetUnit, IsDot, IsHpLoss, ElementMult)`.
   - `Credited` null hoặc không phải người chơi thì vào dòng chung "Cơ chế phụ bản".
   - Thời gian trận tối thiểu 1 giây, để đòn đầu không cho DPS vô hạn.
   - Mỗi người có thêm tổng theo ba nhóm có lợi, trung tính (gồm cả không xét hệ), bất lợi để vẽ thanh ghép màu.
   - Snapshot là record bất biến, sắp giảm dần theo sát thương.

## Test (viết trước)

- Boss còn 100 máu, đòn 500: ghi 100.
- Kim đánh Mộc → `Advantage` 1,25; Mộc đánh Kim → `Disadvantage` 0,75; đánh Vô hệ → 1,15; độc → `None`.
- Cương thi: đòn cơ bản, đòn riêng và nhịp độc đều quy về chủ, đủ ba dòng khác nhau.
- Hai kỹ năng cùng gắn độc: mỗi nhịp về đúng kỹ năng.
- Trừ 10% máu boss 1.000 máu: ghi 100 với `IsHpLoss`.
- Phản đòn lên boss: tính cho người phản.
- 500 có lợi, 300 độc, 200 bất lợi: ba nhóm là 500, 300, 200, cộng lại bằng tổng.
- `Report` không phát `OnKilled`; `Apply` phát `OnReported` trước `OnKilled`, mỗi loại đúng một lần.
- Hai người, 10 giây, 600 và 400: DPS 60 và 40, tỉ lệ 60% và 40%. Sau `Freeze`, số không đổi.

Chạy `dotnet test game/Core.Tests --filter "FullyQualifiedName~BossDamageMeter|FullyQualifiedName~DamageReport"`, sau đó chạy cả bộ.

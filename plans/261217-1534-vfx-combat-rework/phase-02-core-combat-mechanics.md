# Phase 2 — Lõi combat (`VLKT.Core`)

## Mục tiêu
`TryCastSkill` thể hiện được mọi kiểu chiêu có trong 100 kỹ năng, và trả về kết quả đủ để mạng/VFX dùng.

## Việc làm
File chính: `game/Core/SkillsAndCombat.cs` (248 dòng, sẽ vượt 200 khi thêm logic — tách module):
- `SkillHitShapeResolver.cs`: chọn mục tiêu theo `shape` (tròn quanh đích, tròn quanh thân, nón theo hướng mặt, đường thẳng, đơn mục tiêu). Hướng lấy từ caster đến điểm đích.
- `SkillTimeline.cs`: nhiều đòn (`hits`), nhiều đợt (`waves` + `waveInterval`), `delay`, chạy trong `Tick` thay vì gây hết sát thương ngay.
- Dash: gây sát thương dọc đường lướt (Xá Thân Quyết, Cuồng Diễm Bôn), Khinh Công không gây sát thương. Có range check.
- Heal: hồi cho đồng đội trong bán kính (Phổ Tế Chúng Sinh), không chỉ bản thân.
- Debuff lên mục tiêu (độc, chậm, phong bế), tick damage dùng `BuffDefinition` sẵn có.
- Trap (Đường Môn): đặt vật thể có thời gian tồn tại, kích hoạt khi địch vào bán kính; Phá Quan Thuật xóa bẫy của mình.
- Summon (Ngũ Độc): case `SkillEffectKind.Summon` sinh entity đồng minh có thời hạn.
- Bị động: áp modifier vĩnh viễn theo cấp vào stats khi học/tăng cấp; `TryCastSkill` từ chối chiêu bị động.
- Cooldown theo dữ liệu từng chiêu, bỏ 180s cứng.
- **Một cổng sát thương duy nhất** (`CombatDamageSink`): mọi sát thương phía host (đòn tức thì, đợt trễ, bẫy, triệu hồi, độc tick `TickDamage`) đi qua đây để trừ máu, ghi người gây, phát hit và gọi xử lý quái chết. Lý do: hiện `HandleMobKilled` chỉ chạy trong `HandleCastSkill` với danh sách hit tức thì; `CombatEntity.Tick` trừ máu độc mà không báo chết, nên quái chết do độc/đợt/bẫy sẽ không cho EXP và đồ.
- Kết quả cast: `SkillCastResult` gồm origin, hướng, điểm đích, danh sách hit theo đòn/đợt, vị trí sau dash, trap/summon đã tạo. Phase 3 dùng cấu trúc này.

## Test (viết trước, TDD) — `game/Core.Tests`
- Test cho từng shape: lưới dummy `IsStaticDummy` trước/sau/hai bên/xa; khẳng định ai trúng, ai không.
- Test nhiều đòn, nhiều đợt theo thời gian `Tick`.
- Test bị động không cast được và stats tăng đúng.
- Test trap kích hoạt, summon hết hạn, heal đồng đội, dash gây sát thương dọc đường.
- Test quái chết do đợt trễ, bẫy, độc tick vẫn cho EXP/đồ đúng người gây.

## Hiện trạng test
Ngày 17/12 chạy `dotnet test game/Core.Tests`: 9 pass, 1 fail có sẵn (`MapSpawns_And_Models_MatchOriginalMapAndExistOnDisk`: mong 54, thực tế 95). Sửa hoặc cập nhật test này trước khi bắt đầu, để cổng xanh có nghĩa.

## Nghiệm thu
- `dotnet test game/Core.Tests` pass.
- Không file nào trong `game/Core` vượt ~300 dòng sau khi tách.

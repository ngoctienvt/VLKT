# Phase 3 — Giao thức co-op: sự kiện Cast/Hit

## Mục tiêu
Mọi máy trong phòng co-op vẽ cùng một VFX với đủ dữ liệu (người cast, hướng, thời lượng), mỗi lần cast chỉ phát một sự kiện.

## Việc làm (`game/Net/CoopNetworkManager.cs`, 1139 dòng — tách phần combat ra `CoopCombatEvents.cs`)
- Thay `OnCombatVfxEvent(skillId, x, z, dmg, isCrit)` bằng:
  - `SkillCastEvent`: castId, casterId, skillId, origin, direction, targetPoint, targetId, dashEnd. Gửi một lần mỗi cast.
  - `SkillHitEvent`: castId, đòn/đợt thứ mấy, danh sách (victimId, damage, isCrit, isDodged). Gom theo đòn, không phát từng nạn nhân.
  - `BuffEvent` (gắn/gỡ, entityId, buffId, duration), `TrapEvent`, `SummonEvent`.
- Đòn đánh thường vẫn dùng hit nhẹ, không qua đường VFX kỹ năng.
- Kiểm tra phiên bản: hằng `ProtocolVersion`; client gửi khi kết nối, host từ chối nếu lệch và báo lỗi rõ ràng.
- Hiển thị số sát thương (nếu có) dùng `SkillHitEvent`.
- `SkillHitEvent` phát từ `CombatDamageSink` (phase 2), nên sát thương trễ/bẫy/độc cũng có hit event.
- Client vào sau: snapshot trạng thái mang theo buff/trap/summon đang tồn tại để vẽ lại VFX lâu dài.

## Test
- Unit test serialize/deserialize các event.
- Smoke test 2 instance (phase 7, mục 7.4).

## Nghiệm thu
- Một chiêu AoE trúng 10 quái sinh đúng 1 `SkillCastEvent` và 1 `SkillHitEvent` mỗi đòn.
- Client lệch phiên bản bị từ chối với thông báo.

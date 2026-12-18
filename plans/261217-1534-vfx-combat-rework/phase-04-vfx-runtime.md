# Phase 4 — Runtime VFX

## Mục tiêu
VFX dùng model gốc VLKT khi có, bám đúng vùng trúng của phase 2, đủ nhẹ cho 4 người cùng spam chiêu.

## Việc làm
- Tách `SpawnCombatVfx` khỏi `game/MainController.cs` (672 dòng) sang `game/Presentation/Vfx/`:
  - `SkillVfxDirector.cs`: nhận Cast/Hit/Buff/Trap/Summon event, đọc khối `vfx` của kỹ năng, chọn model gốc hoặc archetype.
  - Mỗi archetype một file: `ConeSlash`, `Whirl360`, `LineWave`, `LinearProjectile`, `GroundSlam`, `MultiWaveAoE`, `AuraBuff`, `TargetDebuff`, `PoisonCloud`, `DashTrail`, `Trap`, `Summon`, `Heal`, `TranPhaiUltimate`.
  - Màu lấy từ `vfx.element` (bảng ngũ hành trong brief), bỏ đoán theo `skillId.Contains`.
  - Scale lấy từ radius/length/coneAngle của effect để VFX khớp vùng trúng.
- Model gốc:
  - Map kỹ năng → `.mdl` từ JASS/object data (phase 1.2).
  - Trích thêm các `.mdl` còn thiếu bằng `tools/extract` (hiện `data/raw/vfx/` có 40 model).
  - Dùng `VfxSidecarLoader` sẵn có; chỉnh tint/scale; thêm hạt hoặc light khi model gốc quá mờ ở góc camera mới.
- Bị động: không có aura thường trực; chỉ lóe một lần khi học/tăng cấp.
- Hiệu năng: pool node VFX thay vì `new` + `QueueFree`; giới hạn số `OmniLight3D` động cùng lúc (ví dụ 6, ưu tiên Trấn Phái); giới hạn hạt cho mỗi VFX. Rung camera chỉ dành cho Trấn Phái của chính người chơi.
- Âm thanh cast/hit qua `AudioManager.cs`.

## Nghiệm thu
- Mỗi kỹ năng có model gốc hoặc archetype dự phòng; không còn kỹ năng "không có gì hiện ra".
- 4 người spam Trấn Phái trong chế độ test vẫn giữ ≥ 60 FPS trên máy dev (ghi số đo vào báo cáo).

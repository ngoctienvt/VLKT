# Phase 1 — Nguồn số liệu gốc, overrides, generator

## Mục tiêu
`skills.json` và bảng duyệt VFX được sinh từ dữ liệu gốc + một file overrides do người duyệt. Chạy lại script không làm mất chỉnh sửa.

## 1.1 Chốt schema (làm đầu tiên, phase 2 chờ bước này)
Thêm vào `SkillDefinition` / `SkillEffectDef` (`game/Core/SkillsAndCombat.cs`) và `skills.json`:
- `isPassive: bool` — bị động áp vĩnh viễn theo cấp, không cast.
- `cooldown` theo từng chiêu (bỏ 180s cứng cho Trấn Phái).
- Effect: `shape` (`TargetCircle`, `SelfCircle`, `Cone`, `Line`, `Single`), `coneAngleDeg`, `lineWidth`, `length`, `hits`, `waves`, `waveInterval`, `delay`, `duration`, `targetTeam` (`Enemy`/`Ally`/`Self`), `trap` (thời gian tồn tại, bán kính kích hoạt), `summon` (unit, số lượng, thời gian).
- Khối `vfx`: `archetype`, `element`, `castModel`, `missileModel`, `impactModel`, `buffModel`, `attach` (`origin`/`chest`/`weapon`/`ground`), `tint`, `scale`.
- `source` theo từng trường số: `jass` | `objectData` | `description` | `placeholder`.

## 1.2 Trích nguồn
Script mới `tools/extract/src/dump-skill-sources.mjs` xuất `data/raw/skill-sources.json`, mỗi kỹ năng gồm:
- Object data từ `data/raw/abilities.json` qua id trong `real-sect-skills.json`: cooldown, manaCost, range, area, duration, buffId, số level.
  - Cảnh báo: ability học được thường là vỏ giả. Ví dụ `NH8v` (Trảm Ma Đao Pháp) có base `AHca` Frost Arrows, cooldown 0, 1 level, tooltip tiếng Anh. Giá trị 0 hoặc chỉ 1 level coi là **thiếu**, phải lần theo spellbook/JASS tới ability thực sự được cast.
- Đoạn JASS liên quan trong `data/raw/war3map.readable.j`: tìm từ các dòng `SaveInteger(..., '<id>' /*TLTG03_...*/)`, lần theo hàm xử lý; lấy hệ số sát thương, số đòn, đường dẫn `.mdl` trong `AddSpecialEffect*`, missile art.
- Mô tả đầy đủ (không cắt) và các số đọc được từ mô tả ("gây 2 lần", "Gọi 5 luồng sét", "cự li 600").
- Đổi đơn vị khoảng cách WC3 sang Godot bằng `Wc3ToGodotScale = 1/64` (`game/World/TerrainChunkBuilder.cs:29`).

## 1.3 Overrides do người duyệt
`tools/extract/data/skill-overrides.json`: mỗi kỹ năng một mục, chứa archetype, shape, số liệu đã chốt, model VFX và ghi chú. Mapping làm lại thủ công từ mô tả đầy đủ + JASS; dùng các sai sót trong báo cáo review làm danh sách kiểm tra.

Overrides cũng sở hữu **danh sách kỹ năng (roster)**: ability id gốc, phái con, nhánh, `isTranPhai`, phím, kỹ năng tiên quyết. Lý do: generator hiện chỉ lấy 9 chiêu từ **một** prefix mỗi phái (`slice(0,9)`), gán Trấn Phái = "chiêu thứ 9", gán phím/nhánh theo vị trí. `real-sect-skills.json` có 19 prefix (Thiếu Lâm có `TLTG`, `TLVT`, `TLTT`; phần lớn phái có 2; Côn Lôn và Đường Môn chỉ có 1), nên nhiều phái con đang bị bỏ. Phạm vi roster chờ bạn chốt (xem câu hỏi trong `plan.md`).

Lưu ý: `docs/specs/monphai-thieulam.md` mô tả bộ chiêu tự đặt (Đạt Ma Đao Pháp, La Hán Trận, Dịch Cân Kinh...) không khớp dữ liệu map gốc. Dữ liệu map gốc thắng; spec đó cần đánh dấu lỗi thời.

## 1.3b Migration save
Nếu id kỹ năng đổi (đổi roster/phím), thêm bước migrate trong Save/Load của Core: map id cũ → id mới, giữ cấp kỹ năng; test với một file save cũ trong `saves/`.

## 1.4 Sửa generator
- `audit-and-fix-skills.mjs`: bỏ công thức tạm và `inferVfxArchetype` theo từ khóa; thứ tự ưu tiên là overrides > JASS > object data > mô tả > placeholder.
- Không ghi đè `vfxModelPath`/`vfx` thành rỗng.
- Sinh thêm `docs/specs/vfx-skill-table.md` (bảng duyệt, có cột `source`, mô tả đầy đủ, ngũ hành có dấu) thay cho phần bảng của brief cũ.
- Script báo cáo: số trường theo từng loại nguồn, danh sách placeholder.

## Thứ tự
Làm 1.2–1.4 cho Côn Lôn (`CLTS`) trước, đủ để phase 5 chạy; các phái còn lại bổ sung ở phase 6.

## Nghiệm thu
- Chạy generator 2 lần ra kết quả giống hệt nhau.
- Báo cáo nguồn số liệu nằm trong `plans/reports/`, liệt kê chiêu còn placeholder.
- Test dữ liệu ở phase 7 (mục 7.1) chạy được trên output.

## Rủi ro
Không truy được JASS cho một số chiêu. Xử lý: dùng mô tả, đánh dấu nguồn và đưa vào danh sách để duyệt.

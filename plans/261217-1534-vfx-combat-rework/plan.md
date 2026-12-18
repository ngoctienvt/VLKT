---
status: pending
created: 2026-12-17
builds_on: ../261217-1510-vlkt-playable-polish/plan.md
supersedes_spec: ../../docs/specs/vfx-rework-brief.md
review: ../reports/review-261217-1534-vfx-rework-brief.md
---

# Rework combat + VFX kỹ năng 10 môn phái

## Mục tiêu
Khi vào game test, mỗi kỹ năng của 10 phái phải:
- đánh đúng kiểu mô tả gốc: dạng vùng trúng, số đòn, buff/debuff, lướt, triệu hồi, bẫy, bị động;
- dùng số liệu lấy từ map gốc, ghi rõ nguồn từng con số;
- có VFX khớp với vùng trúng thật, ưu tiên model gốc VLKT, chỉ dựng procedural khi không có model;
- chạy đúng trong co-op: host tính, mọi client thấy cùng một VFX.

## Quyết định đã chốt (17/12/2026)
- Côn Lôn làm phái mẫu đầu tiên để bạn test sớm (thay Thiếu Lâm).
- Ưu tiên model hiệu ứng gốc, cải tiến khi cần (màu, scale, thêm hạt/ánh sáng).
- Game là co-op nên đổi giao thức mạng được; thêm kiểm tra phiên bản giao thức khi kết nối.
- Sửa số liệu `effects` trong cùng đợt này.

## Nguyên nhân gốc phải xử lý
- `docs/specs/vfx-rework-brief.md` và `game/Content/skills.json` cùng được sinh bởi `tools/extract/src/audit-and-fix-skills.mjs`. Số liệu ở đó là công thức tạm (`120 + i*35`, radius 2.5/4.5/7, mọi buff giống nhau), archetype đoán theo từ khóa, và `vfxModelPath` bị ghi đè thành rỗng. Sửa tay md/json sẽ mất khi chạy lại script, nên phải sửa ở nguồn.
- `TryCastSkill` chỉ có AoE tròn quanh điểm đích. Chưa có nón, đường thẳng, xoay 360° quanh thân, nhiều đòn, nhiều đợt, lướt gây sát thương, triệu hồi, bẫy, hồi máu đồng đội, bị động thật. Trấn Phái hồi chiêu cứng 180s.
- Sự kiện VFX chỉ có vị trí trúng đòn và phát một lần cho mỗi nạn nhân.

## Các phase
| # | Phase | Phụ thuộc | File |
|---|---|---|---|
| 1 | Nguồn số liệu gốc + overrides + generator | — | [phase-01](phase-01-source-data-and-generator.md) |
| 2 | Lõi combat: hình dạng, nhiều đòn, bị động, bẫy, triệu hồi | 1 (schema) | [phase-02](phase-02-core-combat-mechanics.md) |
| 3 | Giao thức co-op: sự kiện Cast/Hit, phiên bản | 2 | [phase-03](phase-03-coop-cast-hit-events.md) |
| 4 | Runtime VFX: model gốc, archetype dự phòng, pooling | 3 | [phase-04](phase-04-vfx-runtime.md) |
| 5 | Chế độ test + Côn Lôn làm mẫu đầu-cuối | 1–4 | [phase-05](phase-05-test-mode-and-conlon-slice.md) |
| 6 | 9 phái còn lại | 5 | [phase-06](phase-06-remaining-sects.md) |
| 7 | Cổng nghiệm thu cuối + bạn playtest | 6 | [phase-07](phase-07-verification-gates.md) |

Phase 2 và phase 1 làm song song được sau khi chốt schema (bước 1.1).

## Tiêu chí hoàn thành (toàn plan)
1. `dotnet test game/Core.Tests` pass, gồm test dữ liệu và test mô phỏng cho cả 100 kỹ năng.
2. Smoke test Godot headless cast hết 100 kỹ năng, log không có lỗi.
3. Smoke test co-op 2 instance: client cast, host và client đều nhận đúng Cast/Hit.
4. Mọi số liệu có trường `source`; không còn giá trị `placeholder` chưa được bạn duyệt.
5. Bạn playtest bằng chế độ test theo checklist từng phái (phase 7) và xác nhận.

## Rủi ro
- Công thức sát thương nằm trong JASS đã làm rối; có chiêu sẽ không truy được. Cách xử lý: suy từ mô tả, đánh dấu `source: description`/`placeholder`, liệt kê để bạn duyệt.
- Model gốc chỉ mới trích 40 file; nhiều chiêu cần trích thêm `.mdl`.
- Godot headless cần bản Godot 4.7 .NET thật; máy hiện chỉ thấy wrapper npm `godot-cli`, cần xác nhận ở phase 5.

## Câu hỏi chưa giải quyết
- Roster: `real-sect-skills.json` có 19 prefix (Thiếu Lâm 3, phần lớn phái 2, Côn Lôn và Đường Môn chỉ 1), generator chỉ lấy 9 chiêu của 1 prefix mỗi phái. Côn Lôn (làm mẫu) không bị ảnh hưởng. Sửa roster đợt này (có migrate save) hay giữ 100 chiêu hiện tại?
- Khi số gốc không truy được, bạn muốn tôi tự cân bằng theo tier, hay để nguyên placeholder chờ bạn duyệt?
- `docs/specs/monphai-thieulam.md` lệch dữ liệu gốc: đánh dấu lỗi thời hay viết lại theo map gốc?

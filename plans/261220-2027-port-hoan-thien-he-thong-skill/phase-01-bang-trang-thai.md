# 01 — Bảng trạng thái chung và chốt việc dở

Mục tiêu: một lệnh cho biết còn bao nhiêu việc ở mỗi mảng, để mỗi lô sau tự đo tiến độ mà không cần đọc lại plan cũ.

## Việc

- [ ] Viết `tools/jass-analyzer/adapters/vlkt-skill-port-status.mjs`: gom `report-missing-handlers.mjs --json`, `assignment-audit.json` (missing, inline-review, extra), `boss-briefs/index.json` (random, không sát thương, họ), fixture `boss-trace-parity.json` và `compare-skills.json`. In một bảng ngắn và ghi `data/raw/skill-port-status.json`.
- [ ] Chốt 3 hàm `review-assignment` (`zis`, `zOf`, `zgw`): cập nhật audit theo cách plan cũ làm, chạy lại báo cáo cho tới khi chúng ra khỏi danh sách.
- [ ] Đưa các hàm đã port trước đây mà tất định vào fixture (`vlkt-boss-trace-fixtures.mjs <fn…>`). Hàm nào không qua `BossTraceParityTests` thì ghi thành lỗi port, sửa ở phase 2 cùng lô với họ của nó.
- [ ] Giải thích chênh lệch 75 (hồ sơ) và 73 (báo cáo trừ hàm dùng lại skill phái): so danh sách hai bên, ghi kết quả vào bảng trạng thái.
- [ ] Commit bộ công cụ hiện tại (hỏi người dùng trước).

## Kiểm

- Lệnh trạng thái chạy dưới 2 phút, số khớp với bảng hiện trạng ở `plan.md`.
- `dotnet test --filter "FullyQualifiedName~BossTraceParity"` qua với các fixture mới, hoặc mỗi lỗi có ghi chú.

## Rủi ro

Fixture cho hàm cũ có thể lộ ra nhiều lệch nhỏ (thời điểm, đẩy lùi). Không sửa hàng loạt ở phase này; chỉ ghi lại.

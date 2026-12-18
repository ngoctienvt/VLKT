# Spike 3 — Phân tích Script `war3map.j` & Đặc tả Tàng Kiếm (2026-12-17)

Kết quả: **ĐẠT**.

## Đã làm
- Giải mã rawcode `$xxxxxxxx` → `'abcd' /*Tên tiếng Việt*/` từ SLK/TXT (`tools/script-analysis/deob.mjs`), inline `BlzGetAbilityExtendedTooltip` và chuỗi giấu trong hashtable `SaveStr`/`LoadStr`.
- Sinh `data/_spike/war3map.deob.j` (4.2 MB, đọc được tên unit, kỹ năng, item và chuỗi tiếng Việt).
- Đối chiếu script với wiki `reference/wiki/phuban__tangkiem.txt` để viết đặc tả hoàn chỉnh [docs/specs/phuban-tangkiem.md](../../docs/specs/phuban-tangkiem.md).

## Kết luận
Có thể trích xuất đầy đủ công thức, tọa độ spawn, kịch bản boss và điều kiện phụ bản từ `war3map.j` mà không cần giả lập JASS runtime. Giữ kiến trúc data-driven.

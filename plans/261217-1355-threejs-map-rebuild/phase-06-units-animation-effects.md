# B6 — Unit, hoạt ảnh, hiệu ứng

## Mục tiêu
Hiển thị trạng thái engine: unit di chuyển/đánh/chết có anim, effect của kỹ năng và của script (`AddSpecialEffect` dùng 495 lần).

## Việc cần làm
1. Converter MDX → glTF có hoạt ảnh: skeleton (node/bone), sequence (Stand, Walk, Attack, Spell, Death, Birth...), alias tên anim như WC3 (`SetUnitAnimation`, `Stand Ready`...).
2. Hiệu ứng MDX không có trong glTF: particle emitter 2, ribbon, geoset animation (alpha/màu), texture animation, team color/glow → runtime riêng trong three.js (tham khảo `mdx-m3-viewer`).
3. Attachment point (`origin`, `overhead`, `weapon`, `chest`...) cho effect gắn vào unit.
4. Nội suy giữa các tick của engine để chuyển động mượt.
5. Thanh máu, tên, text tag (số sát thương bay).

## Xác minh
- Các unit trong 1 thành + 1 bãi train hiển thị đúng anim theo trạng thái; effect kỹ năng top 20 đúng hình.

# B1 — Địa hình thô

## Mục tiêu
Lát cắt dọc đầu tiên: thấy toàn map 3D trong trình duyệt.

## Việc cần làm
1. Dựng `web/` (Vite + TS + three.js), `OrbitControls`, ánh sáng hướng + ambient.
2. Đổi hệ trục WC3 (Z-up, đơn vị 128/ô) sang three.js (Y-up); scale 1 ô = 1 unit cho dễ tính.
3. Tạo mesh theo **chunk 32×32 ô** (15×15 chunk) để culling; height = groundHeight + layerHeight×cliffLayer (công thức như WC3).
4. Màu tạm theo tile index (vertex color) — chưa texture.
5. Bỏ ô "boundary"/nền đen ngoài các khu (dựa vào flag + tile) để giảm tam giác.

## Xác minh
- Nhìn top-down orthographic khớp bố cục minimap.
- FPS ổn định khi xoay camera quanh toàn map.

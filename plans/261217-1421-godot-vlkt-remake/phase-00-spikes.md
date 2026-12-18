# Phase 0 — Spike kiểm chứng (cổng quyết định)

## Mục tiêu
Trả lời 4 rủi ro lớn nhất bằng thử nghiệm nhỏ trước khi đầu tư. Mỗi spike ≤ 2–3 ngày, code được phép bỏ đi.

## Spike
1. **Model**: chuyển 5 model MDX tiêu biểu (1 hero môn phái, 1 boss, 1 quái, 1 cây có alpha, 1 effect có particle) → glTF có xương + animation (Stand/Walk/Attack/Spell/Death) → import Godot 4.7, chạy anim, team color.
   - Đạt nếu: anim đúng, texture đúng; particle dựng lại được bằng `GPUParticles3D` từ JSON sidecar.
2. **Địa hình**: dựng khu Biện Kinh (cắt từ w3e) gồm nền, vách, nước, doodad → scene Godot; so với minimap và ảnh in-game.
   - Đạt nếu: hình khớp, ≥ 60 FPS trên RTX 3060.
3. **Script**: bộ phân tích tối thiểu trên `war3map.j` — thay id `$6E7A696E` bằng tên từ SLK, liệt kê hàm có dùng unit của phụ bản Tàng Kiếm (Cửu Tuyệt Kiếm Ma...), viết đặc tả phụ bản so với [wiki](../../reference/wiki/phuban__tangkiem.txt).
   - Đạt nếu: tìm được thứ tự ải, thời gian, rơi đồ khớp wiki + bổ sung chi tiết wiki thiếu.
4. **Mạng**: 2 bản Godot (2 máy qua Radmin) host/join bằng IP Radmin, 2 nhân vật chạy + đánh 1 con quái, máu đồng bộ.
   - Đạt nếu: trễ < 100 ms, không lệch.

## Kết quả
- Báo cáo ngắn `plans/reports/spike-*.md` cho từng spike + quyết định: giữ / điều chỉnh kiến trúc.

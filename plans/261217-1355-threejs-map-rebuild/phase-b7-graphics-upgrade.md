# B7 — Nâng cấp đồ hoạ

## Mục tiêu
Đẹp hơn WC3 nhưng giữ nhận diện của map. Mọi mức có thể bật/tắt (Thấp / Vừa / Cao).

## Việc cần làm
1. Ánh sáng: directional + bóng thật (cascaded shadow maps), hemisphere/ambient theo khu; ánh sáng ngày–đêm theo `SetTimeOfDay` của game.
2. Vật liệu: giữ texture gốc, thêm normal/roughness sinh tự động (tuỳ chọn), alpha-to-coverage cho lá cây.
3. Nước: phản chiếu, khúc xạ, bọt ven bờ.
4. Cỏ/hoa instanced trên tile cỏ; gió lay cây (vertex shader).
5. Post-processing: SSAO, bloom cho effect, tone mapping, FXAA/SMAA, sương mù theo khu.
6. Tăng độ phân giải texture tuỳ chọn (upscale offline bằng AI cho texture nền/doodad).

## Xác minh
- So sánh trước/sau ở 5 khu; FPS mức Vừa ≥ 60 trên máy yếu nhất của nhóm.

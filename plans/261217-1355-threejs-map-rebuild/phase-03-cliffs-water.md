# B3 — Vách đá và nước

## Mục tiêu
Vách đá theo cliff layer, ramp, và mặt nước.

## Việc cần làm
1. Cliff: với mỗi ô, xét layer 4 góc → chọn biến thể cliff (mã kiểu "AABA"), đặt mesh cliff. Dùng model cliff gốc từ CASC (`Doodads\Terrain\Cliffs\`, `CityCliffs\`) + texture theo `CliffTypes.slk`.
2. Ramp: góc có flag ramp → nội suy độ cao mượt.
3. Nước: plane theo `waterLevel` ở các góc có flag water, shader nước đơn giản (màu theo độ sâu, UV cuộn, alpha). Có thể dùng `Water` của three/examples cho khu thành.

## Xác minh
- Không có lỗ hổng/khe hở giữa cliff và nền ở các khu chính.

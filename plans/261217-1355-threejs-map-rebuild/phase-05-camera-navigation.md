# B5 — Camera và điều khiển

## Mục tiêu
Trải nghiệm đi lại trong map.

## Việc cần làm
1. Camera RPG kiểu WC3 (góc nghiêng ~56°, zoom bằng cuộn chuột) + chế độ free-fly.
2. Chọn unit, chuột phải ra lệnh → gửi lệnh vào engine (qua lớp lockstep C2); trước khi có engine thì dùng nhân vật tạm + A* trên `wpm`.
3. Bám độ cao địa hình (raycast hoặc tra heightmap).
4. Minimap góc màn hình (dùng minimap-reference hoặc render ortho), click để nhảy khu.
5. Danh sách khu (thành, bãi train) để teleport nhanh — đặt tên theo region nếu tìm được trong `war3map.j`.

## Xác minh
- Không đi xuyên vách/nhà; đi được qua ramp.

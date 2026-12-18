# Phase 3 — Thế giới trong Godot

## Mục tiêu
Toàn bộ map 3D trong Godot, chia khu, đi lại được, NPC/quái đứng đúng chỗ.

## Việc cần làm
1. Importer (C# EditorPlugin hoặc tool Node xuất glTF): sinh mesh địa hình theo chunk 32×32 ô, gồm vách + ramp; shader blend tile kiểu WC3 (texture atlas từ CASC) + bóng `shd`.
2. Nước: mesh theo `waterLevel`, shader nước Godot.
3. Doodad: `MultiMeshInstance3D` theo loại, collision đơn giản theo pathing.
4. Chia **zone scene** theo các khu trên minimap (thành, bãi train, phụ bản) → tải/giải phóng theo khu; dịch chuyển giữa khu như bản gốc.
5. `NavigationRegion3D` sinh từ `wpm` + địa hình.
6. Đặt NPC/quái từ `spawns.json` (model + anim Stand, bảng tên).
7. Camera **kiểu Warcraft III**: góc nghiêng cố định, cuộn để zoom, kéo chuột ra mép màn hình để di chuyển, phím Space/F-key về nhân vật; free-cam cho debug.
8. Các scene sinh ra có thể **mở và chỉnh tay trong editor** (thêm khu mới sau này).

## Xác minh
- Đi qua mọi khu; top-down khớp minimap; ≥ 60 FPS khu đông nhất.

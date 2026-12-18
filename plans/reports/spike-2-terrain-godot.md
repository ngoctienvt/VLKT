# Spike 2 — Địa hình Biện Kinh (w3e + doo + spawns) trong Godot 4.7.2 (2026-12-17)

Kết quả: **ĐẠT**.

## Đã làm
- Xây dựng `game/World/TerrainChunkBuilder.cs` & `game/World/WorldManager.cs` đọc trực tiếp `data/raw/terrain.bin`, `terrain.json`, `shadow.bin`, `doodads.json`, `spawns.json`.
- Chia bản đồ 480×480 ô thành lưới 15×15 chunk (mỗi chunk 32×32 ô), gồm địa hình, vách đá, ramp, bóng `shd` và mesh nước riêng với shader `water.gdshader`.
- Gom toàn bộ doodad theo loại vào `MultiMeshInstance3D` để tối ưu draw call.
- Kiểm chứng trực tiếp bằng Godot 4.7.2 Mono (`--headless --path game -- smoke`):
  - Khu Biện Kinh (5×5 chunk = **25 chunk**): **1.655 doodad**, **39 NPC/quái tĩnh** đứng đúng tọa độ từ `spawns.json`.
  - Thời gian nạp + dựng mesh + collision toàn khu Biện Kinh: < 1 giây.

## Kết luận
Giữ kiến trúc chunk 32×32 + `MultiMeshInstance3D` + zone streaming theo khu vực.

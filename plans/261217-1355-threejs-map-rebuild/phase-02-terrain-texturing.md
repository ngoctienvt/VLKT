# B2 — Texture nền

## Mục tiêu
Nền đất/cỏ/đá blend giống WC3.

## Việc cần làm
1. Port thuật toán blend của WC3 (tham chiếu `mdx-m3-viewer` map viewer): mỗi ô lấy tile của 4 góc, vẽ theo thứ tự ưu tiên trong danh sách tile, dùng 16 mặt nạ góc của texture atlas tile (64×64 mỗi ô con) + biến thể (variation).
2. Gom texture tile vào `DataArrayTexture`; shader custom (`ShaderMaterial` hoặc `onBeforeCompile` trên `MeshStandardMaterial`).
3. Texture tile lấy từ CASC theo `TerrainArt\Terrain.slk` (cột `dir` + `file`); tile import trong w3x (nếu có) ưu tiên hơn.
4. Áp `war3map.shd` làm bóng nướng (shadow map 4×4 trên ô) như lớp nhân.

## Xác minh
- So sánh chụp màn hình từng khu với ảnh in-game (bạn cung cấp vài screenshot).

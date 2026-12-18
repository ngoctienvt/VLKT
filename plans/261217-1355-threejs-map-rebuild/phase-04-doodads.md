# B4 — Doodad (~14k)

## Mục tiêu
Cây, đá, nhà, cổng... đúng vị trí, góc xoay, tỉ lệ.

## Việc cần làm
1. Loader glTF theo loại; **một `InstancedMesh` cho mỗi (loại, variation)** → ~500 draw call tối đa, giảm bằng culling theo chunk.
2. Ma trận từ `doodads.json`: pos (đổi trục), rot quanh trục dọc, scale xyz.
3. Doodad gốc (`LRrk`, `ARrk`, `GSp0`...) lấy model từ CASC; placeholder chỉ còn cho trường hợp convert lỗi.
4. Tải lười theo khu camera đang nhìn; LOD/impostor cho cây ở xa nếu cần.
5. Alpha-test cho lá cây (`alphaTest`), tránh sort alpha tốn kém.

## Xác minh
- Đếm instance render = số doodad trong `doodads.json`.
- ≥ 50 FPS khi đứng trong khu nhiều cây nhất (khu tre `D00H`).

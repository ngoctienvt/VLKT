# B0 — Trích xuất asset (offline, Node)

## Mục tiêu
Biến map + WC3 + data pack thành dữ liệu cho engine (SLK, script, FDF, wpm) và render (terrain, texture, model).

## Nguồn
- `VLKT v2.396.w3x` (protect) — đọc bằng `@wowserhq/stormjs`. Tên file lấy từ `Doodads\Doodads.slk`, `Units\*.slk`, chuỗi trong `war3map.j`, chunk TEXS trong MDX.
- WC3 1.31.1 CASC `D:\Downloads\FullW3Upload\Warcraft III` — đọc bằng `@jamiephan/casclib`. Tên trong CASC có tiền tố `war3.w3mod:` (fallback `_locales\enus.w3mod:`, `_deprecated.w3mod:`).
- `VLKT23_Data_Pack` — texture UI/icon/effect.
- Thứ tự tra cứu một đường dẫn: w3x → data pack → CASC (giống cách game override file).

## Việc cần làm
1. `tools/extract/read-w3x-archive.ts`, `read-wc3-casc-storage.ts`, `resolve-asset-path.ts` — một hàm `readAsset(path)` duy nhất theo thứ tự tra cứu trên, có xử lý `.mdl→.mdx`, biến thể `name0.mdx`.
2. `parse-terrain-w3e.ts` → `terrain.bin` (height, waterLevel, tile index/variation, cliff index/layer, flags ramp/water/blight) + `terrain.json` (kích thước, origin, danh sách tile).
3. `parse-doodads-doo.ts` → `doodads.json` (id, variation, pos, rot, scale, life) — bỏ `YTpc` và các id pathing vô hình.
4. `parse-doodad-slk.ts` → `doodad-types.json` (id → model path, numVar, scale, tint).
5. `convert-blp-to-png.ts` — BLP → PNG (sau đó KTX2/Basis để giảm VRAM). Gồm data pack + texture trong w3x.
6. `convert-mdx-to-gltf.ts` — parser MDX của `mdx-m3-viewer` → glTF (geometry, UV, material, texture, sequence "Stand" nếu có); tối ưu bằng `gltf-transform` (dedup, meshopt).
7. Từ CASC: `TerrainArt\Terrain.slk`, `TerrainArt\CliffTypes.slk`, `Doodads\Terrain\Cliffs\*`, `ReplaceableTextures\Cliff\*`, texture tile, `Water\*`, `ReplaceableTextures\TeamColor|TeamGlow`.
8. `asset-report.json` — liệt kê asset thiếu (hiện biết: 10 model unit, 5 asset script) → placeholder.

## Xác minh
- Số doodad hiển thị ≈ 14.000; 474/474 loại doodad có model.
- Dump minimap từ `terrain.bin` (mỗi ô 1 pixel) giống [minimap-reference.png](minimap-reference.png).

## Rủi ro
- MDX dùng replaceable texture / team color → map sang texture mặc định.
- File bị protector làm hỏng → ghi vào report, không chặn pipeline.

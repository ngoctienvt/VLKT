# Phase 1 — Pipeline trích xuất (tools/extract, Node + TS)

## Nguồn
- `VLKT v2.396.w3x` qua `@wowserhq/stormjs`; WC3 1.31.1 CASC qua `@jamiephan/casclib`; `VLKT23_Data_Pack`.
- Thứ tự tra một đường dẫn asset: w3x → data pack → CASC (`war3.w3mod:` → `_locales\enus.w3mod:` → `_deprecated.w3mod:`).

## Đầu ra `data/raw/`
| File | Nội dung |
|---|---|
| `terrain.json/.bin` | góc: độ cao, nước, tile + variation, cliff layer, ramp/blight; danh sách tile; `wpm` pathing; `shd` |
| `doodads.json` | id, variation, vị trí, góc, scale (bỏ `YTpc` và blocker vô hình) |
| `unit-types.json` | 1.499 unit: tên, mô tả, model, scale, màu, chỉ số (HP, mana, giáp, sát thương, tốc độ...), kỹ năng |
| `abilities.json` | 2.101 kỹ năng: tên, tooltip, số liệu theo cấp, cooldown, mana, tầm, icon |
| `items.json` | item: tên, mô tả, icon, kỹ năng gắn, giá |
| `strings.json` | toàn bộ chuỗi tiếng Việt từ các file txt/SLK |
| `models/*.glb` + `*.vfx.json` | model glTF (xương, anim, team color) + particle/ribbon sidecar |
| `textures/*.png` | BLP/TGA → PNG (icon, UI, texture model/terrain) |
| `asset-report.json` | asset thiếu → placeholder |

## Việc cần làm
1. Module đọc archive + resolver đường dẫn (`.mdl→.mdx`, biến thể `name0.mdx`).
2. Parser w3e/doo/wpm/shd; parser SLK + txt (profile) → JSON gộp đúng kiểu dữ liệu.
3. Converter MDX → glTF dựa trên parser của `mdx-m3-viewer`: geoset, bone/pivot, skin, sequence → animation, texture; tối ưu bằng `gltf-transform`.
4. BLP → PNG; tuỳ chọn upscale sau (phase 8).
5. Chạy lại toàn bộ bằng 1 lệnh (`pnpm extract`), idempotent.

## Xác minh
- Số lượng khớp khảo sát (14k doodad, 474 loại doodad, 1.499 unit, 2.101 kỹ năng).
- Ảnh top-down sinh từ `terrain.bin` khớp [minimap-reference.png](minimap-reference.png).

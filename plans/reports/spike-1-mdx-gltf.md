# Spike 1 — MDX → glTF 2.0 (.glb) + VFX Sidecar (2026-12-17)

Kết quả: **ĐẠT**.

## Đã làm
- Xây dựng bộ chuyển đổi `tools/extract/src/parsers/mdx2glb.mjs` dựa trên `mdx-m3-viewer` + `BlpImage` + `pngjs`.
- Chuyển đổi hệ tọa độ WC3 Z-up → glTF/Godot Y-up `(x, z, -y)` với tỉ lệ `1/64` (1 ô WC3 = 128 đơn vị = 2.0m trong Godot).
- Nhúng trực tiếp texture PNG vào GLB, xuất xương (`skins`, `inverseBindMatrices`, `JOINTS_0`, `WEIGHTS_0`), chuyển chuỗi animation (`Stand`, `Walk`, `Attack`, `Spell`, `Death`) sang glTF `animations`, đánh dấu `extras.teamColor` cho material dùng team color, và xuất sidecar `.vfx.json` chứa `particleEmitters2`, `ribbonEmitters`, `lights`, `sequences`.

## Kết quả thử nghiệm (`spikes/models/spike-1-summary.json`)
| Vai trò | Model | Geosets | Bones | Animations | Textures | Particles/Ribbons (sidecar) | Kích thước |
|---|---|---|---|---|---|---|---|
| Hero | `HeroKeeperoftheGrove` | 14 | 101 | 12 | 3 | 4 PE2 | 766 KB |
| Boss | `Footman` | 5 | 40 | 12 | 2 | 0 | 346 KB |
| Mob | `AncientOfLore` | 12 | 180 | 16 | 4 | 5 PE2, 1 Ribbon | 1,048 KB |
| Tree | `Worldtree` | 1 | 1 | 0 | 1 | 0 | 315 KB |

- Pipeline Phase 1 chạy thực tế trên 60 model đầu tiên của VLKT: **60/60 thành công, 0 lỗi**, thời gian tổng ~3.2 giây.

## Kết luận
Giữ kiến trúc `MDX → GLB + .vfx.json` và dựng lại particle/ribbon bằng `GPUParticles3D` trong Godot.

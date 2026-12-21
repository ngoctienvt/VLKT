# Phase 1: Camera và chiều cao nhân vật

## Bối cảnh
`game/World/Wc3Camera.cs:15-17,55`: MinDistance 18, MaxDistance 85, Distance 36, FOV 36°. Zoom bằng cuộn chuột bước 2,2 và không lưu giữa các lần chơi.
`game/MainController.cs:1172`: nhân vật cao 1,90 m (cưỡi ngựa 2,15 m), đồng hành 1,68 m (`:1177`).

## Việc cần làm
1. Đổi mặc định camera gần hơn: Distance 36 → 26, MinDistance 18 → 14, MaxDistance 85 → 64. Ở 26: khung dọc ≈ 16,9 m → ≈ 64 px/m → nhân vật 1,90 m ≈ 121 px trên 1080p.
2. Lưu mức zoom vào `user://settings.cfg` mục `[camera] distance` (cùng chỗ `lock_on_hero`), đọc lại ở `_Ready`. Ghi khi người chơi ngừng cuộn (debounce ~0,5 s) để không ghi file mỗi tick.
3. Bước zoom tỉ lệ thay vì cố định: `Distance *= 0.92` / `/= 0.92` để zoom gần không bị giật.
4. Giữ chiều cao nhân vật 1,90 m (tỉ lệ với quái giữ nguyên); chỉ tăng nếu ảnh chụp sau bước 1 vẫn thấy nhỏ. Nếu tăng, tăng đồng bộ quái thường (`minH/maxH` ở `:1207-1208`) để tỉ lệ không lệch.
5. Kiểm tra lại các chỗ gọi `SetZoom` (chụp toàn cảnh, `UiCapture`, VfxLab) vẫn kẹp đúng.

## File
- `game/World/Wc3Camera.cs`
- (có thể) `game/MainController.cs` dòng 1172–1177

## Kiểm tra
- Build `game/VLKT.csproj`.
- Chạy game, chụp ở zoom gần/mặc định/xa; đo chiều cao nhân vật theo pixel.
- Thoát và mở lại: zoom giữ nguyên.

## Rủi ro
- Zoom gần hơn thì thấy ít bản đồ hơn: giữ MaxDistance 64 để người chơi vẫn kéo xa được.
- Cạnh màn (edge pan) và raycast mặt đất (`RaycastGround` tMax 180) không bị ảnh hưởng vì khoảng cách nhỏ hơn.

Rollback: trả 3 hằng số về 18/85/36.

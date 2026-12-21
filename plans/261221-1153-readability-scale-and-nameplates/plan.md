# Kế hoạch: nhân vật to rõ hơn, boss to theo chuyển sinh, chữ trên đầu dễ đọc

Status: done (chờ người chơi thử) · Branch: master · Ngày: 2026-12-21

## Mục tiêu
- Nhân vật chiếm nhiều diện tích màn hình hơn ở mức zoom mặc định.
- Boss nhìn là biết boss: to hơn quái thường, càng chuyển sinh cao càng to.
- Tên quái/boss/NPC và số sát thương đọc được ở mọi mức zoom, theo thang UI của người chơi.

## Nguyên nhân (đo từ code)
Camera `game/World/Wc3Camera.cs`: FOV 36°, Distance mặc định 36, Min 18, Max 85, pitch 56°.
Ở khoảng cách 36, khung nhìn dọc ≈ 2·36·tan18° ≈ 23,4 m → màn 1080p chỉ ≈ 46 px/m.

| Thứ | Kích thước thế giới | Trên màn 1080p (zoom mặc định) |
|---|---|---|
| Nhân vật (`MainController.cs:1172`, 1,90 m) | 1,90 m | ≈ 88 px (≈ 8% chiều cao màn) |
| Quái thường (kẹp 1,50–2,02 m, `:1207`) | ~1,8 m | ≈ 80 px |
| Boss (kẹp 2,30–2,95 m, `:1207`) | ~2,6 m | ≈ 120 px, chỉ hơn quái ~1,4× |
| Tên quái `Label3D` FontSize 22, PixelSize mặc định 0,005 (`:1273`) | 0,11 m | **≈ 5 px → gần như không đọc được** |
| Tên boss FontSize 30 | 0,15 m | ≈ 7 px |
| Số sát thương FontSize 34–52 (`FloatingTextPool.cs`) | 0,17–0,26 m | ≈ 8–12 px |

Kết luận: chữ trên đầu là `Label3D` kích thước thế giới nên co theo zoom, trong khi thanh máu đã vẽ 2D theo pixel (`UI/Hud/OverheadBarLayer.cs`) nên không co. Chữ cũng không theo `UiSettings.UiScale`.
Boss chỉ khác quái thường ở khoảng kẹp chiều cao cố định, không dính tới chuyển sinh. Map gốc không có `SetUnitScale` cho boss theo CS (chỉ 2 lệnh SetUnitScale, không liên quan), nên kích thước boss theo CS là quyết định trình bày mới, không phải port.

## Các phase
| # | Phase | File | Phụ thuộc |
|---|---|---|---|
| 1 | Camera và chiều cao nhân vật | [phase-01-camera-and-hero-size.md](phase-01-camera-and-hero-size.md) | — |
| 2 | Kích thước boss theo chuyển sinh | [phase-02-boss-size-by-chuyen-sinh.md](phase-02-boss-size-by-chuyen-sinh.md) | — |
| 3 | Chữ trên đầu và số sát thương | [phase-03-overhead-text-readability.md](phase-03-overhead-text-readability.md) | nên làm sau 1 để chọn cỡ chữ theo zoom mới |

Phase 1 và 2 độc lập; 3 làm cuối.

## Tiêu chí nghiệm thu
- Zoom mặc định: nhân vật cao ≥ 115 px trên màn 1080p (đo bằng ảnh chụp `UiCapture`).
- Boss CS0 cao ≥ 1,35× quái thường cùng khu; boss CS cao nhất ≥ 2× quái thường; boss không che hết màn ở zoom gần nhất.
- Tên quái cao ≥ 14 px ở mọi mức zoom, tên boss ≥ 17 px; cỡ chữ nhân theo `UiScale`.
- Tên không chồng lên thanh máu; quái ngoài 40 m vẫn ẩn tên như hiện tại.
- `dotnet test game/Core.Tests` xanh; build `game/VLKT.csproj` sạch; có ảnh chụp trước/sau ở 3 mức zoom.

## Không làm
- Không đổi va chạm, tầm đánh, bán kính kỹ năng (chỉ đổi hình hiển thị).
- Không đổi model/animation.

## Quyết định đã chốt (2026-12-21)
1. Kích thước boss ngừng tăng từ CS 10.
2. Boss thế giới dùng CS đang hiển thị; đổi kích thước khi CS đổi.
3. Không thêm thanh trượt cỡ chữ riêng; dùng `UiScale` chung.

## Kết quả (2026-12-21)
- Phase 1: camera mặc định 26 m (14–52, giảm từ 64 theo yêu cầu), zoom theo tỉ lệ 0,92/nấc, lưu `[camera] distance`.
- Phase 2: `Core/ActorVisualSize.cs` + `ActorVisualSizeTests`; boss đổi chuyển sinh hoặc đổi cờ boss thì dựng lại hình.
- Phase 3: tên vẽ 2D trong `OverheadBarLayer` qua `Presentation/OverheadName.cs` (15 px, boss 18 px, tên chồng nhau mờ đi, tối đa 80 tên); số sát thương và nhãn đồ rơi dùng `Label3D.FixedSize`.
- Ảnh kiểm tra: `captures/` (chạy `ui-capture readability`). Core tests 1790/1790 xanh; build VLKT sạch.
- Còn lại: tên vẽ 2D không bị nhà/cây che (giống WC3); boss đứng sau vật trang trí cao vẫn có thể bị che một phần.

## Vòng 2 (2026-12-21): to hơn và sửa model nhỏ xíu
- Hệ số phóng chung `ActorVisualSize.GlobalScale = 1.2` cho nhân vật, đồng hành, NPC, quái, boss (người ~2,3 m, boss CS0 3,24 m, CS10 4,92 m).
- Nguyên nhân NPC/quái nhỏ xíu hoặc to quá: chuẩn hoá chiều cao đo AABB mesh ở tư thế bind, bỏ qua xương. Ví dụ Nhân Sĩ Giang Hồ đo 2,05 m nhưng vẽ ra 0,80 m.
  Sửa: `Presentation/ModelBounds.cs` đo đỉnh đã skin ở khung đầu clip đứng yên, bỏ mesh/surface ẩn; dùng cho cả actor (`MainController`) và NPC (`WorldManager`).
- `ui-capture readability` in thêm dòng `[MODEL_H]` (chiều cao từng NPC/actor) để soát lại.

## Vòng 3 (2026-12-21): chữ giao diện
- Bậc chữ theme (`UI/Theme/VlktTheme.cs`): Tiny 12→14, Small 14→15, Body 16→17, Header 20→21, Title giữ 28; xuất lại `vlkt_theme.tres`.
- `UiSettings.SmallWindowBoost`: cửa sổ nhỏ hơn 1080p không co giao diện quá mức; giữ chiều rộng logic ≥ 1800 (để hàng đáy HUD không tràn) và cao ≥ 900. 1600×900 → ×1,07. Áp lại khi đổi kích thước cửa sổ, nhân với "Cỡ giao diện" trong Cài đặt.
- Chữ rất nhỏ ở 1600×900: ~10 px → ~12,4 px; chữ nhỏ ~11,7 → ~13,3 px.
- Ảnh soát: `ui-text/` (chạy `ui-capture after ui-text`) ở 1600×900 và 1920×1080; không thấy tràn chữ ở HUD, Hành Trang, Nhân Vật, Kỹ Năng, NPC, Tiến Cấp, Cài đặt, Nhiệm Vụ, Kết quả phụ bản.

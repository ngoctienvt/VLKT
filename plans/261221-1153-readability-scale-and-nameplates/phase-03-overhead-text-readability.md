# Phase 3: Chữ trên đầu và số sát thương

## Bối cảnh
- Tên actor: `Label3D` “Nameplate”, FontSize 22 (boss 30), OutlineSize 5, PixelSize mặc định 0,005 (`game/MainController.cs:1267-1276`). Ở zoom mặc định chỉ ≈ 5–7 px.
- Tên NPC/spawn tĩnh: `Label3D` FontSize 22 (`game/World/WorldManager.cs:1143-1150`).
- Nhãn vật phẩm rơi FontSize 30 (`MainController.cs:1069-1078`), dấu nhiệm vụ FontSize 76 (`Presentation/NpcMarkers.cs:27`).
- Số sát thương: `Label3D` FixedSize=false, 28–52 (`Presentation/FloatingTextPool.cs:20-31,55`).
- Thanh máu trên đầu đã vẽ 2D theo pixel trong `UI/Hud/OverheadBarLayer.cs` (neo bằng `UnprojectPosition`).
- Quy tắc ẩn/hiện, màu tên ở `Presentation/ActorOverhead.cs` (giữ nguyên).

## Hướng làm
Vẽ tên actor ở cùng lớp 2D với thanh máu, đơn vị pixel màn hình, nhân `UiSettings.UiScale`:
- Lý do: cỡ chữ không đổi khi zoom, luôn nằm đúng ngay trên thanh máu (hiện tại tên co theo zoom còn thanh máu không, nên lệch nhau), nét chữ sắc, theo thang UI người chơi chọn.
- Phương án nhẹ hơn nếu muốn ít sửa: giữ `Label3D` nhưng bật `FixedSize = true` + `NoDepthTest = true` và chỉnh `PixelSize`. Nhược điểm: không theo `UiScale`, vẫn phải tự canh vị trí với thanh máu.

## Việc cần làm
1. Đổi tên `OverheadBarLayer` → `OverheadLayer` (hoặc thêm `OverheadNameLayer` cạnh nó) để vẽ tên: font theme `VlktTheme`, viền đen 3–4 px, cỡ: quái 15 px, người chơi/NPC 15 px, boss 18 px đậm; tất cả × `UiScale`.
2. Thêm node đánh dấu nhẹ (ví dụ `OverheadName : Node3D` với Text, Color, IsBoss, Visible) thay `Label3D` “Nameplate”; `ActorOverhead.Update` ghi vào node này thay cho `Label3D` (giữ nguyên quy tắc ẩn xa 40 m, màu, chữ `CSx Lv.y`).
3. Áp dụng cho tên NPC trong `WorldManager.CreateSpawnVisual`.
4. Tránh chồng chữ: khi hai tên chồng nhau theo Y, ưu tiên mục tiêu đang chọn/rê chuột/boss; các tên còn lại hạ alpha. Giới hạn số tên vẽ mỗi khung (ví dụ 60 gần nhất) để giữ FPS.
5. Số sát thương: bật `FixedSize = true` + chỉnh `PixelSize` để số thường ≈ 20 px, chí mạng ≈ 30 px ở mọi zoom (giữ hiệu ứng nảy hiện có). Nhân thêm `UiScale`.
6. Nhãn vật phẩm rơi: cùng cách với số sát thương (FixedSize), ≈ 14 px.
7. Cập nhật `UiCapture` nếu nó tìm `Label3D` “Nameplate” theo tên.

## File
- Sửa: `game/UI/Hud/OverheadBarLayer.cs`, `game/Presentation/ActorOverhead.cs`, `game/MainController.cs`, `game/World/WorldManager.cs`, `game/Presentation/FloatingTextPool.cs`, (có thể) `game/UI/UiCapture.cs`
- Mới (nếu tách): `game/Presentation/OverheadName.cs`

## Kiểm tra
- Build `game/VLKT.csproj`; `dotnet test game/Core.Tests` (không đổi Core nhưng chạy một lần cuối).
- Chụp ở zoom gần/mặc định/xa và `UiScale` 1,0 và 1,5: đo cao chữ tên quái ≥ 14 px, boss ≥ 17 px.
- Bãi quái đông (≥ 20 quái): chữ không thành một mảng chồng chéo; FPS không giảm rõ.

## Rủi ro
- Vẽ 2D không bị che bởi địa hình/nhà: chấp nhận (WC3 cũng vậy); vẫn bỏ qua actor sau camera như thanh máu.
- Sửa file đang có thay đổi chưa commit (`MainController.cs`, `UiCapture.cs`): commit hoặc tách phần item-parity trước khi bắt đầu phase này.

Rollback: khôi phục `Label3D` “Nameplate” (giữ trong git).

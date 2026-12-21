# Phase 2: Kích thước boss theo chuyển sinh

## Bối cảnh
`game/MainController.cs:1206-1212` kẹp chiều cao hiển thị: quái thường 1,50–2,02 m, thú nhỏ 0,78–1,22 m, sinh vật tí hon 0,42–0,68 m, boss 2,30–2,95 m. Quái Tinh Anh (tên bắt đầu `★`) ×1,35 (`:1215`). Vòng chọn boss 0,85–1,35 m (`:1133`).
Chuyển sinh đã có sẵn trong snapshot (`MainController.cs:841-860`, `ActorInfo.ChuyenSinh`) nhưng `CreateActorVisual` chưa nhận tham số này.
Map gốc không scale boss theo CS, nên đây là quy tắc trình bày mới.

## Quy tắc đề xuất (Core, có test)
Tạo `game/Core/ActorVisualSize.cs` (thuần C#, không Godot):
- `BossHeight(int chuyenSinh)` = 2,70 + 0,14 · min(CS, 10) mét → CS0 2,70 m (≈1,5× quái 1,8 m), CS5 3,40 m, CS10 4,10 m (≈2,3×).
- `BossRingRadius(int chuyenSinh)` = 0,95 + 0,05 · min(CS, 10) → 0,95–1,45 m.
- Chuyển hằng số kẹp hiện có (`minH/maxH`, ×1,35 Tinh Anh) vào cùng file thành hằng có tên, để một chỗ quản lý.
Boss dùng chiều cao đích cố định theo CS (không kẹp khoảng như hiện tại) để mọi boss cùng CS to xấp xỉ nhau, bất kể model gốc cao hay thấp.

## Việc cần làm
1. Viết `ActorVisualSize` + `ActorVisualSizeTests` (assert đúng số ở CS 0, 5, 10, 15 → kẹp ở 10).
2. Thêm tham số `chuyenSinh` vào `CreateActorVisual` và truyền từ chỗ gọi `MainController.cs:882`.
3. Trong nhánh quái: nếu `isBoss` thì `modelScale = BossHeight(cs) / rawH`; vòng chọn dùng `BossRingRadius(cs)`.
4. Boss thế giới đổi CS khi đang sống: khi CS trong snapshot khác CS lúc dựng node thì cập nhật `realModel.Scale`, `headHeight` của nameplate/thanh máu và bán kính vòng (lưu CS vào meta của node).
5. Nâng `headHeight` theo chiều cao mới để tên và thanh máu không chìm vào model.

## File
- Mới: `game/Core/ActorVisualSize.cs`, `game/Core.Tests/ActorVisualSizeTests.cs`
- Sửa: `game/MainController.cs` (CreateActorVisual và vòng cập nhật snapshot)

## Kiểm tra
- `dotnet test game/Core.Tests --filter "FullyQualifiedName~ActorVisualSize"`.
- Chụp một boss CS0 và một boss CS cao cạnh quái thường; so chiều cao pixel với tiêu chí trong plan.md.

## Rủi ro
- Model boss to che hiệu ứng kỹ năng của chính boss: kiểm tra 2–3 boss có chiêu AoE dưới chân.
- Hitbox/click chọn theo bán kính cũ: chỉ đổi hiển thị; nếu chọn bằng raycast vào mesh thì vẫn đúng.

Rollback: đặt `BossHeight` trả về 2,6 cố định.

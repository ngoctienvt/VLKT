# Giai đoạn 3: Giao diện

## File

- Tạo `game/UI/Common/ElementDamageBar.cs` (thanh một hoặc nhiều đoạn màu), `game/UI/Hud/BossDpsBoard.cs`, `game/UI/Windows/BossDpsWindow.cs`, `game/UI/DamageSourceLabels.cs`.
- Sửa `HudRoot.cs`, `GameHud.cs` (đăng ký cửa sổ `boss_dps`), `Keybinds.cs`, `UiCapture.cs`, `docs/content-inventory.md`.

## Các bước

1. `DamageSourceLabels`: đổi mã thành tên. Kỹ năng lấy từ `Content.Skills`; thú từ `CuongThiData.ByUnit`; độc thêm "(độc)"; trừ máu thêm "(trừ % sinh lực)". Các tên cố định: Đánh thường, Mật Tịch Giang Hồ, Hiệp Khách, Phản đòn, Cơ chế phụ bản. Không tra được thì hiện mã, không để trống.
2. `BossDpsBoard`: mỗi người một thanh ghép ba đoạn màu (`ElementDamageBar`). Đặt dưới `Zone` trong cột phải. Dùng `HudPanel`, `ScreenKit.Text` và cách so khoá trước khi dựng lại như `ChienTichBoard`. Tô màu dòng của mình. Có nút thu gọn, nhớ trạng thái trong `user://settings.cfg`. Khi boss chết, tiêu đề đổi thành "Đã hạ trong mm:ss". Ẩn khi về thành.
3. `BossDpsWindow` kế thừa `GameWindow`: hàng chọn boss (chỉ hiện khi có từ hai bảng), cột người chơi, cột kỹ năng. Mỗi dòng có thanh một màu, số, % và hệ số ngũ hành nếu khác 1. Mặc định chọn chính mình; giữ lựa chọn và vị trí cuộn khi làm mới.
4. Xanh lá là có lợi, đỏ là bất lợi, xám là trung tính; ba màu khai báo một chỗ trong `UiColors`. Rê chuột vào thanh hiện chữ giải thích và lý do (ví dụ "Độc không xét ngũ hành"). Cuối cửa sổ có chú thích màu. Tiêu đề hiện hệ boss bằng `ElementIcon`.
5. Phím `F10` trong nhóm "Mở bảng", đổi được như các phím khác.
6. Bảng kết quả phụ bản không đổi. Cửa sổ DPS vẫn mở được sau khi xong ải.

## Kiểm tra

- `dotnet build game/VLKT.csproj -v q`.
- Thêm bước chụp `UiCapture` cho 1 người, 4 người, hai boss, tên dài và cương thi nhiều dòng. Xem ảnh để chắc không tràn chữ và không che thẻ nhiệm vụ.
- Chạy hai bản game (chủ phòng và khách): số liệu khớp sau khi boss chết.
- Chạy cả bộ `dotnet test game/Core.Tests` một lần cuối.

# Phase 8 — Nghiệm thu

## 8.1 Tự động
- `dotnet build game/VLKT.csproj` và `dotnet test game/Core.Tests` pass, gồm test `UiTextFormatter` và test công thức lực chiến.
- Script chụp màn hình: chạy Godot 4.7.2 với tham số `--ui-capture`. Game tự mở lần lượt sảnh, HUD và từng cửa sổ, chụp ở 1920×1080, 2560×1440 và 3840×2160, lưu vào `plans/261217-1550-ui-ux-overhaul/after/`.
- Quét chuỗi: tìm trong `game/UI` các chuỗi `GODOT`, `REMAKE`, id dạng `snake_case` gán vào `Text`, các số cố định như `29760` và `100000`. Bỏ qua khung "Công cụ test".

## 8.2 Checklist thủ công (so với ảnh baseline)
- [ ] Không còn id thô hay số giả ở mọi màn.
- [ ] Công cụ test còn đủ: Test Nhanh, lệnh chat, Về Biện Kinh, Lưu.
- [ ] Không vùng HUD nào chồng nhau ở cả 3 độ phân giải.
- [ ] Chữ không bị cắt, tiếng Việt hiện đủ dấu.
- [ ] Mỗi cửa sổ mở được bằng phím và bằng nút, ESC đóng đúng thứ tự.
- [ ] Mọi ô, icon và chỉ số đều có tooltip.
- [ ] Mọi nút có trạng thái hover, pressed và disabled; nút bị khoá có lý do trong tooltip.
- [ ] Mọi thao tác quan trọng (mua đắt, vứt đồ, chuyển sinh, thoát game) có xác nhận.
- [ ] Co-op 2 instance: client làm mọi thao tác UI và host thấy đúng.

## 8.3 Bạn playtest
Một người chưa chơi bản gốc chơi 15 phút không có hướng dẫn: tạo nhân vật, nhận và trả nhiệm vụ, mua thuốc, mặc đồ, học kỹ năng, vào Tàng Kiếm. Ghi lại chỗ họ bị khựng, sửa rồi chạy lại checklist.

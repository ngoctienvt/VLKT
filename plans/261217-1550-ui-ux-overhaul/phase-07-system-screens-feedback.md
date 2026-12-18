# Phase 7 — Màn hình hệ thống và phản hồi

## 7.1 Menu ESC
Bấm ESC khi không có cửa sổ nào mở thì hiện menu ESC: Tiếp tục, Cài đặt, Phím tắt, Lưu game, Về Biện Kinh, Thoát ra menu chính (hỏi xác nhận, tự lưu trước khi thoát), Thoát game. Khi co-op thì không tạm dừng game, chỉ làm mờ nền.

## 7.2 Cài đặt (lưu vào `user://settings.cfg`)
- **Đồ hoạ**: độ phân giải, toàn màn hình hoặc cửa sổ, VSync, chất lượng (Thấp, Trung bình, Cao; gắn với `GraphicsUpgrade.cs`), giới hạn FPS.
- **Âm thanh**: Tổng, Nhạc, Hiệu ứng, Giao diện (gắn với `AudioManager.cs`).
- **Giao diện**: UI scale 100–200% (cho màn 2K và 4K), hiện hoặc ẩn số sát thương, thanh máu đồng minh, độ mờ chat.
- **Phím tắt**: đổi phím cho kỹ năng và cửa sổ, báo khi trùng phím, có nút khôi phục mặc định.

## 7.3 Chết và hồi sinh
Khi chết, màn hình chuyển xám và hiện bảng "Bạn đã trọng thương", kèm tên kẻ hạ gục. Có 2 lựa chọn: Hồi sinh tại chỗ (tốn vật phẩm, nếu có) hoặc Về thành, cùng bộ đếm ngược.

## 7.4 Phụ bản
- Vào phụ bản: biển tên và độ khó. Qua ải: "Ải 2 — tên ải".
- Kết thúc: bảng kết quả gồm thời gian, đánh giá, phần thưởng từng người (co-op), nút Rời phụ bản. Hết giờ thì bảng thất bại.

## 7.5 Phản hồi chung
- Lên cấp: hiệu ứng sáng quanh nhân vật, toast "Lên cấp 61", số điểm tiềm năng và điểm kỹ năng nhận được.
- Âm thanh UI: mở và đóng cửa sổ, bấm nút, nhặt đồ, mua bán, lỗi.
- Hiệu ứng chuyển cảnh nhẹ (mở cửa sổ phóng 95%→100% trong 0,12 giây), có tuỳ chọn tắt.
- Mọi thông báo lỗi bằng tiếng Việt dễ hiểu, không lộ id hay exception.

## 7.6 Hướng dẫn lần đầu
Lần đầu vào game, hiện 4–5 gợi ý ngắn trỏ đúng vào vùng UI: di chuyển, đánh, kỹ năng, nói chuyện NPC, mở túi đồ. Có nút "Bỏ qua" và tắt được trong cài đặt.

## File
`game/UI/Screens/PauseMenu.cs`, `SettingsWindow.cs`, `KeybindsWindow.cs`, `DeathScreen.cs`, `DungeonResultScreen.cs`, `TutorialHints.cs`, `game/UI/UiSettings.cs`. Sửa `Presentation/AudioManager.cs` và `GraphicsUpgrade.cs` để nhận cài đặt.

## Kiểm chứng
- Đổi cài đặt, thoát rồi mở lại game thì vẫn giữ.
- Đổi phím kỹ năng xong thì phím mới hoạt động ngay.
- Chết rồi hồi sinh đều chạy đúng ở host và client.

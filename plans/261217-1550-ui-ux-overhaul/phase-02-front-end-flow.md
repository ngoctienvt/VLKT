# Phase 2 — Luồng ngoài game

## Mục tiêu
Từ lúc mở game đến lúc đứng ở Biện Kinh, người chơi luôn biết đang ở bước nào, mỗi màn chỉ có một việc cần làm.

## Luồng
```
Màn tiêu đề → Menu chính ─┬─ Chơi đơn ───────────────┐
                          ├─ Tạo phòng co-op ────────┤→ Chọn/Tạo nhân vật → Màn tải → Vào game
                          ├─ Vào phòng bạn bè (IP) ──┘        (kết nối thất bại → báo lỗi, quay lại)
                          ├─ Cài đặt (phase 7)
                          └─ Thoát
```

## 2.1 Màn tiêu đề và menu chính
- Nền là ảnh minh hoạ gốc (ảnh banner trong `FrameUI_DangNhap*`) hoặc cảnh 3D Biện Kinh với camera bay chậm. Logo "Võ Lâm Kỳ Truyện", số phiên bản nhỏ ở góc.
- Các nút xếp dọc, cỡ lớn, có hiệu ứng hover và âm thanh.
- Bỏ chữ "GODOT 4.7 REMAKE".

## 2.2 Chọn và tạo nhân vật
- Danh sách nhân vật đã lưu đọc từ `saves/` (tên, phái, cấp, CS), có nút Xoá (hỏi xác nhận) và Tạo mới.
- Màn tạo nhân vật dựng theo `FrameUI_DangNhap2`: lưới 19 icon nhánh phái bên trái. Bên phải là model 3D xoay chậm của phái đang chọn, kèm mô tả ngắn (vũ khí, hệ Ngũ hành, ngoại hay nội công, độ khó).
- Ô tên có kiểm tra: không rỗng, độ dài 2–16, không ký tự lạ. Lỗi hiện ngay dưới ô.
- Giữ ô Chế độ Test Nhanh, bật sẵn như hiện tại. Đặt trong khung "Công cụ test" có nhãn rõ ràng, ghi ngắn gọn từng thứ nó cho (Cấp 100, CS4, kỹ năng Lv.10, 100k Bạc, 10k Vàng).

## 2.3 Sảnh co-op
- Tạo phòng: hiện IP Radmin của máy chủ với nút "Sao chép", danh sách người chơi đã vào (tối đa 4) và nút "Bắt đầu".
- Vào phòng: ô IP có kiểm tra định dạng, nút "Kết nối" chuyển sang trạng thái "Đang kết nối…" kèm nút Huỷ. Chỉ ẩn sảnh khi đã kết nối thành công. Thất bại hoặc hết 10 giây thì báo lỗi dễ hiểu ("Không tìm thấy phòng ở 26.x.x.x. Kiểm tra Radmin VPN.").
- Lệch phiên bản giao thức (theo phase 3 của plan VFX) thì báo rõ hai phiên bản.

## 2.4 Màn tải và chuyển khu vực
- Màn tải có ảnh nền, tên khu vực, thanh tiến độ thật (nạp terrain, doodad, model) và một mẹo chơi ngẫu nhiên.
- Dịch chuyển giữa các khu vực dùng mờ dần về đen rồi hiện lại, kèm biển tên khu vực trong 2 giây.

## File
`game/UI/Screens/TitleScreen.cs`, `CharacterSelectScreen.cs`, `CharacterCreateScreen.cs`, `CoopLobbyScreen.cs`, `LoadingScreen.cs`, cùng `.tscn` tương ứng. Sửa `MainController.cs` ở `StartHostGame`, `StartJoinGame` (thêm callback thành công/thất bại) và chỗ dịch chuyển khu vực.

## Kiểm chứng
- Đi hết luồng: chơi đơn, tạo phòng, vào phòng với IP sai, vào phòng với IP đúng (2 instance).
- Mọi nút đều có trạng thái hover và disabled, phím Enter và Esc hoạt động đúng ở từng màn.

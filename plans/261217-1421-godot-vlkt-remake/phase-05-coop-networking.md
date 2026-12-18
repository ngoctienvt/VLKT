# Phase 5 — Co-op qua Radmin

## Mô hình
Host-authoritative: máy host chạy mô phỏng (Game Core) + là người chơi; client gửi lệnh (đi, đánh, dùng kỹ năng, dùng đồ, hội thoại), nhận trạng thái. Godot `ENetMultiplayerPeer` + `MultiplayerSynchronizer`/RPC.

## Việc cần làm
1. Lobby tối đa **4 người**: host tạo phòng (cổng cố định), client nhập IP Radmin (26.x.x.x); kiểm tra phiên bản game + hash dữ liệu khi join.
2. Đồng bộ entity theo vùng quan tâm (chỉ khu người chơi đang ở); nội suy phía client; dự đoán di chuyển của nhân vật mình.
3. Lệnh kỹ năng/đánh: client gửi ý định → host xác nhận → phát kết quả + VFX.
4. Save trên host: tự lưu định kỳ + khi thoát; backup xoay vòng; mỗi người có thư mục nhân vật riêng. Tuỳ chọn: xuất/nhập nhân vật để mang sang host khác.
5. Rớt mạng/vào lại giữa chừng.
6. Tuỳ chọn sau: server headless (`--headless`) để 1 máy chạy phòng lâu dài.

## Xác minh
- 4 máy qua Radmin chơi 2 giờ: không lệch máu/vị trí, không mất đồ, save đầy đủ.

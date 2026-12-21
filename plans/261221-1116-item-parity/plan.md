# Đối chiếu vật phẩm VLKT

1. Đối chiếu mã rơi, bán và nâng cấp với zpa, zoJ và dữ liệu sandbox.
2. Sửa sai lệch có bằng chứng, giữ mã lưu, dùng cùng chỉ số cho chiến đấu và tooltip.
3. Kiểm thử số cụ thể, kiểm tra build, ghi lại phần chưa xác minh.

## Kết quả

- Đã rà 2.201 mã zpa. Dữ liệu bổ sung gồm 149 khoảng cấp và bậc, 373 đầu ra cửa hàng cố định, 43 mã rơi theo hệ 16. Đã xử lý riêng các ô 348, 668–672, 747 và 748.
- Rà soát phát hiện hai cặp Tử Kim trùng tên, trang bị cũ thiếu cấp yêu cầu, nâng cấp mất đá và so sánh sai phần trăm. Đã sửa và kiểm thử. 35 đường dẫn icon được bổ sung khi chạy trình trích xuất.
- Godot build thành công. 1.779 kiểm thử Core đạt. [Hành trang](../reports/gear-tooltip/1600x900_inventory.png) và [nâng cấp](../reports/gear-tooltip/1600x900_upgrade.png).
- Chưa xác minh toàn bộ hiệu ứng bộ, vật phẩm tiêu hao, ngoại hình vật phẩm nằm đất và các công thức có tên khác giữa cửa hàng và zpa bằng giao dịch trực tiếp trong map gốc. Các mã khác tên trong variants của trình trích xuất dựa trên thứ tự nhóm và thông tin ô bán. Bản lưu cũ đã gộp hai biến thể Tử Kim không có thông tin để tách ngược.

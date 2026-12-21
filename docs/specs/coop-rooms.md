# Phòng co-op

- **Chơi đơn** dùng Godot OfflineMultiplayerPeer, không mở cổng phòng.
- **Tạo phòng co-op** mở phòng đến khi người tạo thoát. Bạn bè bật cùng mạng Radmin VPN, chọn **Vào phòng bạn bè**, chọn phòng rồi chọn nhân vật. Phòng đầy sẽ bị khóa.
- **Phòng độc lập** chạy `run-room.bat` ở thư mục gốc trên Windows có .NET SDK và Godot Mono. Giữ cửa sổ máy chủ mở, chạy game riêng và tham gia như khách. Người tạo có thể thoát game. Tắt cửa sổ máy chủ, tắt máy hoặc mất VPN sẽ làm gián đoạn phòng. Không chuyển host tự động. Hãy để người chơi rời phòng trước khi tắt máy chủ.

Host phát tên nhân vật chủ phòng (hoặc “Phòng độc lập”), số người và cổng mỗi giây trên adapter Radmin. Danh sách loại phòng sau 5 giây không nhận tin. Khi không thấy phòng, kiểm tra firewall UDP 47777 và cổng game 7777–7781. Có thể nhập IPv4 hoặc IP:cổng, trên máy chủ có thể dùng 127.0.0.1. Dùng cùng bản game và dữ liệu.

## Nhân vật cá nhân

Màn tạo nhân vật điền sẵn tên võ hiệp có dấu. Bấm **Đổi tên gợi ý** hoặc sửa trực tiếp. Solo và co-op dùng chung danh sách nhân vật tại `saves/_personal/<mã nhân vật>/character.json`. Bản thử cũ vẫn ở `saves/` và không được tự nhập. Test Nhanh mặc định tắt và không ghi vào save cá nhân.

Mỗi người gửi dữ liệu nhân vật cho host khi vào phòng. Host mô phỏng trận đấu và gửi cập nhật riêng cho máy sở hữu nhân vật. Hai máy có thể dùng trùng tên. Cần cùng phiên bản game, dữ liệu và giao thức mạng (bản 9).

- Game kiểm tra túi đồ, trang bị, cấp và hoàn thành nhiệm vụ mỗi 0,5 giây. Các thay đổi còn lại như kinh nghiệm, vị trí và tiền được kiểm tra mỗi 2 giây. Game ghi nền khi có thay đổi, giữ ba bản dự phòng và thử đọc bản gần nhất nếu JSON chính bị cắt hỏng.
- Có thể dùng `-save` hoặc **Lưu game**. Khi thoát qua menu hoặc đóng cửa sổ, khách chờ host gửi bản cuối tối đa 3 giây. Nếu mất kết nối đột ngột, bạn chỉ giữ được tiến trình đã ghi trên máy. Thời gian thực tế phụ thuộc mạng và tốc độ ổ đĩa.
- Chỉ chơi với người tin cậy. Dò phòng giới hạn trên Radmin nhưng cổng game vẫn có thể nhận kết nối từ các mạng khác. Chưa xác thực tài khoản hay chống sửa save. Host có thể xem và thay đổi tiến trình nhân vật tham gia phòng.

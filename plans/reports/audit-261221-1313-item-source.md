# Đối chiếu vật phẩm và phó bản VLKT 2.396

## Phạm vi và cách đọc

- [Danh mục](item-261221-1313-catalog.csv) có 3.449 ID. Test mặc lần lượt 2.690 trang bị, yêu cầu có modifier, giá trị hữu hạn và chỉ số HP/MP hợp lệ. Bộ trích so chỉ số và ô trang bị trong phần giao của sandbox với buildGear, không phát hiện lệch. Chưa kiểm độc lập mọi tổ hợp cộng dồn khi thực chiến.
- [Đối chiếu zzK](zzk-261221-1313.csv) ghép 501 ID theo khóa, không dùng vị trí dòng. Theo zpD dòng 129477, 232 có nhánh xử lý, 244 không qua sử dụng trực tiếp, 25 thuộc loại có xử lý nhưng không có nhánh riêng. Sáu mã 205–207, 217, 375–376 không có nhánh zCP. 19 mã còn lại thuộc loại 15 ngoài các nhánh z1U 454–457 và 497–501. Không tự đặt công dụng. Các ID ngoài zzK và ngoài trang bị gồm 246 orig_ của shop, 5 mat_, 6 gem và Hồi Sinh Đan. Không coi mọi đầu ra shop là vật phẩm bấm dùng. Chưa mô phỏng hết giao dịch NPC.
- [Bảng rơi](drops-261221-1313.csv) có 6.948 dòng cho CS 0–12, 86 bảng tham chiếu bởi 117 ải của 15 phó bản và 5 bảng ngoài danh sách ải. Cột source_branch dẫn tới nhánh JASS theo hệ thống. p là xác suất từ cấu hình hiện tại sau khi chia trọng số và loại trừ, với điều kiện đủ CS, đúng ải, đúng lượt và chưa nhận nếu once. Có dòng cho CS không đủ điều kiện vào cửa. clear chỉ xét lúc hoàn tất mục tiêu. no_table_roll không loại trừ thưởng cá nhân, rương xử lý bằng code hoặc cơ chế riêng. CSV không phải phép đo độc lập từ bản Warcraft. Kiểm thử kiểm tra ID và số lượng hợp lệ, thêm các ca số cụ thể cho các nhánh đã sửa.

## Thay đổi đã kiểm tra

- zoM/zoI và zpa có 95 bộ, 321 món gốc. Giữ thứ tự nhánh. Bộ 20 Phạn Âm thiếu mốc 2 món do nguồn lặp bộ 19. Bộ 45 lấy 30% theo nhánh đầu, nhánh 35% không tới được.
- Bổ sung các nhánh dùng thuốc, quả, kinh thư, chân nguyên, kỹ năng Đồng Hành, Uẩn Linh, ngọc, triệu hồi, phá khiên và Hóa Cảnh. Đủ 10 kinh mạch cần dùng Hồi Tiên Đơn để lên tầng, cộng 130 điểm. Đồng Hành chọn qua NPC, từ chối thu hồi khi đầy hoặc đã học kỹ năng. 428 dùng 5 lần, 429–450 mỗi loại 1 lần, +3 Kinh Mạch mỗi lần.
- Tách thưởng lượt cuối của Tử Quang Các, Lương Sơn Bạc và Sát Thủ Đường. Lương Sơn Bạc chọn một mảnh D1–D6 theo trọng số 7/7/7/7/7/15. Sửa thưởng Thiên Môn Trận và bạc Yến Tiệc. z1T cho lửa ở ải 7, zoy dùng số nguyên 0–100 và ngưỡng 5 ở từng ải. zXf cho từng người 2×ải đến 2×ải+6 Thiên Thạch ở ải 2–6 Quỷ Môn Hồi Lang.
- Giữ thưởng mốc đang rơi xuống đất theo người nhận khi có hoạt bát. Các nhánh thưởng cá nhân mới chuyển vào túi hoặc hàng đợi nếu đầy. Tách boss thế giới gọi bằng vật phẩm khỏi thông báo chết của lịch định kỳ.

## Xác minh

- [51 test tập trung](item-focus-1313.log), [1.857 test Core](item-full-1313.log), [build Godot](item-build-1313.log) đạt. [Godot headless](chest-261221-1313-isolated.log) xác nhận rương ải 18 Sát Thủ Đường tồn tại sau dọn ải và rơi thưởng. Lần đầu có lỗi bind ENet do cổng đang dùng. Lần sau kiểm trước UDP và đặt VLKT_PORT=39137 trong tiến trình kiểm thử, không có ERROR hoặc Exception. Không đổi cổng game mặc định.
- Dùng PowerShell với đường dẫn và thư mục làm việc tường minh, kiểm mã thoát, lọc log và kiểm dấu kết thúc. Lỗi sandbox Windows 3 trước đó phải chạy qua cơ chế phê duyệt. Chưa thay đổi cấu hình máy.

## Còn khác hoặc chưa xác nhận

- lQze7 chạy mỗi 957 giây, chọn đều n0BH, n0BJ hoặc n0BI. zKl giới hạn 666 giây. Ba bảng có đúng lệnh và ba lượt xu + số người trong bài kiểm thử. Chưa có lịch sinh tương ứng trong game. Duyệt tự động từ chối thay đổi chung lịch boss, thưởng khu vực và chặn rơi mặc định. Chưa loại trừ rơi thêm từ bảng mặc định khi boss triệu hồi không có bảng riêng. Chưa kiểm thực chiến nhiều người, đủ 11 boss gọi bằng vật phẩm, UI Đồng Hành hay phá khiên 416.
- S85 trừ 0,7 giây trong z_N thu thập. Chưa thấy luồng thu thập tương ứng để gắn hiệu ứng cấp 2 Đồng Hành. Rương tài nguyên dùng công thức khác. Chưa xác nhận mọi nguồn nhận Hồi Tiên Đơn, mọi nhánh thưởng ngoài bảng, cách giao trực tiếp Vpm hay toàn bộ lịch sự kiện.

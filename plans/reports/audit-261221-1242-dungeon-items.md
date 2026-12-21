# Rà soát vật phẩm và phụ bản ngày 21/12

**Kết luận**. Có sai lệch với bản gốc. Đã sửa các lỗi liệt kê bên dưới. Kiểm thử danh mục không đủ chứng minh mọi hiệu ứng trùng JASS.

## Phạm vi

- [Danh mục sau khi nạp](item-261221-1242-catalog.csv) có 3.449 mã. 2.690 món có thể mặc đều qua thao tác trang bị, sinh chỉ số hữu hạn và tính được HP/MP. 2.615 mã có bậc được kiểm tra thêm ở +0, +7, +15. Cột jass bằng 0 nghĩa là không dùng liên kết 1–501. Các biến thể trang bị có hệ mã riêng.
- 20 thuốc hồi phục được kiểm tra tiêu hao, thời gian chờ và 10 nhịp hồi. 30 dược phẩm bổ trợ được kiểm tra tạo buff, thời hạn và từ chối dùng trùng. Ngoài ra có 3 phù, 8 dụng cụ, 6 đá, 7 vật phẩm tiêu hao, 1 Tu Chân Yếu Quyết và 684 mã khác gồm cả nguyên liệu, thao tác cửa hàng và vật phẩm dùng theo ngữ cảnh.
- 15 phụ bản, 117 ải, 86 bảng khai báo trong ải, 5 bảng bổ sung theo mã quái. Tổng 233 dòng quy tắc. Kiểm tra các tham chiếu, trọng số, số lượng và cờ xác suất cố định.
- [Xác suất tính từ dữ liệu game](drops-261221-1242.csv) tính theo từng dòng tại CS0–12, kể cả mức có thể chưa vào được ải. Chance là xác suất 0–1 cho từng mã mỗi lần quay, có tính trọng số và điều kiện trượt nhánh trước. Nếu oncePerRun bằng 1, xác suất chỉ áp dụng trước khi đã rơi. Otherwise nhận phần bù xác suất của nhánh. Stage chỉ thay đổi cho Thái Hư. Bảng không bao gồm tiền, sách cấp riêng, thưởng mốc hoặc thưởng rương lập trình riêng. Đây là số liệu runtime để so sánh, không phải bản trích độc lập từ JASS.

## Thay đổi và bằng chứng

Các dòng sau tham chiếu bản deob.j trong data/_spike.

- Tàng Kiếm, dòng 96253–96286 và 96636–96705. Mê cung không nhận thưởng boss. Cửu Tuyệt Kiếm Ma ở ải hiển thị 7 nhận đúng mốc 6. CS2 có 40% rơi một món cao cấp, chia 3/4 và 1/4 giữa hai nhóm. Bạc rương theo CS thấp nhất, không nhân thêm Địa Ngục hoặc chia cho người đứng cạnh.
- Giữ rương qua bước dọn quái. Nhất Phẩm Đường, dòng 97724–97737, mỗi rương có ba nhánh bằng nhau gồm 10–15 Thiên Thạch, 40 vàng hoặc 40.000 chân khí. Sửa mốc thưởng cuối sang ải hiển thị 5.
- Thái Hư, dòng 98032–98138. Giới hạn ba vật phẩm hiếm theo lượt, mở ở ải 1/4/8. Hạt giống có xác suất (10 + ải + CS)%. Ở CS8, xác suất ba nhánh phù lần lượt là 8%, 7,36% và 6,7712%. Ải cuối vẫn quay bảng thường trước khi cộng thưởng cuối.
- Tần Lăng, dòng 97364–97390. Ba boss phụ quay tiền xu ba lần độc lập và cộng số người chơi. Gắn bảng cho n0BH, n0BI, n0BJ và nhóm boss triệu hồi theo mã gốc.
- Bổ sung sách Thái Dịch 12 tầng theo người hạ và điều kiện CS, thưởng Kinh Mạch theo người vượt tầng, Sổ Tay Trống theo zoy và thưởng mốc bị thiếu. Khi đầy túi, hàng cấp trực tiếp có thể chờ nhận.
- Tu Chân Yếu Quyết theo z_g và dòng 102368 tăng 1 cấp Mật Tịch, thêm 30 lực chiến. Tàn Quyển dùng để nâng Yếu Quyết theo zs3a dòng 139360. 12 ô nâng cấp dùng chung công thức với thao tác trong Mật Tịch. Loại 45 mã menu không có chỉ số khỏi nhóm mặc được.

## Xác minh

[Core](core-261221-1242.log) đạt 1.836/1.836. Build Godot thành công. [Sát Thủ Đường](chest-261221-1242.log) giữ rương và rơi đá cấp 4. [Tàng Kiếm](loot-261221-1242.log) hạ boss, nhặt Tham Lang Tiêu và hồi thành. [Ảnh kết quả](dungeon-loot/1280x720_result.png).

## Chưa xác minh

- Chưa đối chiếu độc lập từng hệ số của toàn bộ bảng rơi, hiệu ứng bộ, mọi vật phẩm theo ngữ cảnh và toàn bộ mô tả với bản gốc. Việc mã quái trỏ đúng bảng không chứng minh đủ cơ chế triệu hồi, quyền nhận theo người gọi hay điều kiện xuất hiện trong map.
- Chưa kiểm thử xuyên suốt nhiều máy, phục hồi bản lưu đang mặc nhầm mã menu hoặc đi đủ 117 ải thủ công.
- Godot báo rò 1 texture và RenderingServer null lúc thoát lượt chạy có cửa sổ sau khi hoàn thành luồng nhặt và hồi thành.

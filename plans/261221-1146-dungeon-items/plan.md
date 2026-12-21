# Kiểm tra vật phẩm và phụ bản

1. Tái hiện boss cuối Tàng Kiếm, kiểm tra tạo đồ, hiển thị và nhặt.
2. Đối chiếu JASS với các bảng rơi, kiểm tra mã đầu ra, xác suất và hiệu ứng khi dùng.
3. Sửa nhãn chỉ số, kiểm thử Core, build và chụp lại giao diện Godot.

## Tiếp tục ngày 21/12

- Kiểm tra toàn bộ danh mục runtime và đường nhận thưởng, đối chiếu các nhánh JASS với bảng rơi.
- Sửa vòng đời rương, chuyển sinh đội, phần thưởng trực tiếp và xác suất có điều kiện. Giữ nguyên mã vật phẩm.
- Chạy kiểm thử tập trung, toàn bộ Core và build Godot. Ghi rõ sai lệch chưa có đủ bằng chứng.

## Kết quả kiểm tra

Đã rà danh mục, sửa các nhánh có bằng chứng và chạy kiểm thử. Xem [báo cáo và các giới hạn còn lại](../reports/audit-261221-1242-dungeon-items.md).

Khi chạy lại trên Windows, kiểm tra đường dẫn bằng Test-Path, dùng rg -g cho mẫu file, giữ mã thoát của dotnet và kiểm tra log xác nhận trước khi kết luận Godot đã chạy đúng kịch bản. Tham số kiểm thử rương là -- ui-capture after dungeon-loot dungeon-reward-smoke.

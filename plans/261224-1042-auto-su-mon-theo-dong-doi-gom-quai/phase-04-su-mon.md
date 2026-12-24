# Giai đoạn 4: Tự làm Sư Môn

## File
- Mới: `game/Core/AutoPlay/SuMonAutoTask.cs`, `SuMonOfferPicker.cs`, test; `game/AutoPlay/AutoPlayDriver.SuMon.cs`.
- Sửa: `AutoIntent.cs` (đi Sư Môn, nói chuyện, chọn, nhận mốc, hủy, về thành), `AutoPlayWindow.cs`, `QuestTracker.cs` (nút "Tự làm").

## Vòng lặp
Mỗi nhịp suy ra bước từ trạng thái thật, không lưu bước riêng. Nhờ vậy tắt game giữa chừng vẫn làm tiếp được.

| Trạng thái | Hành động | Lệnh có sẵn |
|---|---|---|
| Đang niệm Xa Phu hoặc đang chạy | Chờ | — |
| Xong nhiệm vụ hoặc chưa có, ở xa Chưởng Môn | Về sư môn | `su_mon_go` master |
| Cạnh Chưởng Môn, xong nhiệm vụ hoặc chưa có danh sách | Trả / xin danh sách | `shop_slot` 123 |
| Cạnh Chưởng Môn, đủ mốc | Nhận từng mốc tới hết | `shop_slot` 125 |
| Có danh sách | Chọn | `su_mon_pick` |
| Có nhiệm vụ, chưa ở bãi | Tới bãi | `su_mon_go` target |
| Ở bãi | Đánh, gom quái | bộ não |

- "Cạnh Chưởng Môn" là trong 6 m.
- Tới bãi: đặt neo vào nhóm mục tiêu gần nhất. Bãi trống quá 12 giây (hồi sinh 10 giây) thì gọi lại `su_mon_go`.
- Ưu tiên Tinh Anh nhiệm vụ khi nó xuất hiện. Nhiệm vụ Tinh Anh cần đứng trong 45 m quanh một con quái thường còn sống của loại đó thì Tinh Anh mới ra, nên không quét sạch bãi.
- Khi đang bị đánh mà cần đi: hạ hết quái đang đánh mình trước, tối đa 10 giây.

## Chọn nhiệm vụ
- Điểm = thưởng ÷ thời gian dự kiến. Boss tính thưởng ×2.
- Thời gian ban đầu theo khối lượng máu: quét 40 con khoảng 34 phần (đã gồm Tinh Anh giữa chừng), Tinh Anh 3 × 4 = 12 phần. Nhánh gom tốt thì chia phần quét quái cho số con trúng trung bình.
- Sau mỗi nhiệm vụ, cập nhật thời gian thật của từng loại để lần sau chọn sát hơn.
- Chỉ nhận boss khi cấp và chuyển sinh không thấp hơn boss, và chưa thua boss đó trong phiên.
- Người chơi chọn được: Tự động (mặc định), Ưu tiên boss, Chỉ quét quái.

## Sự cố

| Tình huống | Xử lý |
|---|---|
| Hết thuốc, máu dưới 50%, không bị đánh | Lùi ra ngoài tầm phát hiện, nghỉ tới 80%, tối đa 90 giây |
| Hết thuốc, máu dưới 30%, đang bị đánh | Chạy khỏi tầm kéo rồi nghỉ (nhân vật nhanh hơn quái) |
| Nghỉ 90 giây vẫn dưới 50% | Về sư môn nghỉ tiếp; 3 lần liên tiếp thì dừng, báo lý do |
| Chết | Về thành miễn phí rồi quay lại; không dùng Hồi Sinh Đan |
| Chết 2 lần ở cùng nhiệm vụ | Hủy, đánh dấu mục tiêu quá sức trong phiên, chọn nhiệm vụ khác |
| 3 nhiệm vụ liên tiếp phải hủy | Dừng, báo cần lên cấp hoặc nâng đồ |
| Boss rời đi | Hủy, chọn lại |
| `su_mon_go` thất bại | Thử lại sau 2 giây, tối đa 3 lần, rồi hủy nhiệm vụ |
| Chưa vào môn phái | Không cho bật, báo lý do |

Bậc nhiệm vụ tăng theo điểm tích lũy và hủy không làm giảm, nên lý do dừng vì quá sức phải nói rõ điều này.

## Kiểm thử
- Từng dòng của hai bảng trên có test.
- Vòng đầy đủ trong Core với `SuMonRules` thật, 20 nhiệm vụ, hạt giống ngẫu nhiên cố định.
- Bản smoke mới `auto-sumon-smoke`: 20 nhiệm vụ trên host, in số nhiệm vụ, số lần chết, số lần kẹt.
- Quét đường đi: mọi mục tiêu quái Sư Môn đều có đường từ thành và về Chưởng Môn của cả 10 phái.
- Trên client: kiểm tra số còn lại cập nhật sau mỗi lần hạ quái.

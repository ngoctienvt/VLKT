# Nghiệm thu Auto: Sư Môn, theo đồng đội, gom quái (24/12/2026)

Các số trong game đo bằng bài chạy thử tự động, nhân vật được cộng thêm máu và công.

| Tiêu chí | Kết quả |
|---|---|
| 20 nhiệm vụ Sư Môn liên tiếp | Đạt: Thiếu Lâm 20/20, 764 giây trong game, 0 lần chết, 0 lần kẹt. Lượt này không ép chọn đủ boss và Tinh Anh. |
| Chết xong làm tiếp | Đạt sau khi sửa: trước đó Auto tự tắt khi hồi sinh về thành. |
| "Mở rộng" bật | Đạt: 5/5. |
| Nga My cấp 100, 100 điểm | Chưa đạt: 3/5 rồi dừng vì hết thuốc và nghỉ không hồi đủ máu. Nhân vật thử không mang thuốc. |
| Gom quái nhanh hơn không gom | **Chưa chứng minh được.** Thiếu Lâm xong 6 nhiệm vụ ở giây 419 (gom) và 443 (không gom); Côn Lôn xong 5 ở giây 464 và 467. Mỗi bên một lượt, bị ngắt trước mốc 600 giây. Không ai chết. |
| Theo đồng đội, hai máy | Đạt cả hai chiều, có đi Xa Phu. Khi cùng vùng: 94% và 96% thời gian ở trong 20 m. |
| Chi phí mỗi nhịp Auto | Giữa khoảng 2 ms, đông từ 48 quái khoảng 2–3 ms, 99% dưới 11 ms. |
| Core.Tests | 3165 đạt, 0 lỗi. Bản debug và bản phát hành đều build được. |

## Chưa kiểm trong game
- Theo đồng đội vào phụ bản và đi đò.
- Né vùng nguy hiểm (chỉ có test Core).
- Mở bản lưu cũ thật.
- Quái bị kéo quá tầm rồi bỏ về hồi đầy máu trong 10 phút.

## Ghi chú
- `NetProtocol.Version` 15 thành 16: cả phòng phải dùng cùng bản.

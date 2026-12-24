# Giai đoạn 6: Né vùng, bảng trạng thái, nghiệm thu

## Né vùng nguy hiểm
- File mới: `game/Core/AutoPlay/AutoDangerRules.cs`, test.
- Nguồn: cảnh báo mặt đất của chiêu (`HitEventDto.GroundWarning`) và vùng báo trước trong phụ bản (`OnDungeonTelegraph`).
- **Không phải vùng nào cũng nguy hiểm:** phụ bản dùng cùng sự kiện để đánh dấu chỗ cần đứng (xanh `#33dd77`, `#33ccff`). Thêm cờ nguy hiểm rõ ràng vào sự kiện thay vì đoán theo màu.
- Rời vùng theo đường ngắn nhất đi được, cách mép thêm 1 m, không chạy sang vùng khác.
- Đang niệm chiêu: chỉ cắt khi máu dưới 50%. Không né kịp thì đánh tiếp.
- Chỉ né ở mức Treo máy. Chiêu không có cảnh báo trong dữ liệu thì không né được, ghi rõ trong hướng dẫn.

## Bảng trạng thái và tổng kết
- Bảng nhỏ cạnh theo dõi nhiệm vụ: đang làm gì, còn mấy con, số con mỗi lượt gom, nhiệm vụ mỗi giờ, kinh nghiệm mỗi giờ, nút Tạm dừng.
- Khi dừng: thời gian, số nhiệm vụ, kinh nghiệm, cống hiến, số lần chết, lý do dừng.
- Nhật ký Auto ghi lý do chọn nhiệm vụ và lý do hủy gom.

## Nghiệm thu
1. Chạy từng tiêu chí trong `plan.md`, ghi kết quả vào `plans/reports/`.
2. Chạy toàn bộ `dotnet test game/Core.Tests` một lần, build `game/VLKT.csproj`.
3. Thử host và client, bản lưu cũ, phòng bật và tắt "Mở rộng".
4. Đo thời gian mỗi nhịp Auto với 48 quái quanh người; gom và ngắm không làm tụt khung hình.
5. Cập nhật `docs/che-do-auto.md` và dòng Chế Độ Auto trong `docs/content-inventory.md`.

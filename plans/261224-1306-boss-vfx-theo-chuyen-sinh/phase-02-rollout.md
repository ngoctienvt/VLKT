---
phase: 2
title: "Triển khai theo từng mốc CS0 đến CS12"
status: in-progress
dependencies: [1]
---
# Triển khai từng mốc chuyển sinh

[Thứ tự](plan.md) · [Danh sách](boss-list.md) · [Mẫu chuyển mã](phase-01-start.md)

## Quy trình lặp cho từng mốc

1. Đối chiếu lại ID và slot hiện hành. CS0 tính cả chiêu mẫu, còn 49 slot sau khi duyệt. Rà Tiêu Hàn n02R, Diêu Lập Thành n03B và Nguyệt Lượng Thố n08H qua mob-attacks, nơi spawn và JASS. Nếu chỉ đánh thường, ghi bằng chứng rồi đánh dấu không có kỹ năng riêng.
2. Gom các chiêu cùng chất liệu và cách phát trong mốc hiện tại. Tra cứu bản port đã có trước. Nếu chưa có, mở mẫu Eteru phù hợp, đọc đường gọi và chuyển mã hình học, shader, hạt, nhịp phát và thu hồi như giai đoạn 1. Ghi một dòng cho cả nhóm gồm ID áp dụng, file/hàm nguồn, preset đích và kết quả. Không lập báo cáo từng chiêu.
3. Dùng lại mã qua tham số theo chiêu. Ưu tiên override theo bước nếu hỗ trợ. Kiểm tra model dùng chung, giữ riêng RNG hiển thị. Khi chưa có mẫu phù hợp, giữ bản cũ, đánh dấu vướng, không tự chế.
4. So nhanh trước và sau trên một đại diện mỗi nhóm mới. Dùng lại kết quả qua các mốc. Không cần chụp lại hai phái, chạy lại Eteru hoặc đưa từng biến thể cho AI chấm. Chỉ xem thêm khi lệch phong cách, mất hình, sai vùng né, tụt FPS hoặc đổi cơ chế hiển thị.
5. Rà đủ ID trong mốc, ghi số đã làm và ngoại lệ rồi chuyển sang CS kế tiếp. Không phải xin duyệt từng boss.

## Gợi ý tra mẫu sau chiêu đầu

Trong D:\VFX\src, xem blocks/tidalCrest.js và blocks/elements/waterSplash.js cho sóng nước n05U.line, combat/lightning.js cho n05V.point, blocks/barrage.js và combat/archery.js cho n05W.point. Xác nhận bằng mã nguồn trước khi dùng.

## Kiểm tra gọn

- [ ] Soát tự động ID, bước, preset thiếu và thông số vùng trúng. Chạy VfxLab với mob-cast cho instant, line, point. Với attack, thử trong trận vì VfxLabMobCast chưa hỗ trợ. Kiểm tra đường phát đại diện trên host và client, thử chồng chiêu với đồng đội.
- [ ] Đạt khi nhìn rõ cải thiện ở góc chơi thường, hợp Côn Lôn và Minh Giáo Trận Kỳ, đúng hướng, nhịp và vùng trúng. Kiểm tra mức Thấp với hiệu ứng nặng. Khi lỗi, bật VLKT_FXDEBUG, lưu log trong _tmp/ và tháo liên kết mới ở bước lỗi để kiểm tra bản cũ.
- [ ] Khi sửa C# hiển thị chạy `dotnet build game/VLKT.csproj -v q`, test liên quan và `dotnet test game/Core.Tests` cuối đợt. Rà diff để tránh đổi Core, mạng, preset hai phái hoặc JSON sinh tự động.

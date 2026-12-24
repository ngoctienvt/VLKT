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

- [ ] Soát tự động ID, bước, preset thiếu và thông số vùng trúng. Chạy VfxLab với mob-cast cho instant, line, point. Dùng `mob-cast=<unitId>.attack` cho kỹ năng kích hoạt khi đánh và `mob-attack=<unitId>` cho đánh thường. Kiểm tra đường phát đại diện trên host và client, thử chồng chiêu với đồng đội.
- [ ] Đạt khi nhìn rõ cải thiện ở góc chơi thường, hợp Côn Lôn và Minh Giáo Trận Kỳ, đúng hướng, nhịp và vùng trúng. Kiểm tra mức Thấp với hiệu ứng nặng. Khi lỗi, bật VLKT_FXDEBUG, lưu log trong _tmp/ và tháo liên kết mới ở bước lỗi để kiểm tra bản cũ.
- [ ] Khi sửa C# hiển thị chạy `dotnet build game/VLKT.csproj -v q`, test liên quan và `dotnet test game/Core.Tests` cuối đợt. Rà diff để tránh đổi Core, mạng, preset hai phái hoặc JSON sinh tự động.

## Nhóm dùng lại từ CS2

[Ảnh 10 boss](boss-cs2.jpg). Đã chạy 31 chiêu CS2 trong VfxLab, thử vòng lửa và đánh thường ở mức Thấp. Chưa đo FPS hay thử co-op.

Gom theo hàm gốc, thứ tự loại bước và model. Trong 35 chiêu của 29 boss bậc cao, 34 có cùng `vfx.steps`. Riêng n0E2.line dùng 7 hướng thay cho 5, để `hornet_flight` đọc góc của từng chiêu. Đã triển khai CS3–12, giữ dữ liệu nhịp, vùng trúng và điểm phát của từng chiêu. Bảng ghi CS trong ngoặc, dùng cùng slot với cột đầu.

|Chiêu CS2|Hàm|Boss dùng chung cách dựng|
|---|---|---|
|n03A.point|zOf|n0DO (4)|
|n04H.line|zOo|n0AZ (4), n0DH (6), n0BX (7), n0EY (8), n0FC (10)|
|n04J.instant|zi8|n0E2 (3)|
|n04J.line|zmv|n0E2 (3)|
|n04J.point|ziS|n0DF (6)|
|n06V.point|zoB|n0E6 (9)|
|n06W.line|z2w|n0DN (3)|
|n06W.point|z2N|n0DR (6)|
|n08A.line|zLq|n07O (4), n0BF (6), n0EZ (8)|
|n08B.instant|zHf|n0DZ (8)|
|n08B.line|zHb|n0DZ (8)|
|n08B.point|zHp|n080 (5), n0DZ (8), n0DT (9), n0DU (10)|
|n08B.attack|zHW|n04M (3), n08D (4), n0BI (5), n0B7 (6), n0B8 (6), n0EV (7), n0BS (8), n0BY (8), n0DZ (8), n0DT (9), n0E9 (9), n0DU (10), n0FB (10), n0F3 (11)|

## CS3–12

[Ảnh đại diện từng bậc](boss-cs3-cs12.jpg). Đối chiếu 381 ID trên 104 boss. Trong đó 369 ID dùng thay thế hoặc bổ sung theo bước, 7 chiêu lướt dùng sự kiện tiếp đất, 5 attack NoVisual đi qua MobHit (n04O, n04Q, n07O, n07P, n08E). Tất cả 104 boss có hiệu ứng đánh thường. Xem cấu hình chi tiết trong [overrides.json](../../vfx-custom/overrides.json).

|Nhóm và mẫu|Mã Eteru và cách dựng trong game|
|---|---|
|Hố đen n075, n0FE|prismatic/solarLensing.js → SolarLensPreset, giữ viền Fresnel, xoáy, dải sáng Doppler và hạt hút vào tâm.|
|Càn Khôn n07Q, n0F3 và lửa n0DZ|duel/twinVortex.js → FireOrbitPreset, đọc hai đường quay từ bước ring.|
|Sét n0BG, n0DY, n0FE|combat/lightning.js → LightningImpactPreset, nhánh sét dày dùng storm_fork không rung, đèn hoặc vết cháy.|
|Băng n0BF, mưa lửa n0E9, mưa kiếm n0FF|ground/fractureDebris.js, elements/iceRibbons.js, combat/meteor.js → FaultBurstPreset, SkyfallPreset. Host chỉ gửi cảnh báo riêng khi FollowCaster. n05X và n0FF phát mưa kiếm theo điểm trúng thực tế.|
|Huyết thương n0BO, độc trùng n0E2|combat/crescentWave.js, barrage.js → CrescentWavePreset và VolleyPreset. Giữ hướng và thời gian bay gốc.|
|Trận pháp n07N, n081, n08F, n0C6, n0EZ, n0F1|Dùng bản chuyển mã của Minh Giáo Trận Kỳ với bán kính thế giới và nhịp từng chiêu. Không nhân thêm scale model cũ.|

VfxCoverageTests kiểm tra danh mục, đường quay và tác động khi rơi. Đã chạy 30 lượt mẫu VfxLab gồm hai lượt mức Thấp, đủ bốn slot Xi Vưu. Godot còn log chứng chỉ, cache shader và tài nguyên lúc thoát. Chưa đo FPS hoặc chạy co-op thực tế.

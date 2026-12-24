---
phase: 2
title: "Làm lần lượt 19 nhánh"
status: pending
priority: P1
dependencies: [1]
---
# Lịch đề xuất

Mỗi dòng là một đợt riêng. Số lượng gồm chủ động và bị động. Chiêu mẫu và kỹ thuật bên dưới là đề xuất để thử, phải kiểm tra mô tả và handler trước. Đường dẫn tính từ D:\VFX\src.

| Xong | Phái · nhánh | ID | Chiêu mẫu và điểm cần kiểm chứng | Tham khảo |
|---|---|---:|---|---|
| [ ] | Minh Giáo · Thánh Chiến | 15 | Liệt Diệm Trảm, hướng chém và nhịp lửa, tách hình hộ thể | blocks/combat/ribbonSlash.js + blocks/duel/infernoPlume.js |
| [ ] | Cái Bang · Ô Y | 14 | Khu Xà Côn Pháp, vệt theo đầu côn, điểm tiếp xúc | blocks/combat/ribbonSlash.js |
| [ ] | Cái Bang · Tịnh Y | 15 | Bá Vương Quyền, phân biệt lực quyền với chưởng, kiểm từng đợt | combat/explosion.js |
| [ ] | Dương Gia · Thương Kỵ | 15 | Phá Phong Thương, mũi thương và bề ngang đường trúng | combat/furrows.js |
| [ ] | Dương Gia · Cung Kỵ | 14 | Liên Xạ Thuật, số tên, hướng bay và nhịp chạm | combat/archery.js |
| [ ] | Võ Đang · Đạo Gia | 15 | Thái Thanh Kiếm Khí, đường bay và điểm dừng | blocks/combat/crescentWave.js |
| [ ] | Võ Đang · Tục Gia | 14 | Thất Tinh Quyết, kiểm đối tượng nhận và lúc hết hiệu lực | combat/groupWard.js |
| [ ] | Thiếu Lâm · Tục Gia | 15 | Kim Chung Tráo, khối chuông theo thân, lúc mất buff | combat/groupWard.js |
| [ ] | Thiếu Lâm · Võ Tông | 14 | La Hán Quyền, kiểm slot và thời điểm trúng | blocks/ground/fractureDebris.js |
| [ ] | Thiếu Lâm · Thiền Tông | 14 | Ngũ Chuyển Chỉ, kiểm số lần và mục tiêu thực | combat/flight.js |
| [ ] | Nga My · Phật Gia | 15 | Phổ Tế Chúng Sinh, phân biệt hồi phục với sát thương | blocks/elements/waterSplash.js |
| [ ] | Thúy Yên · Vũ Tiên | 15 | Đoạn Vân Quyết, kiểm hướng, vùng và dư âm | blocks/elements/iceRibbons.js |
| [ ] | Thúy Yên · Linh Nữ | 14 | Đào Hoa Chương, lớp hoa và mốc tác dụng | combat/mist.js |
| [ ] | Đường Môn · Ám Khí | 15 | Truy Tâm Tiễn, đối chiếu quỹ đạo, tách đòn trúng và độc | blocks/barrage.js |
| [ ] | Côn Lôn · Thiên Sư | 15 | Thiên Lôi Phù, đo từng vùng, dùng Bạo Lôi Phù kiểm phân biệt rộng và bán kính | combat/lightning.js |
| [ ] | Minh Giáo · Trận Binh | 14 | Kim Tỏa Trận, kiểm cả năm cờ, đợt cuối và hủy vùng, kiếm thật chỉ ở biên | blocks/combat/crescentWave.js |
| [ ] | Nga My · Tục Gia | 14 | Nguyệt Thực Khúc, kiểm nhịp sóng âm, tránh lặp hình cung | blocks/tidalCrest.js |
| [ ] | Ngũ Độc · Cổ Sư | 14 | Độc Cổ, xem khi nhiều người mang hiệu ứng và khi giải | combat/mistForces.js |
| [ ] | Ngũ Độc · Tà Hiệp | 15 | Ngự Thi Thuật, xác, thú và người mang buff khi đổi chủ thể | combat/mist.js |

## Một vòng cho mỗi nhánh

1. Chốt số trước khi dựng hình theo [quy trình nguồn](phase-01-start.md). Viết test tái hiện sai lệch, sửa dữ liệu qua saveDefinition và previous theo AGENTS.md. Chỉ thêm luật chung vào game/Core khi dữ liệu không diễn đạt được. Mỗi luật có test số chính xác. Dừng khi lỗi khóa, định danh hoặc dữ liệu cũ.
2. Tra Eteru từng chiêu. So với game/Presentation/Vfx, ưu tiên dùng lại FormationPreset, BodyPreset, SlashTrail, ElementMeshes khi phù hợp. Chuyển công thức và nhịp sang Godot, ghi file nguồn và Apache-2.0, giữ LICENSE/NOTICE. Không phụ thuộc ổ D khi chạy. Gắn qua vfx-custom/overrides.json, tránh đổi model dùng chung ngoài ý muốn.
3. Dựng một mẫu. Ví dụ Liệt Diệm Trảm có vệt theo đường chém, lõi nóng tại điểm trúng, lửa nhiều lớp tàn dần. Lấy thời điểm và phạm vi từ host. Bỏ lớp gây hiểu nhầm có sát thương kéo dài. So ảnh trước/sau với mẫu chuẩn, gửi duyệt trước khi nhân rộng thiết kế mới.
4. Hoàn thiện các ID còn lại. Giữ model đặc trưng, màu vật liệu thật, sét lam trắng có nguồn, tránh vòng phẳng và lóe mạnh. Tính từ thời gian và seed, bám dốc. Ghép ảnh cả nhánh để phát hiện chiêu khó phân biệt.
5. Chạy [nghiệm thu](phase-03-nghiem-thu.md) ngay tại nhánh. Chỉ đánh dấu xong khi mọi ID đạt cả hai cột. Nếu bị chặn, ghi lý do và tiếp tục phần độc lập.

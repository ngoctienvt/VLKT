---
title: "Rework VFX kỹ năng boss theo mã nguồn Eteru, CS0 đến CS12"
status: in-progress
priority: P1
created: 2026-12-24
---
# VFX boss từ CS0 đến CS12

Làm từng chiêu bằng cách chuyển mã và quy trình dựng hiệu ứng từ `D:\VFX` (Eteru của SunneV) sang Godot 4.7 C#. **Không nghiệm thu bản tự vẽ theo ảnh, đổi màu preset cũ hay chỉ ghi tên file tham khảo.** Chỉ thay phần hiển thị. Giữ nguyên cơ chế, nhịp, vị trí, vùng trúng và giao thức mạng.

## Chuẩn hình ảnh bắt buộc

**Dùng mã và quy trình dựng của Eteru. Lấy Côn Lôn và Minh Giáo Trận Kỳ đã rework làm chuẩn hình ảnh cuối trong game.** Mục tiêu là nhìn đẹp hơn rõ rệt so với VFX cũ ở góc chơi thật. Xem nhanh một chiêu đại diện mỗi nhóm mẫu mới, không so từng khung hình hay yêu cầu giống hệt. Dùng chung hệ preset native, bảng màu và cách quản lý hạt của game. Phân biệt đòn boss bằng hướng, nhịp và hình khối của chiêu gốc. Không tăng độ chói hoặc phủ đỏ đồng loạt theo CS.

|Chuẩn trong vfx-custom/overrides.json|Điểm đối chiếu trong game|
|---|---|
|Côn Lôn · CLTS_tiaset4, CLTS_tiaset6, CLTS_monsoonbolt|Sét lam trắng có lõi và nhánh, mây cho chuỗi sét từ trời, độ lóe khi trúng, vệt đạn và thời gian tan. Xem LightningImpactPreset, LightningDraw, StormCloud và LightningCarrierPresets.|
|Minh Giáo Trận Kỳ · minh_giao_tb_02/04/05/08/10|Kim, Thủy, Mộc, Hỏa, Thổ theo thứ tự. So giai đoạn tụ lực và phát trận, độ dày vật liệu, ánh sáng hắt nền, ranh giới có khối, điểm trúng trên mục tiêu. Xem NativePalette, MetalFormationPreset, ElementShaders và ElementVolumeShaders.|

Giữ model đặc trưng, hạn chế rung và lóe trắng, tránh vòng phẳng dán nền. Với boss lớn, chỉnh độ dày nét theo thân, giữ vùng trúng theo Core. Không đổi preset hai phái để ép kết quả so sánh.

## Phases

| # | Phase | Status |
|---|---|---|
| 1 | [Dựng và đối chiếu một chiêu CS0](phase-01-start.md) | Đã chạy n05S.line |
| 2 | [Làm lần lượt 13 mốc và kiểm thử](phase-02-rollout.md) | Đã triển khai CS0–12, còn kiểm tra co-op |

TRINH yêu cầu triển khai cả CS0 và CS1 trong đợt đầu. [Ảnh VfxLab](boss-cs0-cs1.jpg). Kiểm tra lại dữ liệu trước mỗi mốc vì bộ kỹ năng đang được cập nhật.

## Thứ tự thực hiện

[Danh sách 165 boss và số bước từng chiêu](boss-list.md). Lấy `sandbox.units.isBoss` và `chuyenSinh` gốc, nối `mob-skills.json` theo `unitId` phân biệt hoa thường. Bao gồm cả ngoài trời và phụ bản. Trong mỗi CS, sau chiêu mẫu, đi theo cấp rồi ID. Kiểm thử biến thể tăng CS ở nơi xuất hiện, tránh đếm lại cùng một bộ kỹ năng. Ví dụ Tần Lăng mở CS2 nhưng Tần Thủy Hoàng thuộc CS7. Khi kiểm tra thực chiến dùng `DungeonMobStats.BossTier`.

|CS|Boss|Chiêu cần rà|Tiến độ|
|---:|---:|---:|---|
|0|24|50|Đã gắn hiệu ứng và thử mẫu|
|1|27|83|Đã gắn hiệu ứng và thử mẫu|
|2|10|31|[Đã chạy 31 chiêu](boss-cs2.jpg)|
|3|17|56|Đã rà ID và thử mẫu|
|4|17|59|Đã rà ID và thử mẫu|
|5|17|61|Đã rà ID và thử mẫu|
|6|16|61|Đã rà ID và thử mẫu|
|7|13|49|Đã rà ID và thử mẫu|
|8|11|43|Đã rà ID và thử mẫu|
|9|4|16|Đã rà ID và thử mẫu|
|10|6|24|Đã rà ID và thử mẫu|
|11|2|8|Đã rà ID và thử mẫu|
|12|1|4|Đã rà ID và thử mẫu|

## Tiêu chí hoàn tất

- [x] 162 bộ, 545 ID kỹ năng gồm 148 instant, 146 line, 146 point và 105 attack. Đây là số cần rà, nhiều chiêu có thể dùng chung mã mẫu.
- [ ] Mọi chiêu được rà theo nhóm, xem ảnh đại diện và kiểm thử theo giai đoạn 2. Xi Vưu CS12 là boss cuối.
- [ ] Làm rõ 3 boss CS0 thiếu bộ và 8 attack thiếu bước VFX. Không thêm chiêu nếu thiếu bằng chứng.
- [x] Giữ giấy phép Apache-2.0, ghi nguồn và thay đổi khi chuyển mã. Lưu bản LICENSE và phần NOTICE áp dụng khi phân phối. Kiểm tra riêng thành phần bên thứ ba.

## Điểm còn mở

CS0–1 dùng 143 bước thay thế, 21 bước bổ sung, 3 hiệu ứng tiếp đất và có cấu hình đánh thường cho cả 51 boss. Trong 133 ID có 3 attack NoVisual dùng đường MobHit (n039, n04A, n04D). Tiêu Hàn, Diêu Lập Thành và Nguyệt Lượng Thố chưa có bộ kỹ năng, đã gắn hiệu ứng đánh thường. Kiểm tra tự động bằng VfxCoverageTests và xem mẫu bằng VfxLab, chưa đo trận co-op. CS2 đã thử đủ 31 chiêu và đánh thường của 10 boss trong VfxLab. Xem [13 nhóm dùng lại](phase-02-rollout.md#nhóm-dùng-lại-từ-cs2). CS3–12 đã rà 381 ID trên 104 boss. [Ảnh VfxLab CS3–12](boss-cs3-cs12.jpg). Đã thử đồng bộ qua ENet cục bộ. Còn kiểm tra FPS và co-op trên hai máy trong trận thật.

## Đòn đánh thường và đồng bộ

[Ảnh 19 nhóm đòn đánh](boss-basic-attacks.jpg). Đã gắn cấu hình riêng cho 165/165 boss, gồm 37 boss trước đây thiếu cấu hình. Chuyển 9 boss hệ độc từ buff pet_venom sang đòn phun độc hoặc đuôi độc. Hiệu ứng trúng dùng số thứ tự hành động và hướng từ host, giữ vị trí bám theo người trúng.

VfxLab boss-sync chạy hai peer ENet trong một tiến trình. Đã đối chiếu 184 sự kiện gồm 165 đòn trúng và 19 lần phóng đạn. Trong đó 18 đạn có hình, riêng n075 giữ đạn ẩn theo dữ liệu gốc. Đã đối chiếu thêm 140 sự kiện của n05S.line, n08B.instant, n0E9.point, n0FE.point và n0FE.line. Bài thử so dữ liệu sự kiện, hướng, vị trí trúng, hạt và loại hiệu ứng. Chưa đo độ trễ trên mạng ngoài. Trong VfxLab, n032 có ô trắng dưới chân từ trước lúc đánh trúng.

# Đặc tả Môn Phái: Thiếu Lâm

- **Ngũ hành**: Kim
- **Trạng thái**: `đối chiếu` — Đủ 3 nhánh `TLTG` (Tục Gia, B2=14), `TLVT` (Võ Tông, B2=1), `TLTT` (Thiền Tông, B2=2) đã port chuẩn từ JASS `Võ Lâm Kỳ Truyện v2.396`.
- **Nguồn**: `data/raw/war3map.readable.j`, `data/raw/abilities.json`, `tools/extract/data/skill-overrides/TLTG.json`, `TLVT.json`, `TLTT.json`.

## 1. Hệ phái và luật tiềm năng

| Hệ phái | Tiền tố map gốc | Mã `B2` | Vũ khí | Luật tiềm năng chênh so với mặc định | Model gốc |
|---|---|---|---|---|---|
| Thiếu Lâm Tục Gia | `TLTG` | 14 | Đao / Côn | +1 Ngoại công / Gân cốt (`z8k`) | `hero_thieulamdao5.glb` |
| Thiếu Lâm Võ Tông | `TLVT` | 1 | Triền Thủ | +1 Bạo kích & +1% ST bạo kích / 20 Thân pháp (`z8Z`) | `hero_thieulamquyennew6.glb` |
| Thiếu Lâm Thiền Tông | `TLTT` | 2 | Thiền Trượng | +1 Nội kích / Nội công (`z8Y`), +1% tốc xuất chiêu / 20 Thân pháp (`z8Z`) | `hero_thieulamtruong-ride2.glb` |

> Mỗi nhánh dùng bộ kỹ năng riêng (`thieu_lam_NN`, `thieu_lam_vt_NN`, `thieu_lam_tt_NN`). `TLVT` ô 3 (La Hán Quyền `C4B3`) chỉ có trong `war3map.w3a` (không có trong AbilityData.slk); extractor đã đọc thêm các ability chỉ có trong w3a nên nhánh Võ Tông đủ 14 kỹ năng (gồm Khinh Công).
> Các mục chưa mô hình hóa (ghi rõ trong `sources.unmodeled`): phản đòn cận chiến theo gân cốt & bật/tắt Kim Chung Tráo (`TLTG` ô 4), điều kiện chuỗi chiêu Tụ Khí (`TLVT` ô 7/8/10/11), công thức tăng sát thương theo ngoại phòng của Đại Tu Di Chưởng (`TLVT` ô 11), chuyển hệ Ngũ Chuyển Chỉ / Phá Ma Chú (`TLTT` ô 4/6), Kim Cang Bất Hoại (`TLTT` ô 7).

## 2. Bộ kỹ năng (ô 1–14 của map gốc)

| Ô | Tên | Phím | Loại | Yêu cầu học | Mana Lv1 (+/cấp) | CD | Mô tả gốc (Lv1) |
|---|---|---|---|---|---|---|---|
| 1 | Hỗn Nguyên Nhất Khí Công | - | Bị động | CS0 Lv1+1/cấp, 1đ | 0 (+0) | 0s | Hỗ trợ bị động - Thiếu lâm tục gia nhập môn tâm pháp, giúp nâng cao sinh lực bản thân / - Sinh lực tăng 1000 / Mỗi điểm gân cốt tăng 1 công kích ngoại |
| 2 | Thiếu Lâm Đao Pháp | - | Bị động | CS0 Lv5+1/cấp, 2đ, cần thieu_lam_01 Lv3 | 0 (+0) | 0s | Hỗ trợ bị động - Thiếu lâm tục gia đao thuật căn bản, nâng cao kỹ xảo dùng đao / - Công kích ngoại tăng 200 / - Lực tấn công kỹ năng dùng đao tăng 10% |
| 3 | Trảm Ma Đao Pháp | Q | Chủ động | CS0 Lv10+1/cấp, 2đ, cần thieu_lam_02 Lv3 | 15 (+3) | 0s | Chủ động tấn công - Thiếu lâm đao thuật sơ cấp, ra đòn nhanh khi đối kháng / - Vung đao liên tiếp về phía kẻ thù, gây 2 lần sát thương / - Công kích ngoại công 350% / Phật Đao Trảm Ma: 8% phát động / - Lực tấn công tăng 70% |
| 4 | Kim Chung Tráo | T | Chủ động | CS0 Lv20+2/cấp, 2đ, cần thieu_lam_01 Lv3 | 0 (+0) | 5s | Hỗ trợ phòng thủ chính diện - Thiếu lâm độc môn tâm pháp, tăng phòng ngự ngoại công / - Phòng ngự ngoại công tăng 27 điểm / - Khi bị tấn công cận chiến, phản đòn lại kẻ địch sát thương bằng 42 x gân cốt bản thân / - Mỗi giây tiêu hao 4 nội lực  / - Giãn cách 5 giây / [ Bấm thêm 1 lần để tắt kỹ năng ] |
| 5 | Thiếu Lâm Côn Pháp | - | Bị động | CS0 Lv30+2/cấp, 2đ, cần thieu_lam_02 Lv3 | 0 (+0) | 0s | Hỗ trợ bị động - Thiếu lâm tục gia côn thuật căn bản, nâng cao kỹ xảo dùng côn / - Tốc độ tấn công tăng 50 / - Lực tấn công kỹ năng dùng côn tăng 10% |
| 6 | Xá Thân Quyết | E | Chủ động | CS0 Lv40+2/cấp, 2đ, cần thieu_lam_04 Lv3 | 35 (+5) | 15s | Chủ động tấn công - Thiếu lâm ngoại gia tuyệt học, dễ dàng khống chế đối phương / - Lao vào kẻ địch chớp nhoáng / - Lực tấn công 1000% công kích ngoại công / - Ngắt kỹ năng kẻ địch đang thi triển và đẩy lui đối phương / - Bản thân hóa giải và miễn nhiễm trạng thái bất lợi trong thời gian thi triển / - Giãn cách 15 giây / Xả Thân Thành Phật: 8% phát động / - Khiến bản thân miễn nhiễm sát thương trong 5 giây |
| 7 | Nhiên Mộc Đao Pháp | R | Chủ động | CS0 Lv50+2/cấp, 2đ, cần thieu_lam_03 Lv3 | 40 (+8) | 3s | Chủ động tấn công - Thiếu lâm đao pháp trung cấp, hiệu quả khi đối kháng hệ mộc / - Tấn công địch tầm xa phía trước bản thân / - Lực tấn công khi chạm kẻ địch 1200% công kích ngoại công / - Sát thương mang ngũ hành Kim / - Giãn cách 3 giây / Nghiệp Hỏa Phần Ma: 8% phát động / - Lực tấn công tăng 100% |
| 8 | Phong Ma Côn Pháp | W | Chủ động | CS0 Lv60+2/cấp, 3đ, cần thieu_lam_05 Lv3 | 18 (+3) | 0s | Chủ động tấn công - Thiếu lâm côn thuật trung cấp, tấn công mục tiêu nhiều mục tiêu phía trước bản thân / - Vung gậy tấn công kẻ địch phía trước / - Công kích ngoại công 600% / - Tỉ lệ 20% khiến kẻ địch tê liệt 1 giây / Nhập Ma Cầu Phật: 8% phát động / - Lực tấn công tăng 70% |
| 9 | La Hán Trận | - | Bị động | CS0 Lv70+2/cấp, 3đ, cần thieu_lam_06 Lv3 | 0 (+0) | 0s | Hỗ trợ tấn công bị động - Thiếu lâm trận pháp bí truyền, nâng cao hiệu quả chiến đấu / - Tốc độ di chuyển tăng 30 / - Phản đòn sát thương kỹ năng 8% / - Xác suất phát động chiêu thức phụ tăng #% |
| 10 | Vô Thường Côn Pháp | D | Chủ động | CS0 Lv80+2/cấp, 3đ, cần thieu_lam_08 Lv3 | 40 (+8) | 5s | Chủ động tấn công - Thiếu lâm côn thuật cao cấp, đẩy lùi đối phương / - Xoay côn tấn công mục tiêu xung quanh / - Lực tấn công 1500% công kích ngoại công / - Khiến kẻ địch bị tê liệt 1 giây / - Giãn cách 5 giây / Vô Định Vô Pháp: 8% phát động / - Lực tấn công tăng 100% / - Đẩy lùi kẻ địch |
| 11 | Đạt Ma Võ Kinh | F | Chủ động | CS1 Lv40+4/cấp, 5đ, cần thieu_lam_07 Lv3 | 48 (+8) | 5s | Chủ động tấn công - Thiếu lâm một trong 72 tuyệt kỹ, đao pháp chớp nhoáng / - Thức thứ 1, gây sát thương 800% công kích ngoại công / - Thức thứ 2, gây sát thương 1500%/R công kích ngoại công / - Tỉ lệ 30%  gây choáng mục tiêu 2 giây / - Giãn cách 5 giây / Đạt Ma Vô Lượng Kình: 8% phát động / - Lực tấn công tăng 100% / - Gây choáng mục tiêu 2 giây |
| 12 | Đại Thừa Như Lai Tâm Pháp | - | Bị động | CS2 Lv40+4/cấp, 5đ, cần thieu_lam_09 Lv3 | 0 (+0) | 0s | Hỗ trợ bị động - Tâm pháp thượng thừa, dùng phật pháp nâng cao sinh lực / - Sinh lực tối đa tăng 24% / - Nội lực tối đa tăng 24% / - Thời gian bị hỗn loạn, tê liệt giảm 20% / - Tỉ lệ 12% bỏ qua né tránh kẻ địch |
| 13 | Dịch Cân Kinh ★ | Z | Chủ động | CS4 Lv40+5/cấp, 8đ | 450 (+50) | 180s | Chủ động tấn công - Một trong 72 tuyệt kỹ Thiếu Lâm, thần công trấn phái tục gia, tăng năng lực phòng ngự / - Toàn thân mỗi giây phát ra 1 đạo chiến khí chí cương chí dương, gây sát thương lên kẻ địch xung quanh 1500% công kích ngoại công (Bỏ qua né tránh kẻ địch) / - Đồng thời kéo kẻ địch tới gần bản thân (Không tác dụng với Thủ Lĩnh) / - Sát thương mang thuộc tính Quang / - Hiệu quả duy trì 15 giây / - Giãn cách 180 giây / 	 / Kim Thân La Hán: / - Khiến bản thân miễn nhiễm sát thương và trạng thái xấu / (Tăng 50% sát thương với kẻ địch không phải Thủ Lĩnh) |
| - | Khinh Công | C | Chủ động | - | 0 (+0) | 3s | Nhảy theo hướng con trỏ chuột, cự li tối đa 600 / Cần 1 thể lực để sử dụng khinh công / Thể lực mỗi 3 giây hồi phục 1, tối đa 3 |

## 3. Quy tắc học kỹ năng
- Cấp nhân vật cần = `base + step × cấp kỹ năng hiện tại`; kỹ năng tiên quyết phải đạt cấp 3.
- Trấn Phái là ô 13, cần Chuyển Sinh 4. Ô 14 trong map gốc không có đường học (cấp bằng cách khác, chưa mô phỏng).
- Bị động cộng chỉ số theo `Base + PerLevel × cấp`; các chỉ số chưa có trong `StatKey` được ghi ở cột `unmodeled` của nguồn kỹ năng.

# 02 — Port theo cơ chế và chủ thể

- [ ] Viết test tái hiện trước khi sửa Core. Kiểm tra lại mục 9 trên code hiện hành: B03U, DhN, E1/BG, kinh mạch 15/30, Kim Xà liên quan chiêu, Huyền Phong hàng 12, leash z84. Không gán nghĩa khóa chưa rõ. Khóa hồi quy kháng chậm, né nhưng vẫn dính debuff, bạo, phòng, kháng, giới hạn cộng dồn và hồi tài nguyên.
- [ ] Dựng một ca chuẩn Côn Lôn và một boss dùng lại chiêu phái, so từng mốc gồng, nhả, đạn, trúng, tick và kết thúc. Kiểm cấp đầu, giữa, tối đa, ngưỡng đổi công thức, trong/ngoài biên, proc bật/tắt, hủy chiêu và chết.
- [ ] Rà từng file `tools/extract/data/skill-overrides/` theo lô: CLTS, VDK, VDB, NMD, NMK; CBB, CBQ, DGC, DGT, TLTG, TLTT, TLVT; DMAK, NDCS, NDTH, MGTB, MGTC, TYLN, TYVT. Mỗi lô bao gồm chủ động, bị động, trấn phái, mật tịch ô 14 và tầng phụ. Kiểm điều kiện học, mô tả, tiêu hao, hồi chiêu, mục tiêu, số đòn, sát thương, buff, di chuyển, bẫy, triệu hồi và dọn đối tượng. Mở lại từng `sources.unmodeled`, kể cả Thi Phù, Cơ Quan/Linh Cổ và trụ zBt.
- [ ] Boss: ưu tiên hàm dùng nhiều ô thiếu, sau đó biến thể riêng. Kiểm cả 254 ô có dữ liệu. Sửa `tools/extract/data/mob-skill-functions/` cho luật chung và `mob-skill-overrides/` cho từng unit. So FE, chỉ số gốc, mục tiêu, thời gian phản ứng, chuỗi point → line, attack proc, chuyển pha, mất mục tiêu, reset và chết. Test mọi nhánh gán kể cả cùng ô khác tham số.
- [ ] Ghi `sources` cho từng số. Chạy `node tools/extract/src/build-skills.mjs` trước `node tools/extract/src/build-mob-skills.mjs`; không sửa tay `game/Content`. Chạy lại để kiểm đầu ra ổn định và so chênh lệch ngoài lô.

Chuyển từng lô sang kiểm hình và mạng khi test số liệu đạt; nếu lỗi, cô lập thay đổi của lô, sửa nguồn rồi sinh lại, không hoàn tác thay đổi người dùng.

# 05 — Skill phái ngoài sát thương

Mục tiêu: 137 spell phái chưa được đối chiếu tự động (bị động, buff, khống chế, cần trạng thái) được kiểm như phần sát thương.

## Mở rộng công cụ

- [ ] `vlkt-compare-traces.mjs` so thêm: buff/khống chế (loại, tỉ lệ, thời gian) qua các hàm `zzQ`, `zzj`, `zz5`, `zzT`, `zzh`, `zzs`, `zzy`; hồi máu, hồi nội lực; đổi chỉ số tạm thời. Ghi các hàm này thành sự kiện trong trace thay vì chỉ thấy native.
- [ ] Trace cho spell cần trạng thái: cho adapter `prepareCast` dựng mục tiêu đã lưu, buff trước, cấp kinh mạch, mật tịch ô 14. Ghi các spell vẫn không chạy được kèm lý do.
- [ ] Bị động và trấn phái: trace theo sự kiện kích hoạt (đánh thường, bị đánh, theo thời gian) thay vì cast.

## Port và sửa

- [ ] Theo lô phái như plan cũ: CLTS, VDK, VDB, NMD, NMK; CBB, CBQ, DGC, DGT, TLTG, TLTT, TLVT; DMAK, NDCS, NDTH, MGTB, MGTC, TYLN, TYVT.
- [ ] Mô hình `zV6` (thưởng khi ít máu, buff EltO).
- [ ] Tiềm năng tính cả trang bị nếu JASS dùng tổng có trang bị (kiểm hàm thưởng tiềm năng trước khi đổi).
- [ ] Mục 9 của phase 02 plan cũ: B03U, DhN, E1/BG, kinh mạch 15/30, Kim Xà, Huyền Phong hàng 12, leash z84.

## Kiểm đóng phase

Bản so sánh mở rộng khớp mọi spell trace được ở cấp 1, 5 và cấp tối đa; spell không trace được có test Core đúng số hoặc lý do ghi trong spec.

# Minh Giáo hai nhánh: chuẩn hoá kỹ năng, chỉ số, VFX theo map gốc

- **Trạng thái**: hoàn thành (2026-12-18)
- **Nguồn**: `data/raw/war3map.readable.j`, `data/raw/skill-sources.json` (MGTC b2=19, MGTB b2=18), `reference/wiki/monphai__minhgiao.txt`
- **Quy trình**: `docs/specs/nguyen-tac-port-ky-nang-tu-map-goc.md` (chuẩn Côn Lôn)
- **Người dùng chốt**: giữ nhánh Huyết Nhân (không có trong map gốc), dùng chung bộ MGTC, ghi "chưa có nguồn" trong spec.

## Mục tiêu và tiêu chí xong

- Thánh Chiến dùng bộ `MGTC`, Trận Binh dùng bộ `MGTB`, mỗi nhánh có 14 ô đúng map gốc (ô 14 Mật tịch chưa làm, như các phái khác).
- Mọi con số lấy từ JASS, ghi `sources`; mô tả quyết định phạm vi; phần không mô phỏng được ghi vào "chưa xác định".
- Luật tiềm năng theo nhánh (`B2` 18 / 19) đúng JASS. Model anh hùng theo nhánh.
- `dotnet test Core.Tests` pass; `castall-smoke` pass cho cả hai nhánh.
- Sinh `docs/specs/monphai-minhgiao.md` như spec Thiếu Lâm.

## Phase

| # | Việc | Trạng thái |
|---|---|---|
| 1 | Pipeline: override theo nhánh (`branchIds`, `idPrefix`), id `minh_giao_tb_NN` cho Trận Binh, luật tiềm năng + model theo nhánh, `/test` và `/castall` chọn nhánh | |
| 2 | MGTC: đối chiếu 13 ô với handler, viết lại override | |
| 3 | Nộ Khí (Core): ô tối đa, tăng khi đánh / trúng, tiêu hao theo kỹ năng | |
| 4 | MGTB: đối chiếu 13 ô với handler, viết override | |
| 5 | Trận kỳ (Core): vùng tồn tại tick mỗi giây, giới hạn 2 trận (Trấn Phái mở 5) | |
| 6 | VFX theo model gốc, kiểm VfxLab / castall | |
| 7 | Spec + docs | |

## Rủi ro

- Save cũ của Trận Binh đang học `minh_giao_NN` (bộ MGTC): `SkillIdMigration` cần map theo nhánh hoặc bỏ học (hoàn điểm).
- Cơ chế không có trong Core (bút phong xuyên, ẩn thân, đổi chỗ, phản đòn) có thể phải để "chưa làm" nếu không viết luật chung.

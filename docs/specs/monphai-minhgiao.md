# Đặc tả Môn Phái: Minh Giáo

- **Ngũ hành**: Hỏa
- **Trạng thái**: `đối chiếu` — Hai nhánh `MGTC` (Thánh Chiến, B2=19) và `MGTB` (Trận Binh, B2=18) đã port chuẩn theo JASS gốc `Võ Lâm Kỳ Truyện v2.396`.
- **Nguồn**: `data/raw/war3map.readable.j`, `data/raw/abilities.json`, `tools/extract/data/skill-overrides/MGTC.json`, `tools/extract/data/skill-overrides/MGTB.json`.

## 1. Hệ phái và luật tiềm năng

| Hệ phái | Tiền tố map gốc | Mã `B2` | Vũ khí | Luật tiềm năng chênh so với mặc định | Model gốc |
|---|---|---|---|---|---|
| Minh Giáo Thánh Chiến | `MGTC` | 19 | Đao | +1 Ngoại công / Sức mạnh (tổng 3/SM) | `hero_minhgiaothanhchien2.glb` |
| Minh Giáo Trận Binh | `MGTB` | 18 | Bút | +1 Nội kích / Thân pháp | `hero_minhgiaotranbinh4.glb` |
| Minh Giáo Huyết Nhân | *(chưa có nguồn trong map gốc)* | 19 (theo Thánh Chiến) | Đao | Dùng chung bộ `MGTC` theo quyết định người dùng | `hero_minhgiaothanhchien2.glb` |

## 2. Nhánh Thánh Chiến (`MGTC` — `minh_giao_01..13`)

Cơ chế đặc trưng: **Nộ Khí** (`DyD`, tối đa 10 ô). Đánh thường khi học ô 2 (+1), Kim Lô Hộ Thể bị đánh (30% +1), Thiên Kiếp Phần (+1), Cuồng Diễm Bôn (+1, +2 khi phụ hiệu), Liệt Diệm Thôn Nhật (+1), Liệt Hỏa Ngưng Bích (+3). Tiêu hao: Chích Phong Tuyền (2), Bá Hoàng Đoạn (2), Bạo Sát Kình (3), Dương Viêm Bạo (3), Càn Khôn Đại Na Di (10).

| Ô | Tên | Phím | Hệ số / Hiệu lực (JASS) | Trạng thái |
|---|---|---|---|---|
| 1 | Thánh Hỏa Kim Lư Công | Bị động | `MaxHp` 700+300L, `ChinhXac` 160+40L (`zwQ` thực; lệch mô tả `znr` 250+50L) | Đã làm |
| 2 | Thánh Hỏa Đao Pháp | Bị động | `NgoaiCong` 165+35L; mỗi đòn đánh thường +1 Nộ Khí | Đã làm |
| 3 | Liệt Diệm Trảm | Q | 2 đợt (0,25s), `z8U(2.8+1.2L)` Hỏa, r=150wc3, làm chậm 30%/3s; phụ hiệu ×1,7 + 1 Nộ Khí | Đã làm |
| 4 | Kim Lô Hộ Thể | S | 180s (`zV8`), `NgoaiPhong` 24+3L, bị đánh 30% +1 Nộ Khí; phụ hiệu +30 Ngoại Phòng | Đã làm |
| 5 | Thiên Kiếp Phần | T | 5 nhịp mỗi 1s `z8U(4.2+1.8L)` Hỏa, bỏ qua né, +1 Nộ Khí; phụ hiệu ×1,5 và +2 nhịp | Đã làm |
| 6 | Ngưng Bích Hỏa | G | 15s (`zV8`, trần 30s), xác suất 2+2L% hóa giải 100% sát thương; phụ hiệu miễn đẩy lùi | Đã làm |
| 7 | Chích Phong Tuyền | R | Tốn 2 Nộ Khí; 5 đợt mỗi 0,125s `z8U(6.3+2.7L)`, r=280wc3; đợt 5 có 80% đẩy lùi 200wc3; phụ hiệu ×2 & 100% đẩy lùi | Đã làm |
| 8 | Bá Hoàng Đoạn | W | Tốn 2 Nộ Khí; đạn bay 16 m/s (dài 900wc3, r=150wc3), `z8U(8.4+3.6L)`; phụ hiệu ×1,75 & choáng 2s | Đã làm |
| 9 | Cuồng Diễm Bôn | E | Lướt tối đa 700wc3 (25 m/s), đáp nổ r=300wc3 `z8U(7+3L)` + tê liệt 3s + 1 Nộ Khí; phụ hiệu ×2 & +1 Nộ Khí | Đã làm |
| 10 | Bạo Sát Kình | D | Tốn 3 Nộ Khí; r=250wc3 `z8U(21+9L)`, debuff +18% chịu ST ngoại (`Og`) 5s; phụ hiệu thêm +12% `Og` | Đã làm |
| 11 | Dương Viêm Bạo | F | Tốn 3 Nộ Khí; r=280wc3 `z8U(28+12L) + 0.8×z8y(28+12L)` Hỏa + hỗn loạn 3s; phụ hiệu ×1,7 & +3 Nộ Khí | Đã làm |
| 12 | Khí Hóa Du Long | Bị động | `ControlDurationReducePct` (`OH`) +10%×L | Một phần (chưa kích hoạt buff `zdF` Vô Cụ 5s khi đánh/Thiên Kiếp Phần) |
| 13 | Càn Khôn Đại Na Di ★ | Z | Tốn 10 Nộ Khí; 10+L giây phản đòn `DtJ` ×(2+3L) + hồi đầy 100% sinh lực mỗi 0,5s | Đã làm |
| 14 | Hồi Phong Trảm Nhật Công | — | Mật tịch: 9+L giây hồi 5+L% MaxHp + 1 Nộ Khí/s | Chưa làm (ô 14 chưa có trong roster) |

## 3. Nhánh Trận Binh (`MGTB` — `minh_giao_tb_01..13`)

Cơ chế đặc trưng: **Ngũ Hành Trận Kỳ** (`zoneGroup: "tran_ky"`), tối đa 2 trận đồng thời (đặt trận thứ 3 tự huỷ trận cũ nhất); khi bật Trấn Phái **Quang Minh Ngũ Hành Trận** mở lên 5 trận và rút ngắn thời gian gồng tất cả trận pháp / Ngũ Linh Tán Nguyên còn `0,125s`.

| Ô | Tên | Phím | Hệ số / Hiệu lực (JASS) | Trạng thái |
|---|---|---|---|---|
| 1 | Quang Minh Tiêu Diêu Công | Bị động | `MaxHp` 500+300L, `MaxMp` 300+100L, `HpRegenPct` 7+3L%, `MpRegenPct` 7+3L% | Đã làm |
| 2 | Kim Tỏa Trận | Q | Gồng 1,5s (`Bu`); 10 nhịp/1s r=500wc3 `z8y(4.9+2.1L)` Kim, bỏ qua né, +15% chịu ST nội/ngoại (`OF`/`Og`); phụ hiệu ×1,5 | Đã làm |
| 3 | Quang Minh Bút Pháp | Bị động | Đánh thường bắn bút phong xuyên thẳng `z8y(2.8+1.2L)` | Chưa làm (chưa có hook đánh thường sinh đạn) |
| 4 | Huyền Thủy Trận | W | Gồng 1,5s (`Bu`); 10 nhịp/1s r=500wc3 `z8y(4.9+2.1L)` Thủy, bỏ qua né, chậm −16% tốc chạy | Một phần (chưa có phụ hiệu Minh Kính Không Huyền đốt máu theo tổng tiềm năng khi địch ra chiêu) |
| 5 | Bàn Mộc Trận | E | Gồng 1,5s (`Bu`); 10 nhịp/1s r=500wc3 `z8y(5.6+2.4L)` Mộc, bỏ qua né, −25% tốc đánh; phụ hiệu mỗi nhịp −15% ST nội/ngoại gây ra (`rX`/`TO`) 10s | Đã làm |
| 6 | Phong Binh Lệnh | G | r=200wc3, phong bế 3+0,2L giây (không gây sát thương) | Một phần (chưa tách khóa 3 chiêu riêng cho Thủ Lĩnh và bước +0,2s/cấp) |
| 7 | Ngũ Linh Quy Nguyên | Bị động | 4 tiềm năng +40+10L, `MaxHpPct` +13+2L%, `MaxMpPct` +13+2L% | Đã làm |
| 8 | Nghiệp Hỏa Trận | R | Gồng 1,5s (`Bu`); 10 nhịp/1s r=500wc3 `z8y(6.3+2.7L)` Hỏa, bỏ qua né, đốt 3% máu hiện có địch không phải Thủ Lĩnh; phụ hiệu ×1,75 | Đã làm |
| 9 | Tấn Ảnh Lệnh | S | 20s `TocChay` +70+30L, `NeTranh` +450+50L (`zBL` thực) | Một phần (chưa có trạng thái ẩn thân) |
| 10 | Thổ Lao Trận | T | Gồng 1,5s (`Bu`); 10 nhịp/1s r=500wc3 `z8y(7+3L)` Thổ, bỏ qua né, 50% choáng 2s; phụ hiệu mỗi nhịp −30% `GiamStBaoKichPct` (`EV`) 10s | Đã làm |
| 11 | Ngũ Linh Tán Nguyên | D | Gồng 1,5s (`Bu`); thức 1 r=250wc3 `z8y(7+3L)` + sau 0,3125s bắn 5 quang cầu 6 m/s (dài 800wc3, r=160wc3) `z8y(3.5+1.5L)`; phụ hiệu ×1,5 & choáng 2s | Đã làm |
| 12 | Càn Khôn Nghịch Chuyển | F | Tầm 750wc3, đổi vị trí với mục tiêu không phải Thủ Lĩnh hoặc dịch chuyển điểm trống; phụ hiệu +30% nội/ngoại phòng 5s | Đã làm |
| 13 | Quang Minh Ngũ Hành Trận ★ | Z | Gồng 2s; 5+L giây miễn khống chế 100%, gồng chiêu còn 0,125s, mở giới hạn 5 trận kỳ | Đã làm |
| 14 | Phụ Kỳ Lệnh | — | Mật tịch: đổi ngũ hành bản thân theo Trận Kỳ gần nhất 15+3L giây | Chưa làm (ô 14 chưa có trong roster) |

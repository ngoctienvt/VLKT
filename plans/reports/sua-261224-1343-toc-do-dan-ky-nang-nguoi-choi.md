# Sửa đường đạn kỹ năng người chơi

Đợt 1 sửa 4 chiêu nghi sai. Đợt 2 (cuối file) quét mọi chiêu người chơi có đạn trong mã gốc.

Đối chiếu trực tiếp hàm bay trong `war3map.readable.j`. 1 flaj = 0,03125 giây, 64wc3 = 1 m.

| Kỹ năng | Hàm gốc | Tốc độ (m/s) | Tầm bay tính từ người thi triển (m) |
|---|---|---|---|
| `vo_dang_11` Thái Ất Tam Thanh Kiếm | `zBE` / `jE7u` | 18 → 10 | 12,5 → 15,16 |
| `thuy_yen_ln_10` Ngọc Long Xuyên Nguyệt Quyết | `zm8` / `vGk6` | 18 → 15 | 14,06 (không đổi) |
| `duong_mon_09` Bạo Vũ Lê Hoa Châm | `znY` / `jQzce` / `znk` / `xvfu` | 20 → 12,5 | 12,5 → 16,41 |
| `ngu_doc_07` Vạn Độc Đoạt Mệnh Đao | `kMndv` / `zn6` / `iSys` | 18 → 17,5 | 10,94 → 11,72 |

## Sai lệch khác tìm thấy khi đối chiếu, đã sửa
- Cả bốn: vùng trúng là đĩa tròn quét từng bước bay, trước tính bằng hình chữ nhật. Ba chiêu (trừ `thuy_yen_ln_10`) xuất phát lệch khỏi người thi triển 50–70wc3.
- `duong_mon_09`: độ lệch hướng bị gán nhầm loạt. Đúng: 8 mũi đầu lệch 0/±4/±8°, 3 mũi sau 0/±2/±4°, mũi cuối bay thẳng. Hình trước vẽ 4 loạt quạt 3 tia cố định, nay vẽ đúng 12 mũi theo hướng thật.
- `ngu_doc_07`: đao đầu gây sát thương ngay lúc bấm, trước cả hình. Đúng: mỗi nhịp 7 flaj (0,21875 giây), nhịp 1–5 đao nhỏ, nhịp 7 đao lớn; thời gian gồng 1,4 → 1,53125 giây.

Sát thương, tỉ lệ phụ hiệu, hồi chiêu và nội lực không đổi.

## Boss
Dữ liệu boss sinh ra giống hệt trước khi sửa. `n0DW.line` dùng chung hình với `thuy_yen_ln_10` nên được ghim lại cấu hình cũ trong định nghĩa `zm8`.

Đợt 2 đã bỏ phần ghim này: hình bay 15 m/s cho khớp sát thương.

## Đợt 2: toàn bộ kỹ năng người chơi có đạn
Tầm tính từ người thi triển, chưa cộng bán kính trúng.

| Kỹ năng | Hàm bay | Tốc độ (m/s) | Tầm (m) | Sửa thêm |
|---|---|---|---|---|
| `duong_gia_ck_11` Lưu Quang Tuyệt Ảnh Tiễn | `uOil` | 15 → 24 | 15,6 → 15,1 | hình vẽ đủ 26 mũi ở đúng điểm xuất phát |
| `nga_my_tg_02` Tùy Ý Khúc | `vAexr` | 15 → 12,5 | 10,9 → 14,8 | xuất phát lệch 50wc3 |
| `nga_my_tg_10` Phẫn Cầm Chử Hạc Quyết | `fp198` | 15 | 12,5 → 18,75 | |
| `thieu_lam_vt_11` Đại Tu Di Chưởng | `zcu2g` | 15 → 10 | 10,9 → 6,25 | |
| `thieu_lam_vt_13` Như Lai Thần Chưởng | `rCj8h`, `jG1f` | 15 | 23,4 → 25 | 19 chưởng xuất phát lệch ngẫu nhiên ±30° |
| `thieu_lam_tt_08` Cà Sa Phục Ma Công | `iM80c`, `oRzg` | tức thì → 15 | 10,9 → 15,6 | một đạn, mỗi mục tiêu chịu thêm 3 đòn cách 0,125 giây; bán kính 150 → 200wc3; chỉ đòn đầu đẩy lui |
| `thieu_lam_07` Nhiên Mộc Đao Pháp | `sGu1` | 15 | 14,1 → 14,8 | |
| `vo_dang_04` Tích Dương Kiếm Khí | `cWu6v` | 18 → 15 | 12,5 → 15,5 | |
| `vo_dang_tg_04` Thiếu Dương Quyết | `uur29` | 18 → 15 | 12,5 → 16,25 | phụ hiệu vẽ đủ 3 đạo |
| `vo_dang_13` Vô Thượng Thái Cực Kiếm | `ovq36` | hình 18 → 25 | hình 12,5 → 18,75 | hình đủ 66 đợt, bắt đầu cùng sát thương |
| `duong_gia_ck_03` Liên Xạ Thuật | `dyh9w` | hình 20 → 15 | 14,1 → 14,5 | mũi sau lệch 0/±2/±4/±6° |
| `duong_gia_ck_04` Hồi Long Tiễn | `aVfqk` | hình 18 → 15 | 14,1 → 15,6 | bắn sau 0,34 giây |
| `duong_gia_ck_07` Chính Khí Tiễn | `il1z0` | tức thì → 15 | 15,6 | mũi tên bay tới địch đầu tiên rồi mở vùng; bán kính vùng 160 → 300wc3 |
| `duong_gia_ck_08` Toái Kim Tiễn | `wwrqv` | hình 22 → 15 | 15,6 → 15,5 | |
| `duong_gia_ck_10` Kỳ Môn Thuẫn | `nBtw` | vùng tròn → 12,5 | 14,1 | 5 loạt × 9 tên theo hướng mặt; trước là vùng quanh thân đánh 10 nhịp |
| `duong_gia_ck_13` Bá Vương Tường Phụng Tiễn | `bEw0` | hình 15 → 25 | 23,4 | phóng sau 2 giây; trước gây sát thương ngay lúc bấm |
| `cai_bang_ty_13` Giáng Long Thập Bát Chưởng | `zvtn` | 15 | 23,4 | 17 chưởng đầu lệch bội số 7° trong ±21°, nhịp 0,156 giây |
| `con_lon_11` Vạn Lôi Toái Tinh Phù | `ir9v` | tia tách: tức thì → 12,5 | 14,1 | |
| `duong_mon_13`, `minh_giao_08`, `minh_giao_tb_03`, `minh_giao_tb_11` | | không đổi | lệch 0,1–0,8 m | |

Mọi chiêu trên quét đĩa tròn và bước đầu ở một flaj sau khi phóng (cả `vo_dang_02`, `vo_dang_11`, `thuy_yen_ln_10`, `con_lon_10`).

### Lỗi do đợt 1 gây ra
`duong_mon_09`: hướng khóa không được truyền xuống nên 12 mũi luôn bay về trục +X của bản đồ. Đã sửa trong Core; test mới nhắm sang trục khác cho mọi chiêu khóa hướng.

### Hồi Long Tiễn bắn ra sau lưng
Người chơi quyết định theo map gốc (`zEA(..., Sws+180)`). Bấm chiêu thì tên bay ngược hướng mặt, không theo chuột; nhân vật quay lại hướng cũ ở nhịp 11 (0,34 giây). Chế độ tự động quay lưng về mục tiêu rồi bắn. Kiểm tra: `RearShotTests` 6 test, toàn bộ Core 3.270 đạt, 23/23 chiêu Dương Gia đạt trong game.

### Ba chiêu sửa nốt
- `duong_gia_ck_07` Chính Khí Tiễn: vùng 8 giây quét mỗi flaj, mỗi địch trúng 1 đòn lúc vừa vào rồi chịu 8 đòn cách 1 giây dù đã rời vùng (`jhlwc`, `zEO`, `kDh20`). Trước: 8 nhịp, chỉ khi còn trong vùng. Khu Yêu Tản Ma: 10 đòn hệ Quang, vùng vẫn 8 giây. Đòn thường là Vô hệ (`fZ`). Hình vùng trước tắt sau 0,4 giây, nay giữ đủ 8 giây.
- `thieu_lam_tt_08` Cà Sa Phục Ma: khi Tụ Lãm Càn Khôn phát động, đòn chạm ×2 thêm nếu địch cách đầu đạn ≤ 300wc3 (tổng ×3), 3 đòn sau giữ ×1,5 (`iM80c`).
- `vo_dang_13` Vô Thượng Thái Cực Kiếm: nhịp 0,3125 giây, 70 nhịp đều trừ 300 nội lực, kiếm khí ra từ nhịp 5 tới 70 (66 đợt), gồng 21 → 21,875 giây (`pD2q`). Tổng nội lực theo nhịp 19.800 → 21.000.
- Đòn đánh tiếp trên nạn nhân của Chính Khí và Cà Sa không dừng khi người thi triển tử vong, như `kDh20`/`oRzg`.
- Kiểm tra: `LingeringHitSkillTests` 8 test; toàn bộ Core 3.278 đạt; Dương Gia 23/23, Võ Đang 22/22, Thiếu Lâm 30/33 trong game (3 chiêu thiếu điều kiện như dưới).

### Kỳ Môn Thuẫn: hệ sát thương
`duong_gia_ck_10`: `nBtw` gọi `VrK(..., fZ)` nên tên là Vô hệ, trước dùng hệ người đánh. Đánh Ngũ Hành ×0,8, đánh Vô hệ ×1. Test chạy với dữ liệu cũ báo sai (1,087 thay vì 0,8), dữ liệu mới đạt. Toàn bộ Core 3.280 đạt; Dương Gia 23/23 trong game.

### Luật Core thêm
- `probeRange` dùng được cho vùng tròn; `wavesRepeatOnVictim`.
- Đẩy lui bắt đầu dời từ nhịp kế tiếp, không dời ngay trong nhịp vừa trúng (`zzk` chạy lần đầu sau một flaj). Áp dụng cho mọi cú đẩy, kể cả của boss.

### Boss
Các đòn dùng chung hàm bay với chiêu người chơi trễ thêm 0,03 giây như mã gốc (n05V, n06I, n06J, n075, n07Q, n0CA, n0DW, n0E8, n0ET, n0EZ, n0FF). Hệ số sát thương không đổi.

## Kiểm tra
- Core: 3.264 test đạt. `VfxDataTests` nhận thêm hình `launch` cho chiêu có quạt phụ hiệu.
- `game/VLKT.csproj` build 0 lỗi; loader 5 test đạt.
- Trong game (không màn hình, đủ 10 phái): 210/213 chiêu thi triển được, gồm `ngu_doc_cs_14` sau khi bài thử tự nhắm vào bản thân. Ba chiêu còn lại bị chặn vì thiếu điều kiện: `thieu_lam_vt_08`, `thieu_lam_vt_11` cần chiêu dẫn, `thieu_lam_tt_06` cần quái hệ Âm. `thieu_lam_vt_11` đã đo bằng test Core.
- Xem ảnh chụp trong game: ba phái Dương Gia, Cái Bang, Võ Đang chạy có cửa sổ, 67/67 chiêu đạt. Đã nhìn đường đạn của Kỳ Môn Thuẫn, Lưu Quang Tuyệt Ảnh Tiễn, Giáng Long Thập Bát Chưởng: bay đúng hướng. Phượng hoàng của Bá Vương phóng ở giây thứ 2 nên ảnh (0,45 và 1,1 giây) chưa chụp được. Các phái khác chưa xem hình.

## Chưa giải quyết
Không còn mục nào về đường đạn.

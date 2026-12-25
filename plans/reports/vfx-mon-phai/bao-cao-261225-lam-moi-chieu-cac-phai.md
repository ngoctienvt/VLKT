# Làm mới hình chiêu của 13 nhánh phái còn lại (25/12/2026)

Phạm vi vòng 1 và 2 gồm mọi chiêu chủ động của Cái Bang (2 nhánh), Dương Gia (2), Võ Đang (2), Thiếu Lâm (3), Nga My Phật Gia, Thúy Yên (2), Đường Môn. Không làm hình cho nội công, chiêu bị động. Không đổi luật, sát thương hay thời lượng nào.

## Vòng 3 · Khớp cơ chế và kiểm tra hình trong game

[Ảnh các loạt đạn ở cấp 1](loat-dan.jpg) · [Kịch bản JASS](../../../tools/jass-analyzer/adapters/vlkt-hero-trace-fixtures.mjs) · [Bài kiểm tra Core](../../../game/Core.Tests/HeroTraceParityTests.cs)

Đã xử lý 13 trường hợp trong bảng đối chiếu cũ. Giữ phong cách hình vòng 2. Dùng trị số JASS chạy thực tế ở hai chỗ khác lời mô tả, cập nhật cả số trong mô tả theo cấp.

| Chiêu | Kết quả |
|---|---|
| Giáng Long Thập Bát Chưởng | Đạo 18 nhân 6. `nfk4z` nhân 3, sau đó `zEM` nhân 2. Ở cấp 1, hệ số trên quái thường là 36 so với 6 của đạo đầu. |
| Đại Tu Di Chưởng | `oc2vw` tính 1,26 + 5,4 × cấp. Cấp 1 là 666%, cấp 10 là 5.526%. |
| Bích Nguyệt Phi Tinh Thương | Khóa lệnh đi, đánh và xuất chiêu trong 4 giây. Host lấy hướng chuột, mỗi 1/32 giây đi 18 đơn vị gốc nếu đường trống. Sáu lần quét lấy tâm trước bước đi, đòn kết lấy tâm 150 đơn vị phía trước sau bước cuối. Giao thức mạng tăng lên 18. |
| Dương Gia Hồi Long Tiễn | Nổ tại đầu tên ở bước chạm, kể cả khi auto ngắm. |
| Lưu Quang Tuyệt Ảnh Tiễn | Hằng `vQr48` có giá trị 30. Bay 30 bước, mỗi bước 30 đơn vị, đúng phía lệch góc xuất phát. |
| Độc Thích Cốt, Xuyên Tâm Thích, Tỏa Mệnh Châm | Hiệu ứng độc bắt đầu tính thời gian từ khi bẫy sập. Kịch bản gồng 2 giây ghi nhận đòn đầu ở 3,21875 giây, đòn cuối ở 8,21875 hoặc 5,21875 giây. Bẫy Địa Huyền dùng model gốc riêng. |
| Triền Mộng Kiếm Ý | Hệ số lấy cấp ô 8 khi thi triển. |
| Thu Nguyệt Phú, Tẩy Tủy Kinh | Đối chiếu đầu vào của `UnitDamageTarget` sau khi loại hệ số chịu thêm sát thương khỏi số máu mất. Giữ hiệu ứng chịu thêm sát thương trong game. |
| Như Lai Thần Chưởng, Nguyệt Thực Khúc | Đã ghi vào bộ kiểm tra. Nguyệt Thực Khúc chỉ trúng các mục tiêu gần trong lưới, điểm ngắm đơn ở ngoài bán kính. |

### Mức kiểm chứng

- 95 chiêu có sát thương trong kịch bản JASS đều khớp tập mục tiêu trên lưới 188 điểm. 78 chiêu đánh trúng điểm ngắm đơn ở cấp 1, so thêm thời gian và sát thương từng nhịp ở cấp 1 và 10. Dung sai thời gian chung 0,0626 giây. Ba bẫy so riêng thời điểm đầu và cuối tới mili giây. Ghi lại 95 chiêu cho cùng dữ liệu. Các chiêu chỉ tạo trạng thái, hồi máu hay di chuyển cần phép đo khác.
- Đã chạy Phổ Tế Chúng Sinh trên mục tiêu hệ Âm, Thất Bảo Thần Chiếu Tâm Pháp và Long Trảo Thủ ở sự kiện đánh thường khi đã có trạng thái kích hoạt. Đối chiếu hệ số độc theo Nội công cho Đào Hoa Chương. Bảy phái đạt 70/70 dòng hệ số ở cấp 1 và 5.
- 3.643 kiểm tra Core đạt, 5 kiểm tra loader đạt, bản Godot biên dịch thành công. Chỉ 5 chiêu có thay đổi trong dữ liệu sinh ra. Dữ liệu chiêu quái không đổi.
- Godot headless đạt 154/154 lượt thuộc 14 nhánh, 147 mã khác nhau gồm chiêu chung, không thiếu model. Bài thử chuẩn bị sẵn cửa sổ liên chiêu và hệ mục tiêu cần thiết. Máy khách localhost nhận 6 lượt tung và 323 sự kiện trúng trong lượt thử riêng.
- Phòng thử ghi 3 tên Liên Xạ, 45 tên Kỳ Môn Thuẫn, 12 châm Bạo Vũ, 1 nét lửa Thiếu Dương, 17 đạn Giáng Long trước đòn kết.

### Hiệu năng sau vòng 3

RTX 3060, Godot 4.7.2, Forward+, cửa sổ yêu cầu 1920 × 1080, vùng hiển thị thực tế khoảng 1920 × 1055. Đo 5 giây sau 2 giây khởi động. Đơn vị ms mỗi khung, trung bình một lượt. Không dùng để suy ra FPS cả trận.

| Nhóm dựng mỗi giây | Cao | Thấp |
|---|---:|---:|
| Nền trống | 1,60 | 1,20 |
| Phật nghìn tay + Tẩy Tủy Kinh + Thái Cực Thần Công | 2,95 | 1,68 |
| Loan Phụng ×2 + Sen Bồ Tát | 2,90 | 1,99 |
| Đả Cẩu ×6 + Vô Ảnh Cước ×6 + Lưu Quang Tiễn ×8 | 1,71 | 1,29 |
| Phi kiếm Thái Cực ×8 + Như Lai chưởng ×8 | 1,67 | 1,24 |

## Ảnh gốc | mới

| Nhóm | Ảnh |
|---|---|
| 13 chiêu Z | [chieu-z.jpg](chieu-z.jpg) |
| Cái Bang | [cai-bang.jpg](cai-bang.jpg) |
| Dương Gia | [duong-gia.jpg](duong-gia.jpg) |
| Võ Đang | [vo-dang.jpg](vo-dang.jpg) |
| Thiếu Lâm | [thieu-lam.jpg](thieu-lam.jpg) |
| Nga My, Thúy Yên, Đường Môn | [nga-my-thuy-yen-duong-mon.jpg](nga-my-thuy-yen-duong-mon.jpg) |
| Bẫy Đường Môn (chờ, sập) | [bay-duong-mon.jpg](bay-duong-mon.jpg) |

## Cách dựng

- Chiêu Z: mỗi chiêu một hình riêng (`Ultimate*Presets.cs`), dùng lại rồng, phượng, tượng Phật của model gốc nhưng thay chất liệu.
- Chiêu thường: ba khung chung `SchoolStrikePreset` (đòn tại chỗ), `SchoolBoltPreset` (đòn bay), `SchoolWardPreset` (quanh người), mỗi chiêu một bộ thông số trong `NativeVfxPresets.Sects.cs` và `NativeVfxPresets.SectsGrace.cs`.
- Hình riêng: `WolfRushPreset` (đầu sói gốc của Bôn Lang Thương), `JadeDragonPreset`, `HeavenNetPreset`, `GroundTrapPreset`.
- Bẫy Đường Môn: khi sập thì nổ thành gai và khói tới mép vùng trúng, trước đây biến mất ngay.

## Lỗi chung đã sửa kèm

- Khói lộ cạnh vuông của tấm hình: sửa trong shader khói dùng chung, có lợi cho cả hình của boss.
- Gậy trúc phình thành cái thùng lúc mới hiện.
- Lưới bướm dùng chung trông như hoa bốn cánh: vẽ lại cánh nhọn, có đuôi. Bướm vàng của boss cũng đổi theo.
- Hai hình bay không hiện gì ở mức đồ hoạ Thấp vì không có đèn.

## Kiểm tra

- Test Core: 3.432 qua, 0 hỏng.
- Tốc độ khung 1920x1080, đo bằng `bench-presets` (Cao / Thấp, ms mỗi khung; nền trống 1,53 / 1,16):

| Tình huống | Cao | Thấp |
|---|---|---|
| Phật nghìn tay + Tẩy Tủy Kinh + Thái Cực Thần Công, mỗi giây một lượt | 4,17 | 2,64 |
| Loan Phụng x2 + Sen Bồ Tát, mỗi giây một lượt | 4,03 | 2,65 |
| Đả Cẩu x6 + Vô Ảnh Cước x6 + Lưu Quang Tiễn x8 mỗi giây | 2,20 | 1,65 |
| Phi kiếm Thái Cực x8 + Như Lai chưởng x8 mỗi giây | 1,63 | 1,23 |

- Tung chiêu trong trận thật: `castall-smoke` không có lỗi hình hay ngoại lệ nào. Lượt đầu 139/140 đạt, dừng vì hết giờ khi mới tới Thiếu Lâm; chạy bù Thiếu Lâm 30/33, Thúy Yên 21/21, Võ Đang 22/22. Ba chiêu Thiếu Lâm không tung được do điều kiện trong luật: Văn Thù Xuất Vân Thối và Đại Tu Di Chưởng cần tung chiêu khác trước, Phá Ma Chú chỉ đánh quái hệ Âm. Lượt này chạy không cửa sổ nên không chứng minh được hình trông ra sao trong trận.

## Tình trạng trước vòng 2

- Phòng thử không phóng đạn kiểu `launch`: tên và châm của Dương Gia Cung Kỵ, Bạo Vũ Lê Hoa Châm, Thiếu Dương Quyết mới xem riêng từng viên, chưa xem cả loạt.
- `PossessionTarget.mdl` là model bẫy của Tỏa Mệnh Châm và cũng là bẫy của một chiêu quái, nên bẫy của chiêu quái đó mang cùng hình mới.
- Chưa thử nhiều người chơi, địa hình dốc, và chưa xem trận thật bằng mắt.

## Vòng 2: làm thanh thoát lại (25/12/2026, chiều)

Người dùng thấy nhiều chiêu rối vì tia nhỏ, và bát quái của Võ Đang bị mất. Ảnh so sánh mới: [vong-2-thanh-thoat.jpg](vong-2-thanh-thoat.jpg) (mỗi chiêu: hàng trên là gốc, hàng dưới là mới). Các ảnh ở đầu báo cáo là vòng 1, đã cũ.

- Trả lại trận đồ: Bát Quái Kiếm Khí, Thượng Thanh Vô Cực Công, Thái Cực Thần Công (`BaguaPreset`), thái cực mực của Thiếu Âm Quyết.
- Khung dùng chung của 13 nhánh: không còn hạt sáng, tia tỏa, đá văng, đốm khói, lửa kiểu nến, vết nứt mảnh và vệt sáng dựng đứng. Cánh hoa và lông ít mà to. Hình boss không đổi, trừ chữ Vạn vàng dùng chung mất các chấm nhỏ quanh nó.
- Phật môn: nan hào quang rời thay bằng một vầng tròn liền (`Nimbus`); tượng và bàn tay mờ dần nguyên khối, không rách mảnh; mỗi chưởng một bàn tay, không tàn ảnh.
- Kiểm tra: soát ảnh 116 chiêu có hình làm mới của 13 nhánh (4 chiêu có vật bay kiểu `launch` xem riêng từng viên, cạnh bản gốc); 3.432 test đạt.
- Chiêu Z dựng gọn lại: Giáng Long, Thái Cực Thần Công, Vô Thượng Thái Cực Kiếm, Dịch Cân Kinh, Tẩy Tủy Kinh, Như Lai Thần Chưởng, Loan Phụng, Bá Vương Tường Phụng Tiễn.
- Thiếu Dương Quyết: một nét bút lửa mảnh như bản gốc (`LesserYangPreset`).
- Số đo tốc độ ở trên là của vòng 1, chưa đo lại.

## Đối chiếu cơ chế và mô tả với map gốc (7 phái, 203 chiêu)

- Hệ số sát thương: công cụ chạy JASS gốc so được 35 chiêu ở cấp 1 và 5 (70 dòng). 68 dòng khớp; 2 dòng của Đào Hoa Chương là báo nhầm: JASS gây 3.500 = 35 x 100 nội công, đúng bằng bản port, công cụ lại chia theo lực đánh. Các chiêu khác dựa trên lần đọc JASS khi port, chưa có lần chạy tự động độc lập.
- Mô tả: 162 chiêu giống hệt chữ của map. 20 chiêu sửa số hoặc chính tả theo JASS, 14 chiêu Mật Tịch viết lại vì bản gốc dùng ký hiệu thay số, 7 Khinh Công không có trong bảng nguồn được so.
- Bốn chiêu từng ghi là còn thiếu, đã đối chiếu lại JASS:
  - Đả Cẩu Bổng Pháp: đã sửa. Thiên Hạ Vô Cẩu lăn một lần và nhân cả hai thức; tâm đòn cố định 250 và 335 đơn vị map gốc trước mặt; nhịp đầu ở 0,24 giây; mô tả thức 1 ghi choáng 1 giây như JASS. Test: `DaCauBongPhapJassTests`.
  - Kim Chung Tráo, Vô Ngã Tâm Pháp, Dư Âm Nhiễu Lương Công: phần thiếu đã được port từ trước, chỉ ghi chú trong dữ liệu là cũ. `DtG` thuộc Khúc Nghệ Tinh Thông (ô 3). Đã sửa ghi chú, thêm test cho thưởng trang bị môn phái của Kim Chung Tráo và số nội lực của Vô Ngã.
  - Các câu hỏi khác còn mở nằm ở mục 9 của `docs/specs/nguyen-tac-port-ky-nang-tu-map-goc.md`.

## Kết quả cũ trước vòng 3 khi so tâm đòn, nhịp, sát thương với JASS gốc (7 phái, 140 chiêu chủ động)

- 79 chiêu khớp giờ đánh, sát thương từng đòn (cấp 1 và 10) và danh sách mục tiêu trúng. Dữ liệu gốc được khóa trong `HeroTraceParityTests`; ghi lại bằng `node tools/jass-analyzer/adapters/vlkt-hero-trace-fixtures.mjs [id...]`.
- 48 chiêu không gây sát thương trong kịch bản đo, nên phép so này không kiểm chứng gì cho chúng. Ba chiêu trong số đó có sát thương theo điều kiện, chưa đo bằng cách chạy: `nga_my_03`, `thieu_lam_vt_02`, `thieu_lam_vt_12`. Riêng `nga_my_03` đã sửa nhịp đánh hệ Âm thành 0,625 giây theo mã JASS.
- 13 chiêu còn báo khác:
  - Chưa quyết: `cai_bang_ty_13` (rồng thứ 18: JASS x6, mô tả x3); `thieu_lam_vt_11` (JASS 1,26 + 5,4 x cấp, mô tả 12,6 + 5,4 x cấp); `duong_gia_12` (JASS khóa người chơi và lái theo chuột 9 m/giây trong 4 giây, bản làm lại để đi tự do).
  - Lệch nhỏ: `duong_gia_ck_04` (tâm nổ lệch tối đa một bước bay); `duong_mon_03`, `07`, `11` (khoảng 0,03 đến 0,06 giây).
  - Báo nhầm do kịch bản đo: `duong_gia_ck_11`, `thieu_lam_vt_13`, `thuy_yen_07`, `nga_my_tg_04`, `thieu_lam_tt_13`, `vo_dang_07`.
- Các luật không thấy được với hình nộm đứng yên nằm trong `HeroSkillPlacementRulesTests`.
- Chưa xem lại trong game sau đợt sửa này.
## Giới hạn sau vòng 3

- Ảnh chụp từ phòng thử. Trận tự động chạy không cửa sổ. Chưa so hình từng khung trong trận, trên dốc hoặc khi lái Bích Nguyệt từ máy khách qua mạng thật.
- Godot báo tài nguyên RID và ObjectDB còn tồn tại lúc thoát. Chưa xác định có tăng dần trong trận dài hay không.

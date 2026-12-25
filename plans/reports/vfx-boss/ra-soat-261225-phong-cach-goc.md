# Rà soát VFX boss: chỗ mất phong cách gốc

## Đã sửa (làm mẫu): Cửu Tuyệt Kiếm Ma (n05X) và Hạo Hãn Kiếm Tôn (n0FF)

Ảnh: [gốc và mới](tang-kiem-goc-va-moi.jpg)

- Mưa kiếm: kiếm thẳng đứng rơi xuống, cắm đất, rung rồi chìm; đủ 33/45 thanh. Sát thương đúng lúc chạm đất (0,34375 s theo JASS).
- Kiếm bay: đủ 50 thanh (trước chỉ hiện một).
- Kim quang 5 hướng: chùm sáng vàng và sao li ti như gốc.
- Kiếm hội tụ của n0FF: 100 thanh, trước không hiện thanh nào vì host không báo lúc phóng.
- Các chiêu khác cũng bị thiếu đạn, đã hiện đủ nhưng chưa đổi kiểu hình: Vạn Cốt Đế Hoàng (n0BR.instant), Thiên Diện (n0DY.instant), Thương Thần Doanh Thiên (n0C4.instant), Bộ Phi Yên (n0E7.instant), Phù Tà (n0FD.line), Như Hoa (n086.instant), Cổ Dương Thú (n0B7.instant), Cùng Kỳ (n0FB.instant), Liệt Hỏa (n0DR.line).

## Đã sửa đủ 26 nhóm (25/12/2026)

Ảnh gốc cạnh mới, chụp từ chiêu thật cùng thời điểm: [phần 1](26-nhom-goc-va-moi-1.jpg), [phần 2](26-nhom-goc-va-moi-2.jpg)

| Hình gốc | Boss | Hình mới (preset) |
|---|---|---|
| Kiếm rơi | n0BG, n0DY, n0CO `.point` | kiếm xanh rơi cắm đất, bung tia (`dream_sword`) |
| Kiếm bay | đánh thường của n06I, n06J, n075, n0CA, n0E8, n0ET | kiếm thật bay (`flying_sword`) |
| Kiếm băng xanh | n0BR, n0DY, n0CO `.instant` | kiếm thật bay (`flying_sword`) |
| Đại kiếm băng | n07R `.point` | đại kiếm giáng xuống, băng vỡ, đất nứt (`frost_colossus`) |
| Lạc Sương, Bôn Lôi | n0ET; n043, n05V, n0DP `.point` | kiếm gốc cắm đất; kiếm chớp tím (`frostfall_sword`, `thunderfall_sword`) |
| Giáo cắm đất | n07W, n0AY `.line` | giáo tua đỏ của bản gốc (`tassel_spear`) |
| Đầu sói | n0C8, n0EX `.line` | đầu sói khí há miệng, lông rẽ về sau (`spirit_wolf`) |
| Long đao | n0DI `.line` | đao gốc chém xuống, nứt đất, tường lửa (`dragon_saber`) |
| Đao xoay | n086, n0DE, n0E0 `.line` | khảm đao gốc quay (`whirling_blade`) |
| Liềm lửa, liềm độc | n02Z, n0FA, n06U; n03S, n071, n0C6, n0CD | liềm đen, chân lửa cam hoặc lục (`ember_sickle`, `venom_sickle`) |
| Phi tiêu | n0E4, n0EW `.instant` | bánh răng cưa ngọc của bản gốc (`jade_shuriken`) |
| Rồng lửa | n08F `.line` | rồng gốc lao qua cột lửa (`fire_dragon`) |
| Đàn dơi | n04P, n0DF `.line` | dơi vỗ cánh, nanh khí lục (`bat_swarm`) |
| Hoa sen | n0EU `.instant` | sen trắng tím có khối (`white_lotus`) |
| Bướm, cánh hoa | n0DW, n0E6 | bướm vàng vỗ cánh, cánh hồng bay lên (`golden_butterfly`, `rising_petals`) |
| Huyết liên | n0BO `.instant` | sen đỏ rơi rồi nổ (`blood_lotus`) |
| Lốc xoáy | n06W, n087 | phễu gió xanh trắng (`frost_tornado`) |
| Đá lửa | n04M, n0B7 `.line` | tảng dung nham gốc lăn trong lửa (`lava_boulder`) |
| Vòng lửa | n04U, n0DG; n086 `.point` | vành lửa có khối (`fire_hoop`, `fire_hoop_field`) |
| Cổng đá rêu | n04H | đá rêu gốc trồi lên quanh quầng sáng (`fel_gate`) |
| Bát quái | n030, n07Q, n0BZ, n0CA, n0F3 `.point` | đĩa Thái Cực bay, ấn lớn có tám quẻ (`tai_chi_*`) |
| Thái Cực đen | n0B5, n0E5, n030; n07Q, n0F3 `.instant` | Thái Cực mực và khói đen (`ink_tai_chi*`); đồng Thái Cực trong trục gió |
| Bát giác vàng | n0F3 `.line` | tám vách sáng nở ra, võ tướng giáp đỏ (`octagon_wall`) |
| Phật môn | n02K, n032, n033, n0DN, n0E1, n0ES, n06H, n0C7, n08F | chữ Vạn, đài sen lửa Minh Vương, mõ gõ theo nhịp (`golden_van`, `vajra_flame_*`, `woodfish_field`) |
| Kim chung | n0BW `.line` | chuông vàng, đất nứt, tia sáng (`golden_bell`) |
| Nổ lam ngọc | n04Q, n06K, n084, n0BJ `.point` | lõi trắng ngọc, bụi sáng bay lên (`ancient_burst`) |

Sửa tên ở bản trước: giáo là n07W và n0AY, không phải n0BB. n0C7 trước đây chưa có hình thay thế, nay đã có và bỏ vụ nổ đất lặp ở mỗi đợt.

Số sát thương, thời điểm và phạm vi không đổi ở đợt 26 nhóm này.

## Chưa rõ

- n08C.instant: host phóng đạn từ điểm ngẫu nhiên nhưng dữ liệu không có hình đạn bay, chỉ có hình trúng. Chưa sửa.

## Tấm trắng dưới chân boss (đã sửa)

- Model của Dạ Xoa (n04P), Bá Kiều (n06H), Tướng Lĩnh Tây Hạ (n032), Bộ Phi Yên (n0E7) và 13 đơn vị thường khác có một mặt phẳng cộng sáng không kèm ảnh, nhiều khả năng là quầng sáng đội của Warcraft III.
- Trong game mặt này đã được `VfxSidecarLoader` giấu. Phòng thử VFX nạp file thô nên hiện tấm trắng; nay dùng chung bộ nạp của game.
- Quái Tinh Anh dùng các model này bị viền sáng phủ lên cả mặt đã giấu, thành ô vuông xanh mờ dưới chân. `EliteLook` nay chỉ phủ mặt đang hiện.

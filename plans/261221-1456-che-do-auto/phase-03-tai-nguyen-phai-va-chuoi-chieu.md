# Giai đoạn 3: Tài nguyên phái, chuỗi chiêu, mật tịch giang hồ

## Mục tiêu
Auto hiểu nộ khí, chuỗi chiêu, vật phẩm tiêu hao, debuff không cộng dồn và phím V của mật tịch giang hồ. Mỗi cơ chế viết một lần, dùng chung cho mọi phái.

## File
- Mới:
  - `game/Core/AutoPlay/AutoResourceRules.cs`: tích và xả nộ khí, giữ nộ.
  - `game/Core/AutoPlay/AutoComboPlanner.cs`: dựng đồ thị chuỗi chiêu từ `RequiresComboFrom`, rồi chọn đường đi.
  - `game/Core/AutoPlay/AutoJianghuTomeRules.cs`
  - `game/Core.Tests/AutoResourceRulesTests.cs`, `AutoComboPlannerTests.cs`, `AutoJianghuTomeRulesTests.cs`
- Sửa: `AutoPlayBrain.cs`, `AutoRotationRules.cs`.

## Luật
1. **Nộ khí**
   - Chiêu tích: có `noKhiGain > 0` mà `noKhiCost = 0`. Chiêu xả: có `noKhiCost > 0`.
   - Nộ dưới ngưỡng xả (preset, mặc định bằng chi phí nhỏ nhất của các chiêu xả) thì ưu tiên chiêu tích.
   - "Giữ nộ": preset chỉ định một chiêu (ví dụ chiêu tốn 10 ô) và điều kiện (tinh anh/boss). Khi điều kiện đúng thì không xả, cho đến khi đủ nộ dùng chiêu được giữ.
   - Có tính phần nộ hoàn lại ngay (chiêu vừa có `noKhiCost` vừa có `noKhiGain`).
2. **Chuỗi chiêu**
   - Bước đầu là chiêu có `ComboOpenSeconds` mà không có `RequiresComboFrom`. Bước sau phải có chiêu đi trước nằm trong `RequiresComboFrom`.
   - Chỉ mở chuỗi khi nộ hiện có ≥ tổng chi phí của đường đi đã chọn. Chọn đường theo preset: nhánh đánh lan khi có ≥ 3 quái, nhánh đường thẳng khi đánh một mục tiêu.
   - Khi đang có cửa sổ chuỗi (`ComboWindows`), bước kế tiếp được ưu tiên cao nhất, chỉ sau cứu nguy.
   - Cửa sổ sắp hết mà không đủ nộ cho bước kế thì bỏ chuỗi. Ghi việc này vào nhật ký để chỉnh preset.
3. **Vật phẩm tiêu hao:** đếm `ItemCost` trong túi. Khi một chiêu có thể thay chiêu kia, ưu tiên chiêu không tốn đồ. Báo khi số lượng xuống dưới ngưỡng (preset).
4. **Debuff không cộng dồn:** preset đánh dấu chiêu "rải". Auto chọn quái chưa có buff của chiêu đó (tra `Buffs` trên quái). Nếu tất cả đều đã có thì quay về mục tiêu chính.
5. **Mật tịch giang hồ (phím V)**: đã rà code ngày 21/12/2026, xem mục "Rà phím V" bên dưới.
   - Gửi lệnh bằng `Net.DoUiAction("jianghu", "cast")`, giống phím V và nút trong `JianghuWindow`.
   - Hồi chiêu đọc từ `SkillCooldowns["jianghu_tome"]`, đã đồng bộ về client qua `LiveSelfSync`.
   - Cuốn có `JianghuTomeRules.Cooldown(c8) == 0` thì auto không bấm, vì host im lặng bỏ qua.
   - Luật theo từng cuốn (lấy từ `Activate`; gom theo hiệu ứng, không gắn số cuốn vào code, trừ cờ Lăng Ba đã có sẵn trong Core):

| Cuốn | Hiệu ứng (theo `Activate`) | Hồi chiêu | Auto |
|---|---|---|---|
| 5 Khí Liệu Thuật | Hồi ngay (10 + 2×cấp)% máu tối đa | 15 s | Cứu nguy, khi máu dưới ngưỡng nguy hiểm và thuốc còn hồi chiêu. Mọi mức. |
| 8 Kim Thiền Phổ | Né tránh +130+20×cấp, chính xác +170+30×cấp, 180 s × (1 + thời gian hỗ trợ phòng thủ) | 60 s | Buff duy trì, dùng cả khi không có quái |
| 9 Tu La Mật Tịch | +(28+2×cấp)% sát thương ngoại/nội, **nhận thêm** cùng %, tốc chạy +200, 60 s | 180 s | Để dành: bộc phát (luật giai đoạn 2), thêm điều kiện máu > 70% |
| 11 Thiên Hà Mật Tịch | Giảm thời gian và tỉ lệ bị khống chế, 180 s × hệ số | 60 s | Buff duy trì, dùng cả khi không có quái |
| 12 Tử Hà Mật Tịch | +(20+3×cấp)% thời gian buff tấn công/phòng thủ, 300 s | 60 s | Buff duy trì, dùng cả khi không có quái |
| 13 Triêm Y Phổ | Chống đẩy lùi, miễn khống chế, (4+cấp)% triệt tiêu sát thương, 60 s × hệ số | 180 s | Để dành: phòng thủ (cùng luật ở giai đoạn 2) |
| 20 Lăng Ba Vi Bộ | Bật/tắt; tốc chạy +30×cấp; mỗi giây trả 400 nội lực để thêm +10 tốc chạy (không đủ mana thì chỉ không cộng thêm); 120 s | 10 s | Mặc định **không** dùng. Nếu người chơi bật trong cấu hình: chỉ bấm khi chưa có buff, chỉ khi đang chạy đường dài ở mức 3, và bấm tắt khi tới nơi hoặc mana dưới ngưỡng |
| 1–4, 6, 7, 10, 14–19 | Không có chiêu chủ động (1–4 cộng vào đánh thường) | 0 | Không bấm. Báo một lần nếu cuốn 1/2 dùng cho đánh xa hoặc 3/4 cho cận chiến (`IsMelee`) |

## Rà phím V (21/12/2026)
- Đường đi: phím `V` (`Keybinds` "jianghu_cast") → `MainController` → `Net.DoUiAction("jianghu", "cast")` → host `CoopUiActions` → `ActionJianghu` → `CastJianghuTome`.
- Host kiểm tra: còn sống, cuốn có chiêu chủ động, hồi chiêu `jianghu_tome`. Sau đó đặt hồi chiêu, rồi hồi máu, gỡ hoặc gắn buff (`Buffs.Replace`, không cộng dồn).
- Plan cũ ghi "cuốn 9/10 nhận thêm sát thương" là **sai**: chỉ cuốn 9 có hiệu ứng này, cuốn 10 không có chiêu chủ động. Plan cũ cũng **thiếu cuốn 13**. Cả hai đã sửa ở bảng trên.
- Lăng Ba Vi Bộ: bấm V khi đang bật thì gỡ buff, và vẫn tính hồi chiêu 10 s. Buff tốn tới 400 nội lực mỗi giây, nên auto phải giữ mặc định tắt.
- Phát hiện thêm, không thuộc phạm vi auto: đổi cuốn (`equip`) chỉ gỡ buff Lăng Ba. Buff của cuốn 8/9/11/12/13 vẫn còn sau khi đổi cuốn, nên người chơi có thể chồng nhiều buff mật tịch bằng cách đổi cuốn rồi bấm V. Cần đối chiếu với JASS z0g xem bản gốc có cho phép không. Mục này được ghi lại để xử lý riêng.

## Kiểm thử (số chính xác)
- Võ Tông:
  - Nộ = 4 thì không mở chuỗi 5 ô, dùng Thất Bảo Thần Chiếu.
  - Nộ = 5, một mục tiêu: đi La Hán → Vi Đà → Đại Tu Di.
  - Nộ = 6, 3 quái: đi La Hán → Văn Thù → Vô Ảnh.
  - Đang có cửa sổ Vi Đà thì bước kế thắng mọi chiêu khác, trừ cứu nguy.
- Thánh Chiến:
  - Đang giữ nộ cho Càn Khôn Đại Na Di khi gặp boss: nộ = 8 thì không xả Bạo Sát Kình.
  - Dương Viêm Bạo được tính đúng phần hoàn 3 ô.
- Ngũ Độc Cổ Sư: 3 quái, 1 con đã trúng Độc Cổ → auto chọn con chưa trúng.
- Lăng Ba Vi Bộ: mặc định không bao giờ bấm. Khi đã bật trong cấu hình: đang có buff thì không bấm để bật; mana dưới ngưỡng thì bấm để tắt.
- Cuốn 8/11/12: không có quái vẫn bấm V khi buff thiếu và hết hồi chiêu. Cuốn 9: không có mục tiêu tinh anh thì không bấm; máu 69% thì không bấm.
- Cuốn không có chiêu chủ động: không bao giờ trả về `PressTomeV`.

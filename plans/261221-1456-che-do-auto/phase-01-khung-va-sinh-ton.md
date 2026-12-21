# Giai đoạn 1: Khung auto và sinh tồn

## Mục tiêu
Có bộ khung auto chạy được ở mức 1 (Hỗ trợ sinh tồn): tự uống thuốc máu/mana và dùng chiêu cứu nguy. Khung này phải chạy cùng lúc với thao tác tay của người chơi.

## File
- Mới:
  - `game/Core/AutoPlay/AutoPlayConfig.cs`: mức auto, ngưỡng máu/mana, ngưỡng nguy hiểm, kiểu chọn thuốc (mạnh nhất / tiết kiệm), danh sách chiêu tắt auto.
  - `game/Core/AutoPlay/AutoPlaySnapshot.cs`: ảnh chụp trạng thái chỉ đọc.
  - `game/Core/AutoPlay/AutoIntent.cs`
  - `game/Core/AutoPlay/AutoPlayBrain.cs`: chỉ chứa phần điều phối theo thứ tự ưu tiên.
  - `game/Core/AutoPlay/AutoSurvivalRules.cs`
  - `game/AutoPlay/AutoPlayDriver.cs` (Godot)
  - `game/Core.Tests/AutoSurvivalRulesTests.cs`
- Sửa:
  - `game/Core/SaveModel.cs`: thêm `AutoPlayConfig` cho mỗi nhân vật, có giá trị mặc định.
  - `game/MainController.cs`: gắn driver vào timer 0,2 s sẵn có.
  - `game/UI/Hud/ActionBar.cs`: nút chuyển mức (Tắt / Sinh tồn / Chiến đấu / Treo máy).
  - `game/UI/Keybinds.cs`: phím tắt bật/tắt auto.

## Các bước
1. Viết `AutoPlaySnapshot`, đọc từ entity của bản thân (đã đồng bộ ở client), túi đồ, `SkillCooldowns` và trạng thái hồi chiêu thuốc. Kiểm tra `PotionState` có lộ thời gian hồi chiêu ra client không. Nếu không, client tự đếm lại 15 giây kể từ lúc host xác nhận dùng thuốc.
2. `AutoSurvivalRules`:
   - Uống thuốc khi máu dưới ngưỡng (mặc định 65%); mana dưới ngưỡng (mặc định 40%).
   - Không uống khi kênh thuốc còn hồi chiêu, hoặc khi lượng hồi dự kiến trong 10 nhịp đã đủ lấp phần thiếu.
   - Chọn thuốc qua `PotionRule`: phải đủ `Level` và `Cs`. Kiểu "mạnh nhất" lấy `Amount` lớn nhất; kiểu "tiết kiệm" lấy loại nhỏ nhất có `Amount × 10 ≥ phần thiếu`.
   - Khi máu dưới ngưỡng nguy hiểm (mặc định 30%) và thuốc đang hồi chiêu: dùng chiêu cứu nguy. Gồm chiêu có hiệu ứng Heal lên bản thân, và phím V nếu đang dùng Khí Liệu Thuật (cuốn 5).
3. Driver:
   - Mỗi lần chỉ có một lệnh đang chờ. Chờ host xác nhận hoặc quá 0,8 s rồi mới quyết định tiếp.
   - Ghi lại thời điểm người chơi bấm chiêu hoặc dùng đồ. Trong 0,3 s sau đó auto không gửi lệnh chiêu, để không giành lượt với bấm tay.
   - Tắt auto khi chết, đổi map, hoặc mở cửa sổ NPC/giao dịch. Hết thuốc thì báo toast một lần.
4. Nút trên thanh kỹ năng kèm tooltip giải thích từng mức. Lưu mức đang chọn vào save.

## Kiểm thử
- Test có số chính xác: ngưỡng 65% với máu 64,9% thì uống, với 65% thì không. Chọn đúng thuốc theo cấp và chuyển sinh. Kiểu tiết kiệm chọn đúng loại. Không uống khi đang hồi chiêu. Cứu nguy chỉ chạy khi thuốc đang hồi chiêu.
- Save cũ không có `AutoPlayConfig` vẫn mở được, với giá trị mặc định: auto tắt.
- Chơi thử: để quái đánh, thấy thuốc được uống đúng lúc; bấm tay vẫn hoạt động bình thường.

## Rủi ro
- Client có thể không biết thời gian hồi chiêu thuốc. Cách xử lý: tự đếm sau khi host xác nhận; nếu host trả lỗi "giãn cách" thì lùi lại 1 s.

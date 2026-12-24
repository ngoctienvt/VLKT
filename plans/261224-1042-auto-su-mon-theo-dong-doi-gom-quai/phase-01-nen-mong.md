# Giai đoạn 1: Nền móng

## Mục tiêu
Tách "việc cần làm" khỏi bộ não đánh. Auto không còn tự tắt vì chuyến đi do chính nó gọi.

## File
- Mới: `game/Core/AutoPlay/AutoTask.cs` (loại việc, trạng thái, lý do dừng), `AutoTargetFilter.cs`, test tương ứng.
- Tách: phần chụp trạng thái của `AutoPlayDriver.cs` (594 dòng) sang `AutoPlayDriver.Snapshot.cs`.
- Sửa: `AutoPlayConfig.cs`, `AutoPlaySnapshot.cs`, `AutoTargetPicker.cs`, `AutoPlayBrain.cs`, `AutoPlayDriver.cs`, `Core/LiveSelfSync.cs`, `Net/CoopAutoPlaySync.cs`, `NetProtocol.Version`.

## Việc
1. Thêm `AutoPlayConfig.Task` (mặc định Luyện tại chỗ). Giữ nguyên enum `AutoPlayTier` để không đổi nghĩa bản lưu cũ.
2. `AutoEntityInfo` thêm: loại quái, chỗ đứng gốc, tầm phát hiện, tầm kéo, tầm đánh, tốc chạy, đang về nhà hay không.
3. Host gửi các trường động qua `LiveAutoMobDto`. Trường cố định theo loại quái thì client tự tra danh mục để gói tin không phình.
4. Bộ lọc mục tiêu ba mức: được chủ động đánh, chỉ đánh trả, không đụng. Quái đang đánh mình luôn được đánh trả.
5. Điểm neo do việc cung cấp. "Luyện tại chỗ" giữ neo cố định như cũ.
6. Đổi khu vực khi việc đang đi đường: giữ Auto. Đổi khu vực vì lý do khác: vẫn tắt như cũ, trừ khi đang theo đồng đội.
7. Người chơi tự bấm di chuyển hoặc dùng chiêu khi có việc: tạm nhường 5 giây sau lần bấm cuối, rồi việc đọc lại trạng thái và làm tiếp. Mức cũ vẫn nhường 0,3 giây.

## Kiểm thử
- Bản lưu không có trường mới đọc ra "Luyện tại chỗ"; toàn bộ test Auto cũ qua mà không sửa kỳ vọng.
- Bộ lọc: quái khác loại không được chủ động đánh, nhưng được đánh trả.
- Đổi khu vực có và không có việc đang đi đường.
- Dữ liệu quái ở client khớp với host.

# Giai đoạn 6: Hỗ trợ đồng đội, nhật ký và sát thương mỗi giây

## Mục tiêu
Nhánh hỗ trợ (Nga My Phật Gia, Võ Đang Tục Gia, Thúy Yên Linh Nữ, Dương Gia Thương Kỵ) chăm được đồng đội trong co-op. Người chơi xem được auto vừa làm gì và hiệu quả ra sao, để chỉnh preset.

## File
- Mới:
  - `game/Core/AutoPlay/AutoPartySupportRules.cs`
  - `game/Core/AutoPlay/AutoPlayLog.cs`: vòng đệm 50 dòng.
  - `game/Core/AutoPlay/AutoDpsMeter.cs`
  - `game/Core.Tests/AutoPartySupportRulesTests.cs`, `AutoDpsMeterTests.cs`
- Sửa: `AutoPlaySnapshot.cs` (thêm đồng đội trong tầm), `AutoPlayBrain.cs`, `AutoPlayWindow.cs` (tab Nhật ký và tab Sát thương).

## Luật hỗ trợ đồng đội
- Hồi máu cho đồng đội: chọn người có % máu thấp nhất trong tầm chiêu, khi người đó dưới ngưỡng (mặc định 60%). Bản thân dưới ngưỡng nguy hiểm thì vẫn ưu tiên mình trước.
- Buff cả đội: dùng lại khi đa số đồng đội trong tầm thiếu buff.
- Giải hiệu ứng xấu: khi có đồng đội đang bị khống chế.
- Hồi sinh đồng đội (Đại Từ Đại Bi Chú): chỉ khi có `CostItemId` trong túi và quanh đó không còn quái đánh.

## Nhật ký và sát thương mỗi giây
- Mỗi quyết định ghi một dòng: thời gian, chiêu, lý do (ví dụ "buff sắp hết", "chuỗi bước 2", "giữ nộ cho …"), và kết quả host trả về.
- Đo sát thương mỗi giây: tổng sát thương bản thân gây ra trong 10 s và 60 s gần nhất, kèm phần đóng góp của từng chiêu. Lấy từ sự kiện combat có sẵn mà client nhận được.

## Kiểm thử
- 3 đồng đội có máu 80%, 50%, 55% thì hồi cho người 50%. Bản thân 25% thì hồi mình trước.
- Nhật ký là vòng đệm, giữ tối đa 50 dòng.
- Sát thương mỗi giây trong cửa sổ 10 s tính đúng với chuỗi sự kiện giả định.
- Chơi co-op 2 người, một người là Nga My Phật Gia: đồng đội được hồi máu đúng lúc.

## Sau giai đoạn này
- Cập nhật `docs/content-inventory.md` (mục tính năng) và thêm hướng dẫn ngắn dùng auto vào docs.
- Chỉnh preset dựa trên số liệu sát thương mỗi giây thu được.

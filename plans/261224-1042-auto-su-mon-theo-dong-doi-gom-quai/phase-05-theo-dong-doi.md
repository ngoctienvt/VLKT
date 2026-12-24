# Giai đoạn 5: Theo và đánh cùng đồng đội

## File
- Mới: `game/Core/AutoPlay/FollowAutoTask.cs`, `FollowTargetPicker.cs`, test; `game/Net/CoopFollow.cs`; `game/AutoPlay/AutoPlayDriver.Follow.cs`.
- Sửa: `LiveSelfSync.cs`, `CoopAutoPlaySync.cs`, `CoopUiActions.cs` (lệnh `party_go`), `PartyFrames.cs`, `AutoPlayWindow.cs`.

## Đồng bộ
Host gửi cho người đang theo: vị trí người dẫn (kể cả ngoài 135 m), khu vực, mục tiêu đang đánh, đang đi hay đứng, chết hay không, đang trên thuyền hoặc đang bay hay không.

## Đi theo
- Giữ cách 3–6 m. Đang đứng thì chỉ chạy khi xa hơn 8 m, để không giật tới lui.
- Mỗi người theo có góc lệch riêng, không chồng hình.
- Người dẫn xa hơn 20 m: bỏ đánh, chạy theo. Trên 60 m hoặc không có đường: gọi `party_go`.
- `party_go`: host dùng `SuMonTravel.Find` với đích là người dẫn, cùng thời gian niệm 3 giây. Từ chối khi người dẫn ở phụ bản mà mình không ở đó.
- Người dẫn chết, trên thuyền, đang bay hoặc mất kết nối: đứng chờ ở chỗ an toàn. Mất kết nối quá 60 giây thì dừng.
- Vào phụ bản cùng tổ đội: tiếp tục theo, không tắt vì đổi khu vực.
- Hai người theo lẫn nhau: từ chối và báo lý do.

## Đánh cùng
- Ba kiểu: Đánh mục tiêu người dẫn (mặc định), Đánh tự do quanh người dẫn, Chỉ theo và hỗ trợ.
- Thứ tự mục tiêu: quái đang đánh mình → quái đang đánh người dẫn → mục tiêu người dẫn → quái gần nhất (chỉ ở kiểu tự do).
- Quái đang đánh đồng đội là mục tiêu hợp lệ, khác với treo máy.
- Không đuổi quái quá 15 m tính từ người dẫn.
- Hỗ trợ hồi máu, buff đồng đội dùng lại `AutoPartySupportRules`, ưu tiên người dẫn.
- Gom quái mặc định tắt. Nếu bật thì chỉ gom trong 15 m quanh người dẫn và không kéo quái qua người dẫn đang yếu máu.

## Kiểm thử
- Khoảng cách 7,9 m đứng yên, 8,1 m chạy; mục tiêu cách người dẫn 15,1 m bị bỏ.
- Đủ bốn bậc ưu tiên mục tiêu, và cả ba kiểu đánh.
- `party_go`: đường thường, sau tường, khác khu vực, người dẫn trong phụ bản.
- Chạy hai máy (host dẫn client theo, rồi đổi vai): 5 phút qua nhiều bãi, một chuyến Xa Phu, một phụ bản.

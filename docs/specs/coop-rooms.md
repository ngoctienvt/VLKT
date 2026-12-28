# Phòng co-op

- **Chơi đơn** dùng Godot OfflineMultiplayerPeer, không mở cổng phòng.
- **Tạo phòng co-op** mở phòng đến khi người tạo thoát. Bạn bè bật cùng mạng Radmin VPN, chọn **Vào phòng bạn bè**, chọn phòng rồi chọn nhân vật. Phòng đầy sẽ bị khóa.
- **Phòng độc lập** chạy `run-room.bat` ở thư mục gốc trên Windows có .NET SDK và Godot Mono. Giữ cửa sổ máy chủ mở, chạy game riêng và tham gia như khách. Người tạo có thể thoát game. Tắt cửa sổ máy chủ, tắt máy hoặc mất VPN sẽ làm gián đoạn phòng. Không chuyển host tự động. Hãy để người chơi rời phòng trước khi tắt máy chủ.

Host phát tên nhân vật chủ phòng (hoặc “Phòng độc lập”), số người và cổng mỗi giây trên adapter Radmin. Danh sách loại phòng sau 5 giây không nhận tin. Khi không thấy phòng, kiểm tra firewall UDP 47777 và cổng game 7777–7781. Có thể nhập IPv4 hoặc IP:cổng, trên máy chủ có thể dùng 127.0.0.1. Dùng cùng bản game và dữ liệu.

## Độ khó của phòng

Bốn chế độ của map gốc (hộp thoại `tg8dr`), khai báo ở `game/Core/GameDifficulty.cs`. Người chơi đơn hoặc chủ phòng chọn ở màn chọn nhân vật; game nhớ lựa chọn cho lần sau. Phòng độc lập chạy `run-room.bat do-kho=tan_thu` (`tan_thu`, `hiep_khach`, `anh_hung`, `tong_su`).

| Chế độ | Gây ra (`lQpff`) | Nhận vào (`wGrvi`) | Kinh nghiệm mỗi đồng đội (`rm6o`) |
|---|---|---|---|
| Tân Thủ | 130% | 65% | 0 |
| Hiệp Khách (mặc định) | 100% | 100% | 0 |
| Anh Hùng | 50% | 135% | +10% |
| Tông Sư | 30% | 150% | +15% |

- Các tỉ lệ trên nhân thêm vào hệ số nền luôn bật của `zqd`: nhân vật gây ×0,6 (`eKg3`), nhận ×0,75. Quái hơn người đánh 1 chuyển sinh thì sát thương gây ra còn ×0,5, hơn từ 2 thì còn ×0,01; tính theo chuyển sinh của từng người, không theo phòng.
- Hệ số áp cho chiêu, đánh thường, độc và đòn phản. Đòn của Cương Thi tính cho chủ nên cũng áp; cú đánh thường của thú thì không. Phần trừ theo % sinh lực không đổi.
- Kinh nghiệm thêm chỉ có ở nhiệm vụ và thưởng (`Vs8`), tính theo số người trong phòng. Hạ quái không có, đúng map gốc.
- Khác map gốc: không khoá save theo chế độ.

## Đăng ký phụ bản

Khi một người đăng ký, những người khác trong phòng nhận hộp thoại hỏi và có 30 giây để trả lời (`game/Core/DungeonInvite.cs`).

- Mọi người trả lời xong thì vào ngay, hết 30 giây cũng vào. Chỉ người đăng ký và người đã đồng ý được đưa vào; từ chối hoặc im lặng thì ở lại.
- Người đăng ký có thể huỷ trong lúc chờ. Người đăng ký rời phòng hoặc trọng thương thì lượt đăng ký bị huỷ.
- Độ khó mặc định theo người có chuyển sinh thấp nhất trong số người thật sự vào và đủ điều kiện.
- Người đăng ký chọn độ khó trong hộp thoại hiện ra khi vào từ NPC (hoặc ở lối vào Tần Lăng tầng 2), từ chuyển sinh của mình xuống đến mức phụ bản yêu cầu (`game/Core/DungeonDifficulty.cs`). Lời mời ghi rõ độ khó đã chọn. Lựa chọn này thay cho lệnh giảm cấp ở NPC. Yêu Tháp và khu mở không chọn được. Đây là luật riêng của bản remake.
- Yêu Tháp không mời người chưa đủ chuyển sinh.
- Trong phụ bản và Quỷ Môn Hồi Lang, quái và boss có nhãn chuyển sinh trên đầu và ở khung mục tiêu (`game/Core/MobRebirthTag.cs`). Màu theo mức phạt sát thương: xanh khi không bị phạt, cam khi quái hơn 1, đỏ khi hơn từ 2. Bảng ải ghi chuyển sinh của quái ở ải hiện tại.
- Bảng DPS đo từng boss. Thái Hư Huyễn Cảnh không có boss nên đo cả đợt quái của mỗi ải thành một bảng (`game/Net/CoopBossDamageMeter.cs`).
- Phòng chỉ có một lượt phụ bản cùng lúc. Khi còn đồng đội ở trong, người ở ngoài không mở được phụ bản khác, và người mới vào phòng phải chờ lượt kế tiếp.
- **Kết nối lại giữa lượt.** Nếu mất kết nối khi đang ở trong phụ bản, vào lại cùng phòng bằng đúng nhân vật. Host đưa bạn đến điểm vào ải hiện tại nếu lượt vẫn đang chạy và bạn đủ chuyển sinh của ải. Đồng hồ, số quái, máu boss và trạng thái chờ chuyển ải giữ nguyên. Không tốn thêm vé, không nhận bù thưởng ải đã qua khi vắng mặt. Đồ riêng của lượt còn trên đất chưa hết hạn vẫn thuộc về bạn.
- Suất vào lại hết khi rời phụ bản, lượt kết thúc hoặc host đóng phòng. Bản lưu cũ nằm trong phụ bản không còn lượt hợp lệ sẽ đưa nhân vật về Biện Kinh. Test Nhanh chỉ nhận ra lần vào lại trong cùng tiến trình game vì không ghi bản lưu.
- Kiểm thử kết nối lại bằng hai tiến trình Godot Debug với `-- dungeon-reconnect-smoke server` và `-- dungeon-reconnect-smoke client`.
- Chơi một mình thì vào ngay. Khu mở (Quỷ Môn Hồi Lang) không cần hỏi.

## Đồ rơi và độ khó khi chơi nhiều người

Cách chia đồ là luật riêng của bản remake. Độ khó theo map gốc (`z8h`): mỗi người thêm làm quái và boss tăng 30% máu, không tăng công. Map gốc đếm cả phòng (`EO`), bản remake chỉ đếm người tham gia. Chơi một mình thì mọi con số giữ nguyên theo map gốc. Các hệ số nằm trong `game/Core/CoopBalance.cs`.

- **Đồ rơi riêng từng người.** Trong phụ bản và với boss ngoài bản đồ (kể cả boss thế giới, Bộ Phi Yên, Cao Thủ Môn Phái), mỗi người có một lượt tung riêng theo cùng tỉ lệ nên có thể ra món khác nhau. Boss ngoài bản đồ xét May Mắn của từng người, còn bậc chuyển sinh lấy theo người hạ. Quái thường và Tinh Anh ngoài bản đồ thì tung một lần, mỗi người tham gia nhận một bản của đúng các món đó. Mỗi người chỉ thấy và nhặt được bản của mình. Số lượng tính như đi một mình.
- **Ai được chia.** Trong phụ bản là mọi người đang ở trong đó. Ngoài bản đồ là người hạ quái và người đứng cách quái tối đa 35 m, kể cả người vừa gục.
- **Boss ngoài bản đồ chia cho cả phòng.** Mọi người đang trong phòng đều có phần (đồ, bạc, vàng), dù ở xa, không đánh hay đang ở trong phụ bản. Người hạ và người trong 35 m nhặt dưới đất; người còn lại nhận thẳng vào túi và có dòng báo trong khung chat. Độ khó của boss vẫn chỉ tính người trong 35 m. Quái thường, Tinh Anh và thủ lĩnh Quỷ Môn Hồi Lang (phụ bản dạng khu mở) giữ luật 35 m.
- **Thưởng ải và rương** cũng tung riêng cho từng người. Món mỗi lượt chỉ rơi một lần (Thái Hư) được tính riêng cho từng người. Bí kíp phụ bản vẫn xét chuyển sinh của từng người. Sách của cao thủ môn phái và phù Tuyệt Thế vẫn xét theo từng người.
- **Bạc, vàng rơi ra.** Phụ bản và boss: mỗi người nhận đủ, số bạc tung riêng từng người. Quái thường ngoài bản đồ không rơi bạc (theo map gốc), chỉ cho kinh nghiệm và nguyên liệu. Tinh Anh của công tắc Mở rộng cho thêm bạc, mỗi người nhận đủ.
- **Độ khó.** Quái thường ngoài bản đồ không đổi. Quái phụ bản, boss và Tinh Anh thêm máu theo số người, công giữ nguyên:

| Số người | Máu |
|---|---|
| 1 | ×1 |
| 2 | ×1,3 |
| 3 | ×1,6 |
| 4 | ×1,9 |

Số người trong phụ bản cập nhật khi có người vào hoặc rời. Với boss ngoài bản đồ, đang đánh dở thì chỉ tăng chứ không giảm, đến khi boss hồi đầy máu mới tính lại. Máu còn lại luôn giữ nguyên tỉ lệ.

Kinh nghiệm và lượt giết cho nhiệm vụ vẫn chỉ tính cho người hạ quái.

Kiểm tra qua mạng (bản Debug): chạy một tiến trình Godot với `-- loot-smoke server` và hai tiến trình với `-- loot-smoke client`.

## Nhân vật cá nhân

Màn tạo nhân vật điền sẵn tên võ hiệp có dấu. Bấm **Đổi tên gợi ý** hoặc sửa trực tiếp. Solo và co-op dùng chung danh sách nhân vật tại `saves/_personal/<mã nhân vật>/character.json`. Bản thử cũ vẫn ở `saves/` và không được tự nhập. Test Nhanh mặc định tắt và không ghi vào save cá nhân.

Mỗi người gửi dữ liệu nhân vật cho host khi vào phòng. Host mô phỏng trận đấu và gửi cập nhật riêng cho máy sở hữu nhân vật. Hai máy có thể dùng trùng tên. Mỗi nhân vật có mã riêng trong bản lưu để host nhận ra khi kết nối lại. Cần cùng phiên bản game, dữ liệu và giao thức mạng (`NetProtocol.Version`).

- Game kiểm tra túi đồ, trang bị, cấp và hoàn thành nhiệm vụ mỗi 0,5 giây. Các thay đổi còn lại như kinh nghiệm, vị trí và tiền được kiểm tra mỗi 2 giây. Game ghi nền khi có thay đổi, giữ ba bản dự phòng và thử đọc bản gần nhất nếu JSON chính bị cắt hỏng.
- Có thể dùng `-save` hoặc **Lưu game**. Khi thoát qua menu hoặc đóng cửa sổ, khách chờ host gửi bản cuối tối đa 3 giây. Nếu mất kết nối đột ngột, bạn chỉ giữ được tiến trình đã ghi trên máy. Thời gian thực tế phụ thuộc mạng và tốc độ ổ đĩa.
- Chỉ chơi với người tin cậy. Dò phòng giới hạn trên Radmin nhưng cổng game vẫn có thể nhận kết nối từ các mạng khác. Chưa xác thực tài khoản hay chống sửa save. Host có thể xem và thay đổi tiến trình nhân vật tham gia phòng.

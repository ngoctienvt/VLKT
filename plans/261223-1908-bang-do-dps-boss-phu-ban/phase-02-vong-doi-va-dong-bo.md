# Giai đoạn 2: Vòng đời theo boss và đồng bộ mạng

## File

- Tạo `game/Net/CoopBossDamageMeter.cs` (partial của `CoopNetworkManager`), `game/Core/BossMeterDto.cs`, `game/Net/BossMeterSmoke.cs`.
- Sửa `CoopNetworkManager.cs`, `CoopHeroBasicAttack.cs`, `CoopJianghuTomes.cs`, `CoopDungeonMechanics.cs`, `CoopDungeonSpawns.cs`, `CoopDungeonStageFlow.cs`, `CoopDeathRespawn.cs`, `CoopUiActions.cs`, `CombatNetEvents.cs`, `MainController.cs` (tham số smoke).

## Các bước

1. Gọi `Combat.Sink.Report` ngay sau khi trừ máu, trước `HandleMobKilled`, ở bốn chỗ: đánh thường, mật tịch giang hồ, Hiệp Khách, cơ quan trừ 7%. Hai chỗ đầu lấy `ElementMultiplier` từ kết quả đã tính. Hiệp Khách không qua `DamageCalculator` nên không xét hệ. Cơ quan dùng nguồn null.
2. Nghe `Sink.OnReported`: chỉ nhận nạn nhân có mã `dg_boss_` khi `ActiveDungeon` đang chạy.
3. Quản lý danh sách `BossDamageMeter`:
   - Đòn đầu lên một boss: xoá các bảng đã đóng băng, tạo bảng mới. Khoá theo số thứ tự lần xuất hiện, vì mã boss có thể trùng khi boss hồi sinh.
   - `HandleMobKilled` với `dg_boss_`: đóng băng ở đầu hàm, trước khi chuyển ải.
   - `ExpireTimedMobs`, `ClearDungeonMobs(includeBosses: true)`, `ClearDungeonRun`: đóng băng các bảng đang chạy.
   - Bắt đầu phụ bản mới: xoá hết.
4. Khoá người chơi bằng `PlayerSession.PlayerId`, để người rớt mạng vào lại vẫn cộng tiếp. Người đang ở trong ải mà chưa gây sát thương vẫn hiện với số 0.
5. Gửi dữ liệu theo mẫu `TickChienTich`: host dựng mỗi giây và chỉ gửi khi có thay đổi, cho người đang ở trong ải. Dùng RPC `Reliable` vì bảng chi tiết có thể vượt một gói tin, và một lần gửi ngay khi đóng băng. DTO có `Seq` tăng dần; client bỏ bản cũ.
6. DTO chỉ chứa mã kỹ năng và mã thú, client tự tra tên. Đo kích thước JSON với 4 người × 20 dòng; mục tiêu dưới 12 KB. Nếu vượt thì rút ngắn tên trường.
7. Người vào giữa trận nhận bản đầy đủ ở lần gửi kế tiếp; nếu mọi bảng đã đóng băng thì gửi một lần khi họ vào ải.
8. Tăng `NetProtocol.Version` lên 12.

## Kiểm tra

- Test Core: DTO tuần tự hoá hai chiều giữ nguyên số và `ElementMult = null`.
- `boss-meter-smoke`: mở phụ bản, đánh boss bằng kỹ năng, đánh thường, cương thi và Hiệp Khách. So tổng bảng với máu boss đã mất (sai số dưới 0,01). Hạ boss, kiểm tra đóng băng, đánh boss sau và kiểm tra bắt đầu từ 0.
- Smoke xác nhận `HandleMobKilled` chỉ chạy một lần mỗi boss.
- Chạy lại `dungeon-smoke` để chắc luồng ải không đổi.

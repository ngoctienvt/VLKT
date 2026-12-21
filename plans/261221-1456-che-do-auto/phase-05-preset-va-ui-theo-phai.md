# Giai đoạn 5: Preset 20 nhánh và UI theo phái

## Mục tiêu
Mỗi nhánh có combo mặc định hợp lý. Bảng auto hiển thị theo phái và nhánh của nhân vật: thanh tài nguyên riêng, sơ đồ chuỗi chiêu, các tùy chọn chỉ phái đó cần.

## File
- Mới:
  - `game/Content/auto-presets.json`: viết tay, không do script sinh ra.
  - `game/Core/AutoPlay/AutoPresetLoader.cs`, tải qua `ContentLoader`.
  - `game/UI/Windows/AutoPlayWindow.cs`
  - `game/Core.Tests/AutoPresetTests.cs`
- Sửa: `game/Core/ContentLoader.cs`, `game/UI/Windows` (đăng ký cửa sổ), `game/UI/Keybinds.cs`.

## Cấu trúc preset (mỗi nhánh)
```json
{
  "thieu_lam/vo_tong": {
    "roles": { "<skillId>": "burst" },
    "priority": ["<skillId>", "..."],
    "combos": [{ "path": ["<id1>", "<id2>", "<id3>"], "when": "aoe>=3" }],
    "holdResource": { "skill": "<id>", "when": "elite" },
    "spread": ["<id>"],
    "zoneSkills": ["<id>"],
    "itemWarn": { "<itemId>": 5 },
    "resourceBar": "nokhi"
  }
}
```
Preset dùng id kỹ năng. Test kiểm tra mọi id có trong `skills.json` và đúng phái/nhánh.

## Nội dung
- Đưa combo trong [combo-goi-y-theo-nhanh.md](combo-goi-y-theo-nhanh.md) vào preset của cả 20 nhánh. Đây là mặc định ban đầu; chỉnh tiếp dựa trên số liệu sát thương mỗi giây ở giai đoạn 6.
- **Mỗi nhân vật một cấu hình** (người dùng chốt 21/12/2026). Không có nhiều bộ hay kiểu chơi mẫu. Preset của nhánh chỉ là giá trị khởi tạo, và là đích của nút "Về mặc định".

## UI `AutoPlayWindow`
- Đầu cửa sổ: tên phái/nhánh và chọn mức auto.
- Thanh tài nguyên theo nhánh:
  - Nộ khí 0/MaxNoKhi.
  - Số vật phẩm `ItemCost` (Thiên Phật Châu, Cơ Quan, tên, Thi Phù…).
  - Trạng thái thú, cưỡi ngựa, điệu múa đang dùng.
- Sơ đồ chuỗi chiêu, nếu nhánh có: các bước 1 → 2 → 3, sáng lên khi cửa sổ đang mở.
- Danh sách chiêu chia theo vai trò, kéo thả để đổi thứ tự. Mỗi chiêu có công tắc "auto dùng" / "mình tự bấm".
- Tùy chọn chỉ hiện khi nhánh cần: giữ nộ, ngưỡng mở chuỗi, ưu tiên hồi đồng đội, cảnh báo vật phẩm.
- Ngưỡng thuốc, bán kính neo, né tinh anh, nhặt đồ.
- Mọi thay đổi lưu vào `AutoPlayConfig` của nhân vật. Nút "Về mặc định" lấy lại từ preset.

## Kiểm thử
- Preset: đủ 20 nhánh; mọi id tồn tại và đúng nhánh; mọi đường chuỗi hợp lệ theo `RequiresComboFrom`.
- Đổi thứ tự hoặc tắt chiêu trong UI thì brain đổi theo (test ở Core với config đã chỉnh).
- Mở cửa sổ ở ít nhất 5 phái khác nhau trong Godot và chụp màn hình để kiểm tra.

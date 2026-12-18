# Phase 1 — Nền tảng: art UI, Theme, kiến trúc cửa sổ

## Mục tiêu
Có bộ tài sản UI dùng được trong Godot, một Theme chung và khung code để mọi phase sau chỉ việc lắp ráp.

## 1.1 Ảnh chụp hiện trạng (baseline)
- Chạy game bằng Godot 4.7.2 .NET trên Desktop ở 1920×1080.
- Chụp sảnh, HUD, 6 bảng B/K/I/U/M/NPC. Lưu vào `plans/261217-1550-ui-ux-overhaul/baseline/` để so sánh trước và sau.

## 1.2 Trích art UI gốc
- Viết `tools/extract/src/extract-ui-frames.mjs`: đọc danh sách file theo mẫu (`FrameUI_*`, `FrameButton_*`, `VLKT_CASTINGBAR*`, `CharImg*`, `vatpham*`, `daquy*`, `mattich*`, `NPC_text*`), chuyển sang PNG bằng `parsers/blp.mjs`, ghi ra `data/raw/ui/<nhóm>/`.
- Trích thêm icon vật phẩm `BTN*` từ `VLKT v2.396.w3x` qua `archive.mjs` (data pack chỉ có bản `DISBTN`).
- Sinh `data/raw/ui/ui-manifest.json` ghi kích thước từng ảnh. Với nine-patch, ghi thêm lề cắt (margin).
- Thêm trường `iconPath` cho `game/Content/items.json` trong script sinh nội dung (`generate-content.mjs`), không sửa tay file json.

## 1.3 Theme chung
- `game/UI/Theme/vlkt_theme.tres`:
  - Font UTM Alexander (sao chép `FRIZQT__.TTF` vào `game/UI/Theme/Fonts/`), có viền chữ cho chữ nằm trên nền 3D.
  - Kiểu chữ: `Title` 28, `Header` 20, `Body` 16, `Small` 14, `Tiny` 12 (chỉ dùng cho số trên icon).
  - StyleBox cho Panel, Button (normal, hover, pressed, disabled, focus), LineEdit, ProgressBar, Tooltip, TabBar, ScrollBar, dùng nine-patch từ khung gốc.
- `game/UI/Theme/UiColors.cs`: màu chữ (thường, nhấn, phụ, cảnh báo, lỗi), 6 màu phẩm chất (Trắng, Xanh lá, Xanh lam, Tím, Hoàng Kim, Bạch Kim), màu HP/MP/EXP. Theme, nameplate và tooltip đều lấy màu từ đây.
- Đặt Theme ở cấp `project.godot` (`gui/theme/custom`) để mọi control tự nhận, bỏ toàn bộ `AddThemeColorOverride` và `MakePanelStyle` rải rác.

## 1.4 Kiến trúc UI
Tách `GameHud.cs` thành các file nhỏ (mỗi file dưới 300 dòng):
```
game/UI/
  UiRoot.cs                 // CanvasLayer gốc: giữ HUD, WindowManager, Toast, Tooltip
  WindowManager.cs          // mở/đóng/toggle, ngăn xếp ESC, 1 instance/cửa sổ, nhớ vị trí kéo
  UiTextFormatter.cs        // tên hiển thị từ id (phái, nhánh, khu vực, phụ bản), định dạng số 1.234.567
  Common/GameWindow.cs      // khung cửa sổ: tiêu đề, nút ?, nút X, kéo được
  Common/ItemSlot.cs        // ô icon: viền phẩm chất, số lượng, cooldown, kéo-thả
  Common/TooltipService.cs  // tooltip giàu nội dung, có so sánh trang bị
  Common/ConfirmDialog.cs
  Common/ToastService.cs    // thông báo giữa màn hình, tách khỏi khung chat
  Hud/...                   // phase 3
  Windows/...               // phase 4, 5
  Screens/...               // phase 2, 7
```
- Cửa sổ cập nhật tại chỗ: khi dữ liệu đổi chỉ cập nhật giá trị và ô bị đổi, không xoá rồi dựng lại.
- HUD cập nhật theo sự kiện hoặc tối đa 10 lần/giây, thay cho việc gọi `RefreshStats` mỗi lần đồng bộ actor.
- Mọi thao tác thay đổi trạng thái đi qua `CoopNetworkManager`. Thêm action còn thiếu: `ActionAdvanceHoaCanh`, `ActionChuyenSinh`, `ActionUpgradeAcupoint`, `ActionSellItem`, `ActionUnequip`. Xoá các lời gọi `p.Try...` trực tiếp trong UI.
- Kết quả action trả về dạng `{ ok, messageKey, args }` thay cho chuỗi thô, để UI chọn hiện toast hay ghi vào log.
- `UiTextFormatter` là nơi duy nhất đổi id sang tên hiển thị. Thêm test trong `Core.Tests` bảo đảm mọi id phái, nhánh, khu vực và phụ bản đều có tên.

## File chính
Tạo mới các file trong `game/UI/` như cây trên, cùng `tools/extract/src/extract-ui-frames.mjs`. Sửa `GameHud.cs` (tách dần rồi xoá), `MainController.cs` (chỉ đổi tham chiếu `Hud`), `Net/CoopNetworkManager.cs` (thêm action), `project.godot`.

## Kiểm chứng
- `dotnet build` pass. Game chạy được, giao diện giữ nguyên chức năng như trước khi tách.
- Mở từng ảnh PNG đã trích: không ảnh nào lỗi màu hoặc lỗi alpha.
- Test `UiTextFormatter` pass.

## Rủi ro và cách lùi
- Tách file làm hỏng luồng sự kiện. Cách xử lý: tách từng vùng một, sau mỗi vùng chạy game kiểm tra.
- Nếu nine-patch từ khung gốc bị vỡ góc, dùng `StyleBoxFlat` với màu lấy mẫu từ khung gốc.

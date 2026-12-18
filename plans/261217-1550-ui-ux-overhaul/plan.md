---
status: in-progress
created: 2026-12-17
builds_on: ../261217-1510-vlkt-playable-polish/plan.md
related: ../261217-1534-vfx-combat-rework/plan.md
---

# Hoàn thiện UI/UX toàn bộ game (từ prototype → bản phát hành)

## Mục tiêu
Người chơi mới mở game lần đầu phải tự hiểu được cách chơi mà không cần đọc hướng dẫn: màn hình gọn, chữ dễ đọc, mỗi thông tin nằm đúng một chỗ, mọi bảng mở và đóng theo cùng một cách. Giao diện có phong cách thống nhất như một game hoàn chỉnh, không còn dấu vết prototype (chữ debug, id thô, số giả, nút trùng chức năng).

## Hiện trạng (đọc code ngày 17/12/2026)
- Toàn bộ UI nằm trong một file `game/UI/GameHud.cs` (788 dòng), dựng bằng code, mỗi control tự đặt màu và viền. Không có Theme chung, không có font riêng; Godot dùng font mặc định.
- Các bảng B/K/I/U/L/M/NPC dùng chung một modal. Mỗi lần bấm nút, `ClearModal` xoá toàn bộ control rồi dựng lại, nên bảng nháy và mất vị trí cuộn.
- Bảng nào cũng là danh sách chữ kèm nút. Túi đồ không có lưới ô hay icon vật phẩm, không có tooltip. Bảng nhân vật không có ô trang bị.
- Lỗi prototype nhìn thấy được:
  - Tiêu đề sảnh ghi "GODOT 4.7 REMAKE".
  - Hiện id thô: phái `thieu_lam`, khu vực `BIEN_KINH`, phụ bản `npc.DungeonId`.
  - Số giả lúc khởi tạo: "Lực chiến: 29760", "Bạc: 100000"; dòng "Sẵn sàng" tĩnh.
  - Phím U và L mở cùng một bảng. Nút "Chiến Tích" mở bảng Nhân vật. Nút nhanh U/M/L/I trùng với hàng 7 nút menu.
  - Lời chào nói "Q/W/E/R/T" trong khi thanh kỹ năng có 10 ô.
  - Bấm "Vào phòng bạn bè" ẩn sảnh ngay, trước khi biết kết nối thành công hay không.
  - `SetSelectedTarget` và `LoadExtractedIcons` là hàm rỗng, nên không có khung mục tiêu.
  - Bảng Chuyển Sinh gọi thẳng `p.TryAdvanceHoaCanh(...)` trên UI thay vì gửi qua `_main.Net`. Ở client co-op thao tác này không đồng bộ.
- UI trong thế giới 3D: tên kèm `HP/MaxHP` dạng chữ trên đầu quái, thanh máu là `BoxMesh` không có nền, số sát thương chỉ có 2 kiểu (thường và bạo kích).
- Chưa có: màn tiêu đề, màn tải, menu ESC, cài đặt, khung mục tiêu, thanh EXP, buff/debuff, theo dõi nhiệm vụ, màn chết và hồi sinh, màn kết quả phụ bản, khung đồng đội co-op.

## Tài sản gốc có sẵn (đã kiểm chứng)
- `VLKT23_Data_Pack/VLKT_Data`: 315 file UI gốc, gồm `FrameUI_Character`, `FrameUI_InventoryBackground3` (lưới 8×7), `FrameUI_NPCMenu1-3`, `FrameUI_NPCShop2`, `FrameUI_NhiemVu`, `FrameUI_KinhMach`, `FrameUI_hoacanh*`, `FrameUI_SkillFrameH0-10`, `FrameUI_DangNhap*` (màn chọn 19 nhánh phái, có icon riêng cho từng nhánh), `FrameUI_infopanel*`, 51 khung `VLKT_CASTINGBAR`, 19 chân dung `CharImg`, icon `vatpham`, `daquy1-4`, `mattich`.
- Phong cách gốc: khung viền ngọc bích xanh lục, nền xám xanh đậm, tiêu đề chữ đậm.
- Font `VLKT23_Data_Pack/Fonts/FRIZQT__.TTF` thực chất là "UTM Alexander", có đủ 49/49 dấu tiếng Việt.
- `tools/extract/src/parsers/blp.mjs` đã chuyển thử 9 file BLP/TGA sang PNG thành công.
- Godot 4.7.2 .NET có tại `C:\Users\PC\Desktop\Godot_v4.7.2-stable_mono_win64\`, dùng được để chụp màn hình nghiệm thu.

## Quyết định đã chốt (17/12/2026)
- **Giữ mọi công cụ debug** vì vẫn đang test game: ô Chế độ Test Nhanh trong sảnh (bật sẵn như hiện tại), lệnh chat `-sm`, `-nc`, `-save`…, nút Về Biện Kinh và Lưu. Không xoá hay ẩn công cụ nào. Chỉ sắp xếp lại cho gọn: gom vào mục "Công cụ test" có nhãn rõ ràng, và thêm lệnh `/help` liệt kê các lệnh.
- **Thanh phím tắt giữ 10 ô kỹ năng** như hiện tại (Q W E R D F Z X C T) cùng nút Đồng Hành.
- **Độ phân giải hỗ trợ: từ 1920×1080 trở lên.** Nghiệm thu ở 1920×1080, 2560×1440 và 3840×2160.
- **Làm đúng thứ tự phase** 1 → 8.
- **Phong cách art gốc** (khung ngọc bích `FrameUI_*`) làm sạch theo chuẩn hiện đại.
- **Bố cục HUD kiểu MMO hiện đại**: các khối nổi ở 4 góc, giữa và đáy màn hình thoáng (chi tiết ở phase 3).

## Hướng thiết kế (đã chốt: dùng art gốc)
Dùng lại art gốc làm nền, rồi làm sạch theo chuẩn UI hiện đại:
- Cắt khung gốc thành nine-patch (`StyleBoxTexture`) dùng chung cho mọi cửa sổ. Các bảng có bố cục cố định (túi đồ, nhân vật, shop) dùng nguyên ảnh nền gốc và đặt ô tương tác lên đúng toạ độ.
- Một `Theme` duy nhất: font UTM Alexander, thang cỡ chữ (12/14/16/20/28; chữ thân tối thiểu 14px ở 1080p), bảng màu chuẩn, 6 màu phẩm chất.
- Bố cục HUD kiểu MMO hiện đại (đã chốt): khung nhân vật trên-trái, minimap trên-phải, chat dưới-trái, thanh kỹ năng giữa đáy. Bỏ các khối chồng lấn và thông tin trùng lặp.

## Trạng thái thực hiện (cập nhật liên tục)
| Phase | Trạng thái | Ghi chú |
|---|---|---|
| 1 | hoàn thành | Xem "Ghi chú phase 1" bên dưới |
| 2 | hoàn thành (còn 1 mục kiểm chứng) | Xem "Ghi chú phase 2" |
| 3 | hoàn thành | Ghi chú phase 3 |
| 4 | hoàn thành (thiếu kéo-sắp xếp túi, tách stack, sort) | |
| 5 | hoàn thành | Ghi chú phase 5 |
| 6 | hoàn thành | Ghi chú phase 6 |
| 7 | hoàn thành (trừ màn chết/hồi sinh — chờ người dùng quyết) | menu ESC, Cài đặt, Phím tắt (đổi/báo trùng/mặc định), kết quả phụ bản, hướng dẫn lần đầu, âm thanh UI |
| 8 | gần xong | Đã chụp 3 độ phân giải, quét chuỗi, checklist 8.2, co-op 2 instance; còn playtest 8.3 (cần người) |

### Ghi chú phase 1 (đã làm khác plan, có lý do)
- **Theme**: dựng bằng code (`UI/Theme/VlktTheme.cs`), xuất ra `vlkt_theme.tres` bằng tham số `-- export-theme` và gắn `gui/theme/custom` trong `project.godot`. Khung cửa sổ dùng art gốc cho thanh tiêu đề (có sẵn nút ? và X), thân khung là `StyleBoxFlat` lấy màu mẫu từ art, vì ảnh `FrameUI_*` là bảng cố định kích thước (rủi ro đã nêu trong plan).
- **Tách `GameHud`**: không tách cơ học (phase 2–5 sẽ thay hết). Từng vùng bị thay lần lượt: sảnh ở phase 2, HUD ở phase 3, các modal ở phase 4–5; `GameHud.cs` xoá khi phase 5 xong.
- **Hành động**: mọi thao tác UI đi qua `Net.DoUiAction(kind, a, b, n)` (file `Net/CoopUiActions.cs`). Client co-op nhận trạng thái nhân vật từ host qua RPC (phiên "gương" `Net.LocalSession`) nên HUD và cửa sổ của client có dữ liệu thật. Kết quả `UiActionResult(Ok, Key, Message)`; `Ok` lấy từ việc trạng thái nhân vật có đổi hay không, không đoán theo chữ.
- **Icon vật phẩm**: BTN trích bằng `extract-item-icons.mjs` (đọc qua CASC), gán `iconPath` bằng `add-item-icon-paths.mjs` (không chạy lại `generate-content.mjs` vì nó ghi đè `skills.json` mà plan VFX đang sửa; script sinh nội dung cũng đã được cập nhật để lần sau tự gán).
- **Trích art**: 432/435 ảnh UI sang PNG. 3 file lỗi định dạng BLP, không dùng: `FrameButton_khinhcong0`, `FrameButton_khinhcong2`, `FrameUI_donghanh_select`.
- **Ảnh baseline**: chụp bằng `-- ui-capture baseline size=1920x1080` (`UI/UiCapture.cs`). Baseline được chụp sau vài sửa chữ nhỏ trên `GameHud` (bỏ số giả, bỏ chữ GODOT) nên không còn các lỗi đó; bố cục gốc giữ nguyên.

### Ghi chú phase 2
- Luồng mới ở `UI/Screens/`: `TitleScreen` → (`JoinRoomScreen`) → `CharacterSelectScreen` / `CharacterCreateScreen` → (`CoopLobbyScreen`) → `LoadingScreen`, điều phối bởi `FrontEnd`. `ConnectingOverlay` hiện "Đang kết nối…" + Huỷ, lỗi và timeout 10 giây. `ZoneTransition` mờ đen + biển tên khu vực, gắn vào dịch chuyển (`TeleportLocalPlayerToZone`, `OnLocalZoneChanged`).
- `MainController`: `StartHostGame` tách thành `PrepareHost` / `LoadWorldFor` / `EnterWorld`; `BeginJoin` có callback thành công/thất bại, huỷ và timeout; handshake gửi khi ENet báo đã nối (không còn hẹn giờ 0,6 giây). `Net` thêm sự kiện `OnJoinConnected`, `OnJoinFailed`, `OnHandshakeResult`; `Disconnect` xoá phiên gương.
- Logic thuần ở `Core/FrontEndLogic.cs` (kiểm tra tên 2–16 ký tự, kiểm tra IP, liệt kê/lưu trữ nhân vật) có test.
- Sảnh cũ trong `GameHud` bị ẩn khi dùng luồng mới. Smoke test, `castall-smoke`, `ui-capture` (không kèm `frontend`) và `host-dedicated` vẫn đi đường cũ, không qua màn hình mới.
- Xoá nhân vật = chuyển thư mục sang `saves/_deleted_<id>_<giờ>` (không xoá hẳn).
- Chủ phòng mở phòng và tạo nhân vật ngay khi bấm "Mở phòng", nên bạn bè vào được từ lúc chủ phòng còn ở sảnh (họ vào thẳng thế giới, chủ phòng bấm Bắt đầu sau).
- Ảnh nền menu là gradient ngọc bích dựng bằng code vì art gốc không có ảnh nền sạch; chân dung theo môn phái chọn theo ngoại hình gần nhất (`SectArt.cs`), cần người quen art gốc kiểm tra lại. Plan nhắc "độ khó" của phái nhưng dữ liệu không có trường này nên bỏ.
- Chưa làm: âm thanh hover/click nút (chờ phase 7), "Cài đặt" tạm xám (phase 7), kiểm chứng 2 instance co-op đúng IP (cổng 7777 đang bị tiến trình Godot khác giữ; làm ở phase 8).
- Chụp ảnh: `-- ui-capture after frontend [flow|joinfail] size=WxH`.

## Ghi chú phase 3
- HUD mới nằm ở `game/UI/Hud/` (`HudRoot` + PlayerFrame, PartyFrames, TargetFrame, Minimap, ZoneInfoPanel, QuestTracker, ChatBox, ActionBar, ExpBar, CurrencyPanel, MenuBar, CastBar). Widget HUD cũ trong `GameHud` bị ẩn, chỉ còn khung modal cũ tới phase 5.
- `/help` xử lý tại chỗ (danh sách ở `Core/ChatCommandHelp.cs`). Thanh hành động: 10 ô cố định + ô G/S chỉ hiện khi nhánh có chiêu gán phím đó (khác plan một chút để không mất chiêu); kéo thả đổi ô lưu ở `user://hotbar/<người chơi>.json` (`Core/HotbarLayout.cs`, có test).
- `CastHotkeySkill` đã dùng `Net.LocalSession` nên client cast được; client có cờ Đồng Hành trong bản mirror.
- Chưa làm do thiếu dữ liệu: thanh thi triển (khung đã dựng, `CastBar.Begin` chưa được gọi), icon buff của client (mirror không có buff). Menu "Sổ Nhiệm Vụ" (J) tạm hiện thông báo đến phase 5.
- Điểm chạm với plan VFX: `HandleSnapshot` (thêm `ActorInfos`, tự bỏ chọn khi mục tiêu biến mất), `CastHotkeySkill`, `SetSelectedTarget`. Không đụng `CreateActorVisual`/`SpawnHitVfx`.
- Toạ độ minimap (u=(gx+480)/960) cần kiểm chứng bằng mắt ở phase 8.

## Các phase
| # | Phase | Phụ thuộc | File |
|---|---|---|---|
| 1 | Nền tảng: trích art UI, Theme, kiến trúc cửa sổ, tách `GameHud` | — | [phase-01](phase-01-foundation-assets-theme-architecture.md) |
| 2 | Ngoài game: tiêu đề, chọn phái, sảnh co-op, màn tải | 1 | [phase-02](phase-02-front-end-flow.md) |
| 3 | HUD chính khi chơi — **hoàn thành** (xem ghi chú phase 3) | 1 | [phase-03](phase-03-main-hud.md) |
| 4 | Cửa sổ nhân vật: Nhân Vật, Hành Trang, Kỹ Năng | 1, 3 (tooltip, kéo-thả) | [phase-04](phase-04-character-windows.md) |
| 5 | Cửa sổ thế giới: NPC, Shop, Nhiệm Vụ, Bản Đồ/Phụ Bản, Tiến Cấp | 1, 4 (lưới ô) | [phase-05](phase-05-world-windows.md) |
| 6 | UI trong thế giới 3D: tên, thanh máu, số sát thương, con trỏ | 1 | [phase-06](phase-06-world-space-ui.md) |
| 7 | Hệ thống và phản hồi: menu ESC, cài đặt, chết/hồi sinh, kết quả phụ bản, âm thanh UI | 1, 3 | [phase-07](phase-07-system-screens-feedback.md) |
| 8 | Nghiệm thu: chụp đa độ phân giải, checklist, bạn playtest | 2–7 | [phase-08](phase-08-verification.md) |

Sau phase 1, các phase 2, 3 và 6 làm song song được vì sửa file khác nhau.

## Ràng buộc với plan VFX/combat (`261217-1534`, đang pending)
- Hai plan cùng sửa `MainController.cs` (hiển thị actor, số sát thương) và phần cooldown trên thanh kỹ năng. Không chạy song song hai plan trên cùng file đó. Phase 6 của plan này làm sau khi phase 3–4 của plan VFX xong, hoặc chốt trước ai sở hữu `CreateActorVisual` và `SpawnHitVfx`.
- Thanh thi triển, icon buff/debuff và đếm hồi chiêu chính xác cần sự kiện Cast/Hit ở phase 3 của plan VFX. Trước khi có các sự kiện đó, HUD chỉ dựng khung và đọc `SkillCooldowns` hiện có.
- Thanh kỹ năng giữ 10 ô cố định (đã chốt). Nếu plan VFX đổi roster, chỉ đổi kỹ năng gán vào ô, không đổi số ô.

## Tiêu chí hoàn thành (toàn plan)
1. `dotnet build game/VLKT.csproj` và `dotnet test game/Core.Tests` pass.
2. Chụp màn hình ở 1920×1080, 2560×1440 và 3840×2160 (UI scale 100%), mỗi độ phân giải gồm sảnh, HUD và từng cửa sổ: không vùng nào chồng nhau, không chữ nào bị cắt.
3. Không còn id thô hay số giả ở bất kỳ màn nào (có checklist ở phase 8). Công cụ debug vẫn còn đủ và nằm ở chỗ có nhãn rõ ràng.
4. Mọi cửa sổ mở được bằng phím tắt và bằng nút; ESC đóng cửa sổ trên cùng; mở lại thì giữ vị trí cuộn và tab đang xem.
5. Mọi thao tác trên UI (cộng điểm, học kỹ năng, tiến cấp, mua/bán) đi qua `CoopNetworkManager`; client co-op thấy kết quả giống host.
6. Bạn playtest theo checklist phase 8 và xác nhận.

## Rủi ro
- Nhiều ảnh nền gốc là bảng cố định kích thước (ô vẽ sẵn). Phóng to ở 2560×1440 sẽ mờ. Cách xử lý: phóng theo bội số nguyên khi được, chỉ dùng nine-patch cho khung co giãn.
- Một số icon vật phẩm (`BTN*`) chỉ có trong file `.w3x`, data pack chỉ có bản `DISBTN`. Cần trích thêm từ archive như đã làm với icon kỹ năng.
- UI dựng bằng code nên khó chỉnh trực quan. Phase 1 chuyển các khung lớn sang `.tscn` để chỉnh được trong editor Godot.

## Câu hỏi còn mở
Không còn. Đã chốt: art gốc, giữ debug, 10 ô kỹ năng, từ 1920×1080 trở lên, làm theo thứ tự phase, bố cục MMO hiện đại.

## Yêu cầu bổ sung của người dùng (cho phase 4 – cửa sổ Kỹ Năng)
Cửa sổ Kỹ Năng (K) phải hiển thị theo kiểu cây kỹ năng của game gốc: tiêu đề "Võ công", các tab (Võ công / Sống / Mật tịch / Phó Mật…),
nền tối, mỗi kỹ năng là ô icon có số cấp ở góc, nối nhau bằng đường mũi tên theo thứ tự học/tiền đề, huy hiệu phái ở góc trên phải,
các nhánh xếp thành cột. Có thể kéo icon xuống thanh hành động (đã có HotbarLayout hỗ trợ).

## Ghi chú phase 5
- NpcDialog (thoại/nhiệm vụ/mua/bán/dịch chuyển/phụ bản), QuestLog (J), Map (M), Progression (U/L), DebugSect (F8) xong; `GameHud.cs` còn ~110 dòng, modal cũ đã bỏ.
- Danh sách huyệt đạo trong Kinh Mạch là tự đặt (core nhận mọi chuỗi); Kim Xà chỉ hiển thị thông tin vì chưa có action nâng cấp.
- Tên khu vực/phụ bản lấy từ dữ liệu nên còn vài tên kỹ thuật ("Bãi Train").

## Ghi chú phase 6 (hoàn thành phần chính)
- Mới: `Presentation/ActorOverhead.cs` (tên + cấp + màu quan hệ, thanh máu chỉ hiện khi bị thương/chọn/rê chuột, ẩn xa >40m, bỏ chữ HP/MaxHP), `FloatingTextPool.cs` (tối đa 40, bạo kích/nhận sát thương/hồi/né/exp/bạc), `CursorManager.cs` (kiếm/thoại/nhặt).
- Điểm giao với plan VFX (`vfx-combat-rework`) trong `MainController.cs`: `HandleSnapshot` (khối cập nhật overhead gọi `ActorOverhead.Update`), `SpawnDamageText` (giờ chuyển sang `FloatingTextPool`), `_Process` (`UpdateHover`). `CreateActorVisual` không đổi.
- Chưa làm: chữ hồi máu/né/exp nổi (chưa có sự kiện), biểu tượng "!/?" trên đầu NPC, nhãn loot theo độ hiếm/Alt, beam đồ hiếm.

## Ghi chú phase 7 và 8 (bổ sung)
- Phím tắt: `UI/Keybinds.cs` (bảng hành động → phím, lưu mục [keys] trong settings.cfg), cửa sổ `KeybindsWindow` (bấm phím rồi nhấn phím mới, báo trùng, khôi phục mặc định). Phím L bỏ, chỉ còn U cho Tiến Cấp.
- Kết quả phụ bản: `CoopNetworkManager.OnDungeonResult` (host phát RPC cho cả đội) → `DungeonResultWindow`. Hạng S/A/B theo thời gian dùng.
- Âm thanh UI: `Windows.Sound`, mọi `BaseButton` trong UiRoot, thông báo (`ToastService.OnShown`) đều gọi `AudioManager.PlayCue` với các file gốc `audio/ui/*.wav`.
- Hướng dẫn lần đầu: `TutorialHints` (5 bước, Bỏ qua, tắt trong Cài đặt).
- Dấu !/? trên đầu NPC (`Presentation/NpcMarkers.cs`) và minimap; nhãn loot theo độ hiếm + cột sáng Hoàng Kim/Bạch Kim; Alt hiện tất cả.
- Lỗi thật tìm được nhờ co-op 2 instance: `PartyFrames` dùng tên duy nhất `%Name` không hoạt động với node dựng bằng code, làm client không vào được game khi có đồng đội. Đã sửa.
- Kiểm co-op: `-- coop-ui host` và `-- coop-ui client` (cổng 7790, file `game/CoopUiTest.cs`).
- Menu ESC có "Thoát ra menu chính": lưu, ngắt mạng rồi nạp lại cảnh chính; chưa chạy thử bằng tay.


## Ghi chú đợt 3 (bổ sung sau phase 8)
- Hành Trang: kéo thả đổi ô (`move`), Shift+chuột trái tách chồng (`split`), nút Sắp xếp (`sort`), nút mở Khảm Đá; logic ở `Inventory.TryMoveBagItem/TrySplitStack/SortBag` (có test), mọi thao tác qua `DoUiAction`. Chữ ký trạng thái UI gồm thứ tự túi để thao tác đổi chỗ được tính là thành công.
- Cửa sổ Khảm Đá riêng (`SocketWindow`, hành động `socket`), 2 ô xem trước + mũi tên.
- Cài đặt có thanh trượt âm lượng "Giao diện" (`AudioManager.SetUiVolume`, không còn gắn với Hiệu ứng).
- Mua từ 5.000 bạc trở lên phải xác nhận.
- Kiểm thử luồng thật: `-- coop-ui flow` (sắp xếp, tách, đổi chỗ, khảm, vào Tàng Kiếm bằng Test Nhanh + `/dgclear`, bảng kết quả thật hiện, bấm "Thoát ra menu chính" -> màn tiêu đề). Lệnh test mới `/dgclear` (chỉ khi Test Nhanh).
- Lỗi thật tìm thấy khi thoát ra menu chính và đã sửa: `ConfirmDialog._Input` dùng viewport sau khi cảnh bị nạp lại; `UiRoot` không gỡ móc `NodeAdded`/`ToastService.OnShown`.
- Ảnh phóng 3840 (cắt vùng): dấu tiếng Việt rõ, thẻ nhiệm vụ NPC hiển thị đủ, dấu "!" hiện trên minimap.


## Ghi chú đợt 4: chết và hồi sinh (P7.3)
**Phát hiện đầu tiên:** AI quái đánh người chơi đã có sẵn (`MobAiController`, số liệu thật từ `mob-catalog.json`: công, tầm, tốc đánh, tầm phát hiện, dùng công thức `DamageCalculator` có phòng ngoại/nội và Ngũ hành). Trước đây người chơi hết máu chỉ bị dịch chuyển về Biện Kinh ngay. Đợt này thêm phần còn thiếu:
- Quái bị đánh từ xa thì nổi giận 8 giây, tầm phát hiện mở rộng 30 m (`MobAiController.ProvokedAggroRange`). Boss dùng cùng đường.
- `Core/PlayerDeath.cs`: `DeathState`, `DeathRules` (chết, đếm ngược 10 giây, hồi sinh đầy máu/nội lực, Hồi Sinh Đan, cả đội chết). `DungeonInstance.FailByWipe()`.
- Nguồn bản gốc (`war3map.readable.j`, quanh `zqK`/`zqX`): "trọng thương về thành dưỡng sức", hồi sinh 100% máu, "Tất cả người chơi đều trọng thương, khiêu chiến thất bại". **Không thấy phạt kinh nghiệm hay rơi đồ nên không phạt.** Thời gian chờ gốc là 32 nhịp nhưng chu kỳ không xác định được, nên 10 giây là giá trị chọn, không phải số gốc.
- Hồi sinh tại chỗ dùng vật phẩm mới `hoi_sinh_dan` (Hồi Sinh Đan, 500 bạc, bán ở Chủ Tiệm Dược Phẩm). Thêm bằng script `tools/extract/src/add-revive-item.mjs` (chạy lại cả `generate-content.mjs` sẽ ghi đè các bước ràng buộc kỹ năng thật nên không dùng); dòng tương ứng cũng nằm trong `generate-content.mjs`.
- Trong phụ bản: chết thì hồi sinh ở đầu ải hiện tại; cả đội chết thì thất bại, bảng kết quả hiện "THẤT BẠI — CẢ TỔ ĐỘI ĐỀU TRỌNG THƯƠNG" (sự kiện kết quả có thêm tham số lý do).
- Host: `Net/CoopDeathRespawn.cs` (file riêng). Client nhận trạng thái qua `RpcDeathState`; đồng đội thấy máu 0 + hoạt ảnh Death trong snapshot, khung đồng đội chuyển xám và ghi "(trọng thương)". Người chết không di chuyển, đánh, dùng kỹ năng, nhặt đồ hay dùng hành động UI (trừ hồi sinh và lưu).
- UI: `UI/Hud/DeathOverlay.cs` (màn xám bằng shader, "Bạn đã trọng thương", tên kẻ hạ gục, đếm ngược tự về thành, nút "Về thành" mở sau 3 giây và nút "Hồi sinh tại chỗ"). Chữ sát thương nhận vào màu đỏ (`FloatKind.Taken` cho `mob_attack`).
- Công cụ test (chỉ khi bật Test Nhanh, có trong `/help`): `/god` (bất tử), `/die` (tự chết).
- **Điểm giao với plan VFX:** `MobAiController.Update` (thêm nổi giận + bỏ qua sát thương khi `Invulnerable`, ghi `LastAttackerName`), `MainController.SpawnDamageText` (thêm tham số `taken`) và các lời gọi `if (s.Death.IsDead) return;` trong handler lệnh người chơi của `CoopNetworkManager`. Phần còn lại nằm trong file mới.
- Kiểm chứng: 6 test Core mới (`Core.Tests/PlayerDeathTests.cs`); chạy thật `-- coop-ui death` (cấp thấp, không Test Nhanh, bị Quỷ Môn Đao Binh đánh chết, hồi sinh cả hai cách), `-- coop-ui wipe` (cả đội chết trong Tàng Kiếm, bảng thất bại, /god chịu được quái), co-op 2 instance `-- coop-ui host|client die` (chết/hồi sinh đồng bộ hai chiều).

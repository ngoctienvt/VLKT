# Phase 3 — HUD chính

## Nguyên tắc
- Mỗi thông tin chỉ xuất hiện ở một chỗ.
- Giữa màn hình để trống cho cảnh chiến đấu.
- Chữ trên HUD tối thiểu 14px. Số liệu chi tiết chuyển vào cửa sổ Nhân Vật.

## Bố cục: kiểu MMO hiện đại (đã chốt 17/12/2026)
Các khối nhỏ nổi ở 4 góc, nền trong suốt vừa đủ đọc chữ. Giữa và đáy màn hình để thoáng cho cảnh chiến đấu.
```
┌───────────────────────────────────────────────────────────────────┐
│[Khung nhân vật]      [Khung mục tiêu / Thanh máu Boss]   ┌────────┐│
│ chân dung, HP, MP     tên, cấp, HP, buff của mục tiêu    │Minimap ││
│ buff/debuff                                              └────────┘│
│[Đồng đội 2-4]                                      [Khu vực, đồng hồ PB]│
│                                                     [Theo dõi nhiệm vụ]│
│                     [Toast / Thông báo lớn]                        │
│                                                                    │
│                        [Thanh thi triển]                           │
│[Chat: Tất cả|Đội|Hệ thống]                                         │
│[ … ]         [1][2] [Q][W][E][R][D][F][Z][X][C][T][Đồng Hành]  [Bạc][Vàng]│
│              ═════════════ thanh EXP ═════════════  [B I K U L M J | ⌂ 💾]│
└────────────────────────────────────────────────────────────────────┘
```
- Mỗi khối là một control riêng neo theo góc (anchor), cách mép 16px ở 1080p, co giãn theo UI scale.
- Thanh kỹ năng rộng tối đa 40% màn hình, căn giữa đáy.

## Thành phần
1. **Khung nhân vật** (trên-trái): chân dung `CharImg` theo phái, tên, cấp và CS, thanh HP/MP có chữ số. Hàng icon buff/debuff bên dưới, mỗi icon có thời gian còn lại và tooltip. Thay cho khối stat chữ hiện tại, khối đó chuyển vào cửa sổ B.
2. **Khung đồng đội** (dưới khung nhân vật): khi co-op, mỗi đồng đội có tên, HP và chấm báo ngoài tầm.
3. **Khung mục tiêu** (trên-giữa): làm cho `SetSelectedTarget` hoạt động. Hiện tên, cấp, phẩm cấp quái (thường, tinh anh, boss), HP và hệ Ngũ hành. Boss dùng thanh máu to riêng, có tên và pha.
4. **Góc phải, dưới minimap**: tên khu vực lấy qua `UiTextFormatter`. Trong phụ bản hiện đồng hồ và "Ải 2/5". Bên dưới là ô theo dõi nhiệm vụ (tối đa 3 nhiệm vụ, có tiến độ, bấm vào thì mở sổ nhiệm vụ).
5. **Minimap** (trên-phải): khung tròn hoặc vuông theo art gốc, có chấm người chơi kèm hướng nhìn, đồng đội, NPC (icon theo chức năng: shop, nhiệm vụ, dịch chuyển), quái tinh anh và boss. Nút phóng to/thu nhỏ. Bấm vào minimap thì kéo camera tới đó như WC3.
6. **Thanh hành động** (giữa-dưới):
   - Giữ 10 ô kỹ năng (Q W E R D F Z X C T) và nút Đồng Hành như hiện tại.
   - Mỗi ô có icon, phím tắt, cooldown dạng quét tròn kèm số giây. Ô tối màu khi thiếu nội lực, ô có viền đỏ khi mục tiêu ngoài tầm.
   - Ô kỹ năng chưa học hiện mờ kèm ổ khoá. Ô thuốc HP/MP (phím 1, 2) có số lượng.
   - Kéo kỹ năng từ cửa sổ K thả vào ô. Thứ tự lưu theo nhân vật.
7. **Thanh EXP** sát dưới thanh hành động, rê chuột hiện "12.345 / 50.000 (24,7%)".
8. **Menu icon** thay hàng 7 nút chữ và 4 nút U/M/L/I trùng lặp. Mỗi icon một cửa sổ, tooltip ghi tên và phím tắt. U và L tách thành 2 tab riêng của cửa sổ Tiến Cấp. Giữ nút "Về Biện Kinh" và "Lưu" (công cụ test), đặt thành 2 icon cuối menu, tách khỏi nhóm cửa sổ bằng một vạch ngăn.
9. **Tiền tệ**: Bạc và Vàng có icon, định dạng `1.234.567`, hiện giá trị thật ngay khi vào game.
10. **Lực chiến**: chuyển công thức từ `GameHud.RefreshStats` vào `VLKT.Core` (có test), HUD chỉ hiển thị. Khi lực chiến đổi, hiện số tăng hoặc giảm bay lên.
11. **Chat**: có các tab, nền mờ dần khi không dùng, Enter để gõ. Giữ nguyên các lệnh test (`-sm`, `-nc`, `-save`…). Placeholder ghi "Enter: chat hoặc lệnh — gõ /help để xem lệnh". Lệnh `/help` liệt kê mọi lệnh kèm ví dụ.
12. **Thanh thi triển**: dùng frame `VLKT_CASTINGBAR`. Phụ thuộc sự kiện Cast của plan VFX, trước đó chỉ dựng sẵn.
13. **Toast**: thông báo quan trọng (lên cấp, nhận vật phẩm hiếm, hoàn thành nhiệm vụ, lỗi thao tác như "Không đủ bạc") hiện giữa trên màn hình rồi tự tắt. Log chi tiết vẫn ghi vào tab Hệ thống của chat.

## File
`game/UI/Hud/PlayerFrame.cs`, `PartyFrames.cs`, `TargetFrame.cs`, `ZoneInfoPanel.cs`, `QuestTracker.cs`, `Minimap.cs`, `ActionBar.cs`, `ExpBar.cs`, `MenuBar.cs`, `ChatBox.cs`, `CastBar.cs`, `BuffRow.cs`. Sửa `MainController.cs` để gửi sự kiện chọn mục tiêu.

## Kiểm chứng
- Ở 1920×1080 không vùng nào chồng nhau. Phần trống ở giữa chiếm ít nhất 60% chiều ngang.
- Chọn quái thì khung mục tiêu cập nhật, quái chết hoặc bấm ESC thì khung mục tiêu tắt.
- Kéo kỹ năng vào ô khác, thoát rồi vào lại vẫn giữ thứ tự.

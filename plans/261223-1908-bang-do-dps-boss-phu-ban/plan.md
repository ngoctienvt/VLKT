---
title: Bảng đo DPS theo từng boss phụ bản
status: done
created: 2026-12-23
---

# Bảng đo DPS theo từng boss phụ bản

## Kết quả mong muốn

- Khi đánh boss phụ bản, mọi người trong ải thấy cùng một bảng: tổng sát thương, DPS và % đóng góp của từng người.
- Bấm vào một người bất kỳ (không chỉ mình) để xem sát thương của từng kỹ năng, kèm quan hệ ngũ hành.
- Sát thương của cương thi, thú triệu hồi, Hiệp Khách, độc và phản đòn đều tính cho chủ, nhưng hiện thành dòng riêng.
- Mỗi boss một bảng riêng, đo từ 0.

Không làm: đo quái thường, boss thế giới, lưu lịch sử vào save, xếp hạng, thưởng theo sát thương. Không đổi bất kỳ con số sát thương nào.

## Hiện trạng đã đọc trong code

Host tính toàn bộ sát thương. `CombatDamageSink.Apply` tự ghi là "cổng duy nhất", nhưng thực tế các nguồn sau trừ máu trực tiếp:

| Nguồn | Vị trí | Qua cổng chung? |
|---|---|---|
| Kỹ năng, bẫy, vùng, chiêu riêng của cương thi | `CombatWorld.Strike.cs:465` | Có |
| Độc và sát thương theo nhịp | `CombatDamageSink.ApplyDotTick` | Có, nhưng chỉ có mã buff, không có mã kỹ năng |
| Phản đòn | `CombatWorld.Strike.cs:470`, `CombatWorld.SkillRules.cs:478` | Có, mã `reflect` |
| Đánh thường của nhân vật | `CoopHeroBasicAttack.cs:84` | **Không** |
| Mật tịch giang hồ khi đánh thường | `CoopJianghuTomes.cs:83` | **Không** |
| Hiệp Khách đồng hành | `CoopNetworkManager.cs:776` | **Không** |
| Đòn đánh cơ bản của cương thi / thú | `MobAiController.cs:357` | **Không** |
| Chiêu trừ % sinh lực | `CombatWorld.Strike.cs:399, 464, 467` | **Không** |
| Cơ quan Tử Quang Các ải 5 trừ 7% máu boss | `CoopDungeonMechanics.cs:880` | **Không** |

Nếu chỉ nghe sự kiện `OnDamaged` có sẵn thì bảng sẽ thiếu các dòng "Không". `AutoDpsMeter` của chế độ Auto chỉ đo bản thân từ sự kiện kỹ năng, nên không dùng lại được; giữ nguyên nó.

## Quyết định thiết kế

1. **Chỉ báo cáo, không đổi đường trừ máu.** Thêm `CombatDamageSink.Report(...)` và gọi ở các chỗ trừ máu trực tiếp. Chuyển chúng sang `Apply` sẽ kích hoạt thêm phản đòn và gọi `HandleMobKilled` hai lần.
2. **Sát thương thực nhận.** Ghi `máu trước − máu sau`, nên đòn kết liễu không bị tính dư. Boss hồi máu không trừ vào thành tích.
3. **DPS = tổng sát thương / thời gian trận**, tính từ đòn trúng đầu tiên lên boss tới hiện tại hoặc lúc boss chết. Cả đội dùng chung mẫu số để so được với nhau.
4. **Vòng đời.** Boss chết thì bảng đóng băng để xem lại. Boss kế tiếp nhận đòn đầu tiên thì bảng cũ bị xoá và đo lại từ 0. Rời hoặc thua phụ bản cũng đóng băng, vào phụ bản mới thì xoá.
5. **Nhiều boss cùng lúc** (ải có `ExtraBosses`): mỗi boss một bảng, có nút chọn. Boss hồi sinh nhiều lần cũng tính là boss mới.
6. **Ngũ hành** lấy từ `DamageResult.ElementMultiplier` của từng đòn, không suy lại từ hệ kỹ năng. Vì hệ có thể đổi giữa trận, một kỹ năng có thể có hơn một dòng con:

| Màu thanh | Ý nghĩa | Điều kiện |
|---|---|---|
| Xanh lá | Có lợi (thuận hệ) | hệ số > 1: khắc boss ×1,25; đánh Vô hệ ×1,15 |
| Đỏ | Bất lợi (bị khắc) | hệ số < 1: ×0,75; Vô hệ đánh Ngũ hành ×0,80; đánh Âm hệ khi bị giảm |
| Xám | Trung tính | hệ số = 1, và mọi đòn không xét hệ: độc sát, Quang, trừ % sinh lực, phản đòn, Hiệp Khách |

Chỉ có ba màu cho dễ nhìn. Dữ liệu vẫn phân biệt "hệ số 1" với "không xét hệ" để chú thích khi rê chuột nói đúng lý do.

## Giao diện

Màu thanh cho biết đòn đánh có lợi, bất lợi hay trung tính; nhìn thanh là đủ, không cần đọc chữ.

**Bảng gọn** ở góc phải, dưới thẻ phụ bản; tự hiện khi boss nhận đòn đầu, thu gọn được. Độ dài thanh là sát thương so với người cao nhất. Thanh của mỗi người ghép ba đoạn màu theo tỉ lệ sát thương có lợi, trung tính, bất lợi:

```
Boss Ải 3 · hệ Mộc · 01:42
Ngọc Tiên   4,82 Tr   47,2 N/s   58%
[xanh xanh xanh xanh][xám xám xám][đỏ đỏ]
A Phong     3,49 Tr   34,2 N/s   42%
[xanh xanh][xám xám xám xám]
```

**Cửa sổ chi tiết** mở bằng cách bấm vào một dòng hoặc phím `F10` (`F4` đã dùng cho ngự kiếm). Bên trái là danh sách người, bên phải là kỹ năng của người đang chọn. Mỗi kỹ năng một thanh một màu:

```
Tà Độc Công            1,90 Tr   39%   [xanh]  ×1,25
Cương Thi: đòn đánh    1,20 Tr   25%   [đỏ]    ×0,75
Tà Độc Công (độc)      0,80 Tr   17%   [xám]
Cương Thi: độc         0,52 Tr   11%   [xám]
Đánh thường            0,40 Tr    8%   [xanh]  ×1,25
```

Cuối cửa sổ có một dòng chú thích ba màu.

Số và màu trong hai khung trên chỉ là ví dụ bố cục.

## Giai đoạn

| # | Việc | Phụ thuộc |
|---|---|---|
| 1 | [Ghi nhận đủ nguồn sát thương và bộ cộng dồn trong Core](phase-01-core-ghi-nhan-sat-thuong.md) | — |
| 2 | [Vòng đời theo boss và đồng bộ mạng](phase-02-vong-doi-va-dong-bo.md) | 1 |
| 3 | [Bảng gọn, cửa sổ chi tiết, kiểm tra trong game](phase-03-giao-dien.md) | 2 |

## Tiêu chí nghiệm thu

- Tổng sát thương mọi người cộng "Cơ chế phụ bản" bằng đúng tổng máu boss đã mất.
- Test Core khẳng định số chính xác cho từng nguồn trong bảng hiện trạng.
- Kết quả đánh boss (máu, phần thưởng, số lần gọi chết) không đổi so với trước.
- Khách và chủ phòng thấy cùng số liệu sau khi boss chết.
- Hạ boss A rồi đánh boss B: bảng B bắt đầu từ 0.

## Rủi ro

- Working tree đang có nhiều sửa đổi chưa commit, trùng `CoopNetworkManager.cs`, `CombatEntity.cs`, `HudRoot.cs`, `GameHud.cs`, `Keybinds.cs`. Nên commit phần đó trước khi bắt đầu.
- Thêm RPC mới nên `NetProtocol.Version` tăng 11 → 12: cả phòng phải cùng bản.
- Người khác làm mới độc cùng mã: `BuffManager.Apply` giữ bản và nguồn của người gắn trước, nên sát thương vẫn tính cho người đó. Bảng phản ánh đúng luật hiện tại, không sửa luật.

## Đã chốt với người dùng (23/12/2026)

1. Thuận hệ là có lợi, bị khắc là bất lợi, còn lại là trung tính; thể hiện bằng màu thanh DPS.
2. Bảng của boss vừa chết giữ tới khi boss kế tiếp nhận đòn đầu tiên.

# Chế độ Auto: hỗ trợ khi tự chơi và treo máy

Status: pending — chưa bắt đầu (lập ngày 21/12/2026).
Owner files (mới): `game/Core/AutoPlay/*`, `game/Content/auto-presets.json`, `game/AutoPlay/AutoPlayDriver.cs`, `game/UI/Windows/AutoPlayWindow.cs`, `game/Core.Tests/AutoPlay*Tests.cs`.
Owner files (sửa): `game/Core/SaveModel.cs`, `game/UI/Hud/ActionBar.cs`, `game/MainController.cs` (gắn driver), `game/UI/Keybinds.cs`.

## Hợp đồng brainstorm

- **Kết quả mong muốn:** người chơi bớt phải tự bấm chiêu. Auto chạy được trong lúc tự chơi (bạn di chuyển, chọn quái, bấm tay bất kỳ lúc nào) và chạy được khi treo máy (tự tìm quái quanh điểm neo). Auto hiểu cơ chế riêng của từng phái: nộ khí, chuỗi chiêu, vật phẩm tiêu hao, cưỡi ngựa, Cương Thi, vũ đạo.
- **Ba mức:**
  - (1) Hỗ trợ sinh tồn: thuốc và cứu nguy.
  - (2) Hỗ trợ chiến đấu: người chơi tự tìm và chọn quái. Chiêu chủ động chỉ dùng khi có quái đang chọn. Toggle và buff hỗ trợ dùng thoải mái cả khi không có quái, nếu hợp lúc đó. Auto không bao giờ chọn mục tiêu hay di chuyển.
  - (3) Treo máy: thêm tìm quái và di chuyển.
- **Mỗi nhân vật một cấu hình** (chốt 21/12/2026). Preset của nhánh chỉ là giá trị khởi tạo.
- **Ràng buộc:**
  - Auto là "người chơi ảo" phía client. Nó chỉ gửi đúng các lệnh người chơi vẫn gửi (`SendCastSkill`, `SendMoveOrder`, `DoUiAction("use")`), nên host vẫn kiểm tra mọi lệnh và co-op không đổi giao thức.
  - Không đổi luật combat hay số liệu kỹ năng.
  - Logic quyết định nằm trong Core, là C# thuần. Mọi luật đều có test khẳng định đúng con số.
  - Luật chung, đọc từ dữ liệu kỹ năng (`noKhiCost`, `requiresComboFrom`, `ItemCost`, `RequiresMount`, `RequiresPet`, `Dance`, `ToggleBuff`…). Không viết code gắn với id của một kỹ năng cụ thể; chỗ nào cần riêng thì đưa vào preset JSON.
  - Save cũ vẫn mở được: cấu hình auto mới phải có giá trị mặc định.
- **Ngoài phạm vi:** treo máy khi đã tắt game; tự về thành mua thuốc; né chiêu boss theo từng boss; tự đổi cuốn mật tịch giang hồ.
- **Tiêu chí nghiệm thu:**
  - Bật mức 1: thuốc máu/mana được uống đúng ngưỡng, không gửi lệnh khi thuốc còn hồi chiêu, không bao giờ uống khi đã đầy.
  - Bật mức 2 khi đang tự chơi: auto không bao giờ ra lệnh di chuyển; lệnh bấm tay luôn được làm trước; buff và toggle luôn được giữ (không bấm tắt toggle, không bấm tắt Lăng Ba Vi Bộ).
  - Võ Tông đi hết chuỗi La Hán/Ca Diệp → Vi Đà/Văn Thù → Đại Tu Di/Vô Ảnh mà không lãng phí cửa sổ 4 giây; Thánh Chiến không xả nộ khi đang giữ 10 ô cho Càn Khôn Đại Na Di.
  - Bật mức 3: treo 10 phút ở bãi luyện cấp mà không kẹt quá 5 giây, không rời bán kính neo.
  - Mỗi nhánh trong 20 nhánh có preset mặc định; `castall-smoke` hoặc một lần chơi thử cho mỗi phái không báo lỗi cast lặp lại.
  - Toàn bộ `dotnet test game/Core.Tests` pass; build `game/VLKT.csproj` sạch.

## Kiến trúc

```
Mỗi 0,2 s (MainController đã có timer 0,2 s)
  AutoPlaySnapshot.From(self, đồng đội, quái gần, túi, mục tiêu đang chọn, thời điểm bấm tay gần nhất)
    → AutoPlayBrain.Decide(snapshot, config, preset, trạng thái nội bộ)
      → AutoIntent: None | UsePotion(item) | Cast(skill, target/điểm) | PressTomeV | Move(x,z) | Toggle auto-attack
  AutoPlayDriver (Godot) → gọi lệnh mạng sẵn có, chờ host xác nhận rồi mới quyết định tiếp
```

Thứ tự ưu tiên của brain: Sinh tồn → Điều kiện chuẩn bị (lên ngựa, gọi thú) → Buff/toggle → Bộc phát → Chuỗi chiêu/xả tài nguyên → Xoay vòng → Chiêu lấp chỗ → Di chuyển (chỉ ở mức 3).

## Các giai đoạn

| # | Giai đoạn | Phụ thuộc | Trạng thái |
|---|---|---|---|
| 1 | [Khung auto và sinh tồn](phase-01-khung-va-sinh-ton.md) | — | pending |
| 2 | [Phân loại kỹ năng, buff và xoay vòng](phase-02-phan-loai-ky-nang-va-xoay-vong.md) | 1 | pending |
| 3 | [Tài nguyên phái, chuỗi chiêu, mật tịch giang hồ](phase-03-tai-nguyen-phai-va-chuoi-chieu.md) | 2 | pending |
| 4 | [Treo máy: tìm quái và di chuyển](phase-04-treo-may-tim-quai.md) | 2 | pending |
| 5 | [Preset 20 nhánh và UI theo phái](phase-05-preset-va-ui-theo-phai.md) | 3 | pending |
| 6 | [Hỗ trợ đồng đội, nhật ký và sát thương mỗi giây](phase-06-dong-doi-nhat-ky-dps.md) | 5 | pending |

Giai đoạn 4 có thể làm song song với giai đoạn 3 vì không chung file (chỉ chung `AutoPlayBrain.cs`, nên gộp ở cuối).

## Đã xác minh trong code (21/12/2026)

- Thuốc: `PotionState`, hồi đều trong 10 nhịp, hồi chiêu 15 giây, kênh máu và kênh mana tách riêng. Client dùng thuốc qua `DoUiAction("use", instanceId)` (`UI/GameHud.cs`).
- Hồi chiêu của chiêu: `CombatEntity.SkillCooldowns`, `SkillDefinition.CooldownFor(e)` (thanh kỹ năng đang đọc như vậy).
- Nộ khí: `CombatEntity.NoKhi` và `MaxNoKhi` (gốc 10, cộng yếu quyết). Chuỗi chiêu: `CombatEntity.ComboWindows` cùng các trường `ComboOpenSeconds`, `ComboOpenDelay`, `RequiresComboFrom`.
- Vật phẩm tiêu hao của chiêu: `SkillDefinition.ItemCost` (Thiên Phật Châu, Cơ Quan, tên, Thi Phù…) và `HeroBasicAttackRules.AutoShotItemCost`.
- Cưỡi ngựa: `RequiresMount` kiểm tra `IsMounted`, lấy từ ô trang bị Mount. Không có chiêu lên ngựa, nên auto chỉ cảnh báo.
- Vũ đạo: `CombatEntity.IsDancing`; khi đang múa thì không cast được chiêu múa khác (`CastBlockedWhileDancing`); `EndsDance` (Đoạn Vân Quyết) dừng điệu múa.
- `ConsumeOnRelease`: chiêu gồng có cổng, chỉ trừ vật phẩm khi gồng xong. Không phải kiểu giữ rồi thả phím. Auto chỉ cần không bấm chen trong lúc gồng.
- Chiêu cấp cao (cấp mở L40) có `requiredChuyenSinh` 1–4. Auto chỉ dùng chiêu đã học, nên không cần xử lý riêng.
- Dự đoán động tác bận: `Core/CastAnimationPrediction.cs`.
- Mật tịch giang hồ: `JianghuTomeRules.Activate` và `Cooldown(c8)`. Cuốn 20 bấm V lần nữa sẽ gỡ buff Lăng Ba.

- Phím V: `DoUiAction("jianghu", "cast")`. Hồi chiêu `SkillCooldowns["jianghu_tome"]` đã đồng bộ về client. Kết quả rà chi tiết và luật cho từng cuốn nằm ở giai đoạn 3.

## Câu hỏi còn mở

- Đổi cuốn mật tịch không gỡ buff của cuốn cũ (trừ Lăng Ba), nên người chơi có thể chồng buff. Cần đối chiếu JASS z0g. Đây là việc riêng, ngoài plan này.

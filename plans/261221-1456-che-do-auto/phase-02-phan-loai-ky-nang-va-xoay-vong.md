# Giai đoạn 2: Phân loại kỹ năng, buff và xoay vòng

## Mục tiêu
Mức 2 (Hỗ trợ chiến đấu): auto giữ buff và toggle, rồi xoay vòng chiêu lên mục tiêu người chơi đang chọn. Auto không bao giờ ra lệnh di chuyển ở mức này.

## File
- Mới:
  - `game/Core/AutoPlay/AutoSkillClassifier.cs`: gán vai trò cho từng kỹ năng từ dữ liệu.
  - `game/Core/AutoPlay/AutoCastGate.cs`: kiểm tra một chiêu có dùng được ngay lúc này không.
  - `game/Core/AutoPlay/AutoRotationRules.cs`
  - `game/Core.Tests/AutoSkillClassifierTests.cs`, `game/Core.Tests/AutoRotationRulesTests.cs`
- Sửa:
  - `game/Core/AutoPlay/AutoPlayBrain.cs`
  - `game/UI/Hud/ActionBar.cs`: dấu auto trên từng ô kỹ năng; chuột phải để bật/tắt auto cho riêng chiêu đó.

## Vai trò kỹ năng (tự phân loại, preset có thể ghi đè)
| Vai trò | Nhận biết từ dữ liệu |
|---|---|
| Bỏ qua | `IsPassive` |
| Toggle | `ToggleBuff` |
| Buff tự do | Buff lên bản thân/đồng đội, không gây sát thương, **thời gian buff ở cấp hiện tại ≥ hồi chiêu** (giữ được liên tục) |
| Buff trong trận | Buff có thời gian ngắn hơn hồi chiêu, hồi chiêu < 60 s |
| Để dành: bộc phát | Hồi chiêu ≥ 60 s, thời gian buff < hồi chiêu, có tăng sát thương hoặc kèm đòn đánh |
| Để dành: phòng thủ | Hồi chiêu ≥ 60 s, thời gian buff < hồi chiêu, buff phòng thủ/miễn thương/hồi máu |
| Cứu nguy | có hiệu ứng Heal lên bản thân |
| Đánh thường tự động | `HeroBasicAttackRules.IsAutoAttackSkill` |
| Đánh lan / đặt bẫy | AoE, Trap, mục tiêu kiểu Point |
| Đánh đơn | Projectile, Damage, mục tiêu kiểu Unit |
| Lướt | Dash. Mặc định tắt ở mức 2 |
| Gọi thú | SummonPet, RaiseCorpse |

## AutoCastGate: dùng được khi
- Đã học kỹ năng (cấp > 0) và chiêu không nằm trong danh sách tắt auto.
- Hết hồi chiêu.
- Đủ mana, cộng thêm phần mana dự phòng cho chiêu cứu nguy.
- Đủ nộ khí (`noKhiCost`).
- Đủ vật phẩm (`ItemCost`).
- Nếu `RequiresMount` thì đang cưỡi ngựa; nếu `RequiresPet` thì đã có thú.
- Không đang múa, nếu chiêu bị chặn khi đang múa.
- Không đang gồng hoặc vận công (dựa trên `CastAnimationPrediction` và trạng thái channel).
- Mục tiêu nằm trong tầm. Ở mức 2, nếu ngoài tầm thì chờ, không di chuyển.

Khi một chiêu bị chặn vì thiếu điều kiện chuẩn bị (ngựa, thú, vật phẩm), auto báo toast một lần cho mỗi nguyên nhân.

## Quyết định của người dùng (21/12/2026)
- Ở mức 2, **người chơi tự tìm và chọn quái**. Auto không tự chọn mục tiêu, không di chuyển.
- **Chiêu chủ động** (đánh lan, đánh đơn, bộc phát, khống chế, rải độc, chuỗi chiêu, xả nộ) chỉ dùng khi đang có mục tiêu là quái người chơi đã chọn (hoặc đang đánh thường), còn sống và trong tầm.
- **Chiêu hỗ trợ** (toggle, buff duy trì) dùng thoải mái **cả khi không có quái**, miễn hợp lúc đó:
  - Chỉ buff không gây sát thương và không đòi mục tiêu: hiệu ứng ApplyBuff lên bản thân/đồng đội, không kèm AoE/Damage/Projectile, không phải chiêu múa hay gồng.
  - Không dùng lúc đang ở trong thành/vùng an toàn nếu buff tốn vật phẩm (`ItemCost`).
  - Ngoài trận chỉ buff khi mana còn trên ngưỡng mana của tầng sinh tồn, để không phải uống thuốc vì buff.
  - Chỉ nhóm "Buff tự do" được dùng khi không có quái.

## Hạn chế buff hồi chiêu lâu (người dùng yêu cầu 21/12/2026)
Phân loại không dựa vào hồi chiêu đơn thuần mà dựa vào **tỉ lệ thời gian buff / hồi chiêu ở cấp hiện tại** (tính lúc chạy, vì thời gian buff tăng theo cấp kỹ năng):
- Buff giữ được liên tục (thời gian ≥ hồi chiêu): dùng thoải mái, ví dụ Khất Thiên Thảo Địa (60 s hồi, 180 s buff ở cấp 10), Chiến Định Quyết, Bắc Đẩu Thất Tinh Trận, Phật Âm Chiến Ý.
- Buff có khoảng trống (thời gian < hồi chiêu) và hồi chiêu ≥ 60 s thì **để dành**. Theo dữ liệu hiện có, có 23 chiêu như vậy, ví dụ Dịch Cân Kinh (180 s / 15 s), Thâu Thiên Hoán Nhật (240 s / 20 s), Như Lai Thần Chưởng (90 s / 3,5 s), Long Trảo Thủ (60 s / 30 s), Huyễn Thần Quyết (60 s / 30 s), Tiên Lư Hương (90 s / 20 s).

Luật cho nhóm để dành:
1. **Không bao giờ dùng ngoài trận** và không dùng khi không có mục tiêu.
2. **Bộc phát** chỉ dùng khi có ít nhất một điều kiện:
   - mục tiêu là tinh anh/boss;
   - số quái trong 6 m ≥ ngưỡng (mặc định 4).

   Thêm hai điều kiện bắt buộc:
   - mục tiêu còn ≥ 40% máu, để không phí vào quái sắp chết;
   - đã đánh ít nhất 2 s, để không bấm nhầm khi vừa chạm quái.
3. **Gộp bộc phát:** khi một bộc phát tấn công đang hiệu lực, dùng nốt các bộc phát tấn công khác cũng đang sẵn sàng để cộng dồn. Ngược lại, nếu một bộc phát sắp hồi xong (dưới 5 s) thì chờ nó để dùng cùng lúc.
4. **Phòng thủ để dành** chỉ dùng khi:
   - máu dưới ngưỡng nguy hiểm, hoặc
   - mất ≥ 25% máu trong 3 s, hoặc
   - đang đánh boss và máu < 60%.

   Đang có một buff phòng thủ để dành hiệu lực thì không bấm buff phòng thủ để dành thứ hai.
5. **Chiêu di chuyển hoặc ẩn thân** có hồi chiêu lâu (Tấn Ảnh Lệnh, Tàn Ảnh Quyết…) không bao giờ tự dùng ở mức 2.
6. Mỗi chiêu để dành có lựa chọn trong UI: **Auto theo luật trên** (mặc định) / **Chỉ khi gặp boss** / **Mình tự bấm**.
7. Nhóm "Buff trong trận" (hồi chiêu < 60 s nhưng có khoảng trống) chỉ dùng khi đang có mục tiêu, và dùng lại khi buff đã hết.

## Xoay vòng
1. Toggle chưa bật thì bật. Không bao giờ bấm tắt. Chạy cả khi không có quái.
2. Buff tự do: dùng lại khi đang thiếu, hoặc thời gian còn lại nhỏ hơn thời gian niệm + 1 s. Chạy cả khi không có quái, theo điều kiện ở trên. Buff trong trận chỉ dùng khi có mục tiêu.
3. Để dành: theo luật ở mục "Hạn chế buff hồi chiêu lâu".
4. Đánh lan: dùng khi số quái trong bán kính của chiêu ≥ ngưỡng (mặc định 3). Nhắm vào tâm cụm quái.
5. Đánh đơn: chọn theo thứ tự ưu tiên của preset. Nếu chưa có preset thì ưu tiên chiêu có hệ số sát thương chia cho hồi chiêu cao hơn.
6. Chiêu lấp chỗ hoặc đánh thường tự động.
- Mục tiêu: chỉ lấy quái người chơi đang chọn. Chưa chọn thì bước 3–6 không chạy, chỉ bước 1–2 và tầng sinh tồn.

## Kiểm thử
- Bộ phân loại: mỗi vai trò có một kỹ năng thật làm ví dụ:
  - Kim Chung Tráo là Toggle.
  - Khất Thiên Thảo Địa ở cấp 10 là Buff tự do (180 s ≥ 60 s). Ở cấp thấp mà thời gian buff < 60 s thì là Để dành.
  - Dịch Cân Kinh là Để dành: bộc phát. Thâu Thiên Hoán Nhật là Để dành: phòng thủ.
- Để dành:
  - Không có mục tiêu: không bao giờ dùng.
  - 3 quái thường còn 100% máu: không dùng bộc phát. 4 quái: dùng.
  - Tinh anh còn 39% máu: không dùng bộc phát.
  - Máu 50%, không mất máu nhanh, không phải boss: không dùng phòng thủ. Mất 25% máu trong 3 s: dùng.
  - Một bộc phát đang hiệu lực: bộc phát thứ hai sẵn sàng thì dùng ngay.
- AutoCastGate: mỗi điều kiện có một case bị chặn và một case cho qua.
- Xoay vòng:
  - Không bao giờ trả về `Move` ở mức 2.
  - Toggle đang bật thì không cast lại.
  - Buff còn 0,5 s thì cast lại; còn 5 s thì không.
  - Mục tiêu ngoài tầm thì trả về `None`.
  - Không có mục tiêu: vẫn bật toggle và buff duy trì, nhưng không bao giờ cast chiêu chủ động hay bộc phát.
  - Không có mục tiêu và mana dưới ngưỡng: không buff.
- Chơi thử mỗi phái với `castall-smoke sects=<phái>`. Kiểm tra không có lỗi cast lặp lại.

# Cẩm nang làm mới VFX cho các môn phái

Rút ra từ hai phái đã làm: Côn Lôn (hệ sét) và Minh Giáo Trận Kỳ (ngũ hành, trận pháp). Đọc file này trước khi làm phái kế tiếp.
Cú pháp `overrides.json` và danh sách preset nằm ở `vfx-custom/README.md`, không chép lại ở đây.

## 1. Gu hình ảnh đã chốt với người dùng

| Nên | Không nên | Bài học đến từ |
|---|---|---|
| Ranh giới và mặt đất bằng vật có khối, ánh sáng thật, chất liệu (nứt, rêu, nước) | Vòng tròn, ấn chú phẳng dán xuống đất | Côn Lôn: "vòng tròn ở dưới lạ vậy, liên quan gì sét đâu" |
| Thanh thoát: một hình chủ đạo rõ, tối đa một hai lớp phụ; chiêu Z chi tiết ở chính vật chủ đạo | Nhiều tia, hạt, vệt nhỏ chồng lên nhau | "nhiều tia nhỏ nhỏ trông hơi rối", "vẫn có vẻ thanh thoát, chứ ko rườm rà" |
| Trận đồ là bản sắc của chiêu (bát quái, thái cực) thì giữ dưới đất, vẽ rõ, nền trong | Thay bằng kiếm, gió hay mực vì luật "không vòng tròn dưới đất" | "bát quái của võ đang cũng mất luôn rồi" |
| Màu theo ngũ hành của chiêu và màu thật của chất liệu: sét là lam trắng | Phủ một màu môn phái lên tất cả; sét tím | Côn Lôn: "màu sét thành tím hết rồi" |
| Va chạm nhẹ: rung camera rất ít, đèn và tia loé dịu | Loé trắng màn hình, rung mạnh | Côn Lôn: "impact hơi mạnh" |
| Giữ model gốc đẹp và có hình cụ thể (3 kiếm quanh người, cờ trận), chỉ thêm lớp quanh nó | Thay bằng hình trừu tượng, đơn giản hơn bản gốc | Côn Lôn: "đơn giản hoá quá mức" |
| Có nguồn gốc hợp lý: sét liên tục thì phải có mây | Hiệu ứng hiện ra từ hư không | Côn Lôn: 5 tia sét liên tiếp |
| Hình rộng đúng bằng vùng sát thương | Hình rộng hơn hay hẹp hơn vùng trúng | Minh Giáo: hình 13 m, sát thương 7,81 m |
| Đánh ai thì đòn hiện tại người đó | Đòn rơi ngẫu nhiên trong vùng (trừ chất liệu lan toả như nước) | Minh Giáo: hình nộm không thấy bị đánh |

`docs/specs/vfx-buff-chu-dong.md` được viết trước khi có một số góp ý này: nó còn dùng sét tím và ấn dưới chân. Khi hai bên khác nhau, hỏi lại người dùng.

- Trận Kim đánh địch chỉ bằng kiếm khí, không cho kiếm thật đâm vào người. Kiếm thật chỉ dùng làm ranh giới trận.

## 2. Quy trình cho một phái

1. **Đọc dữ liệu trước.** Lấy bước VFX, bán kính, số đợt, `delay`, thời gian giữ từ `skills.json` bằng script ngắn. So với JASS: khi port có thể sót hẳn một bước (cờ Mộc, cờ Thổ, đạn Bút Pháp đều từng bị sót).
2. **Chụp bản gốc** mọi chiêu chủ động, rồi lập bảng: giữ, thêm lớp, hay thay. Đây là chỗ chặn việc "đơn giản hoá quá mức".
3. **Tra kho `D:\VFX` (mục 5)** cho từng chiêu, trước khi tự nghĩ hiệu ứng. Ghi rõ trong bảng: dùng lại đoạn nào, hay vì sao không dùng. Bước này đã bị bỏ sót ở Minh Giáo.
4. **Viết kế hoạch ngắn** trong `plans/`: chất liệu của phái, ý tưởng từng chiêu, preset dùng lại, preset mới.
5. **Làm một chiêu mẫu**, gửi ảnh cho người dùng duyệt rồi mới làm phần còn lại. Hỏa làm trước, bốn hệ sau làm nhanh vì khung đã được duyệt.
6. **Tự chấm so với phái đã đạt** sau vòng đầu. Vòng đầu của Kim, Mộc, Thổ chưa ngang Côn Lôn: phải thêm vật liệu có phản chiếu, nhiều lớp và một chi tiết riêng cho mỗi chiêu.
7. **Kiểm tra** theo mục 7, rồi mới báo xong.

## 3. Thế nào là một hiệu ứng "đủ chất"

- **Nhiều lớp:** vật có khối, hạt hoặc tia lửa, khói hoặc bụi, ánh sáng, dấu trên mặt đất. Một lớp đơn lẻ luôn trông rẻ tiền.
- **Có diễn biến:** lấy đà, trúng, dư âm, tan. Khoảnh khắc trúng phải trùng nhịp sát thương của host.
- **Không đều:** mỗi vật lệch cỡ, góc, nhịp, sắc độ theo seed. Đều tăm tắp thì trông như đồ hoạ máy tính.
- **Tính từ thời gian:** mỗi khung vẽ lại từ `t` và seed, không cộng dồn trạng thái, nên tua hay làm chậm vẫn đúng.
- **Bám địa hình:** dùng `Ground()` / `HeightPatch`, không giả định đất phẳng.

## 4. Khối dựng sẵn và nơi thích hợp

| Cần | Dùng | Đã dùng ở |
|---|---|---|
| Sét, cầu điện, mây giông | `LightningImpactPreset`, `ChargeOrbPreset`, `StormCloud` | Côn Lôn |
| Lửa, khói, bụi | `ElementShaders.Flame`, `Smoke` | trận Hỏa, S |
| Nước, bọt, giọt | `Water`, `Splash`, lưới `Drop` | trận Thủy |
| Đất nứt, rêu | `Ground` qua `AddGround` | trận Thổ, Mộc |
| Kiếm khí, chém | `Slash` + lưới `Crescent` | trận Kim |
| Nét mực, bút | `Ink` + lưới `Stroke` | Bút Pháp, F |
| Kiếm, gai đá, đá, dây leo, rễ, lá, xích | `ElementMeshes` + `SolidLook` | trận kỳ, G |
| Tụ khí khi gồng | `ElementGatherPreset` (5 hệ) | Q W E R T |
| Trận/vùng nhiều đợt | kế thừa `FormationPreset` | trận kỳ |
| Côn trùng, tơ, kén, bọt độc, sương thấp | kế thừa `GuPreset` (`Insects`, `Silk`, `Cocoons`, `Bubbles`, `Mist`) | Ngũ Độc Cổ Sư |
| Buff, debuff bám trên người | kế thừa `BodyPreset` + mục `buffs` trong `overrides.json` | Ngũ Độc Cổ Sư |
| Xác, khói đen, lửa hồn, bùa, nứt đất rỉ máu | `CorpseKit`, `CorpseShaders` | Ngũ Độc Tà Hiệp |
| Đòn đánh của thú triệu hồi | kế thừa `PetStrikePreset` + mục `events` (`<mã thú>:attack`) | 19 Cương Thi, Oán Hồn, Quỷ Vương |
| Buff trên thú triệu hồi | mục `buffs` với `wearer: "pet"` | Tà Hiệp D, S, F |
| Đòn thường của boss dùng hình đòn thú | thêm `<mã boss>:attack` vào `events`; hình tự gom quanh người trúng (`Focused`) | 18 boss phong ấn được |
| Kiếm thật bay, kiếm rơi cắm đất, kiếm khí bung | `RealSwordPreset`, `SwordBurstPreset` (`flying_sword`, `falling_sword`, `sword_burst_*`, `sword_contact`) | Cửu Tuyệt Kiếm Ma, Hạo Hãn Kiếm Tôn |
| Vật lấy thẳng lưới và da từ model gốc (giáo, đao, sói, rồng, mõ, đá rêu) | `RelicMeshes.Batch`, `GuPreset.Relics` | `BossWeaponPresets`, `BossCreaturePresets`, `BossElementPresets` |
| Vật bay tự đo quãng đường, tự tan ở đích | `TravelPreset` | sói, dơi, lốc, đá lửa, vành lửa |
| Thái Cực, bát quái, mực loang; chữ Vạn, chuông vàng, trận Phật môn | `TaiChi`, `Dharma` | `BossSigilPresets`, `BossBuddhistPresets` |
| Vầng hào quang tròn liền khối sau tượng | `Nimbus`, `DharmaPreset.Halos` | Dịch Cân Kinh, Tẩy Tủy Kinh, Như Lai Thần Chưởng, Vạn Tướng Thần Công |
| Trận bát quái dưới chân (bám đất, sáng theo nhịp, quẻ bung ra khi nổ) | `BaguaPreset` | Bát Quái Kiếm Khí, Thái Cực Thần Công, Thượng Thanh Vô Cực Công |
| Vệt chém, vuốt, luồng dịch bám quỹ đạo vũ khí | `SlashTrail` + `SlashLook` (bản rộng luôn xoay về máy quay) | Kiếm Vương, Hoàng Hổ Vương, Quỷ Vương |
| Đòn tại chỗ, đòn bay, hình quanh người của chiêu thường | `StrikeSpec`, `BoltSpec`, `WardSpec` (`SchoolStrikePreset`, `SchoolBoltPreset`, `SchoolWardPreset`) + màu phái `SectTone` + vật `Motif` | 13 nhánh phái, `NativeVfxPresets.Sects*.cs` |
| Tia, nứt, đá văng, khói cuộn, lửa thành lớp gọi một dòng | `GuPreset.Layers.cs` (`Beams`, `Radiate`, `Cracks`, `Debris`, `Billow`…) | chiêu thường và chiêu Z |
| Sinh vật gốc còn nguyên hoạt hoạ, thay chất liệu | `RelicPuppet`; rồng dài uốn theo đường: `DragonBody` | chiêu Z, Bôn Lang Thương |
| Bẫy đặt đất, sập thì nổ | `GroundTrapPreset` (gắn theo tên model bẫy trong mục `models`) | Đường Môn |
| Dáng xác sống, xác mục dần | `UndeadLook`, `UndeadLookPreset` | Cương Thi |

Preset đặt tên theo hình ảnh, không theo tên chiêu; `overrides.json` quyết định chiêu nào dùng preset nào.

## 5. Kho tham khảo `D:\VFX` (Eteru-ThreeJS-VFX, Apache-2.0)

Côn Lôn chuyển thẳng kỹ thuật từ đây: đường sét, tia lửa văng, sóng, mây giông, dãy ngẫu nhiên theo seed. Minh Giáo vòng đầu quên tra kho; sau đó đã chuyển cột lửa nhiều vỏ, vương miện nước, hố đất và kiếm khí sang `ElementVolumeShaders`, `ElementMeshes` (`Tube`, `Crater`, `Crescent`), dùng lại được cho phái khác.

Các đoạn nên xem trước cho từng chất liệu (chọn theo tên và mô tả trong catalog; chỉ đọc kỹ phần đầu của các file có dấu *):

| Chất liệu | File trong `D:\VFX\src` | Hợp với |
|---|---|---|
| Cột lửa xoáy, nhiều vỏ | `blocks/duel/infernoPlume.js`*, `blocks/duel/twinVortex.js` | Hỏa của Minh Giáo, Cái Bang, Dương Gia |
| Cầu lửa, nổ | `combat/flight.js`, `combat/explosion.js` | Cái Bang, Thúy Yên |
| Vương miện nước, rắn nước, sóng dựng | `blocks/elements/waterSplash.js`*, `blocks/duel/waterSerpent.js`, `blocks/tidalCrest.js` | trận Thủy, Nga My, Thúy Yên |
| Băng | `blocks/elements/iceRibbons.js` | Nga My |
| Hố đất, mảnh vỡ, nứt, rãnh cày | `combat/crater.js`, `combat/furrows.js`, `blocks/ground/fractureDebris.js`, `blocks/ground/groundCrack.js` | trận Thổ, Thiếu Lâm, Võ Đang |
| Kiếm khí, vệt chém, kiếm bay | `blocks/combat/crescentWave.js`*, `blocks/combat/ribbonSlash.js`, `combat/bladeFlight.js` | trận Kim, Võ Đang, Nga My, Dương Gia |
| Mưa đạn, tên | `blocks/barrage.js`, `combat/archery.js` | Đường Môn |
| Sương cuộn có va chạm | `combat/mist.js`, `combat/mistForces.js` | Ngũ Độc |
| Khiên, vòm | `combat/groupWard.js`, `blocks/barriers/waterBarrier.js`* | chiêu hộ thể của Thiếu Lâm, Võ Đang |

Cách dùng: chuyển công thức hình và nhịp sang shader Godot, không chép nguyên. Chép thẳng thông số thì chưa đẹp: lửa thành khối đặc, nước nhọn như băng, hố đất bị nền che thành cái vòng. Phải chụp và chỉnh lại cho góc nhìn từ trên xuống, nền sáng. Lọc theo mục 1 trước: nhiều hiệu ứng ở đó có vòng phẳng, sét tím (`lunar`) và va chạm rất mạnh. Hiệu ứng khối dày (`volume`, `mist`) phải đo FPS ở mức Thấp. Giữ ghi nguồn và giấy phép trong chú thích code.
## 6. Lỗi đã gặp và cách tránh

- **Cỡ hình:** VFX ngoài và preset luôn dựng theo mét thật, scale của bước gốc bị bỏ qua. Để `scale` 1 và truyền bán kính thật (đơn vị JASS chia 64). Đặt cọc ngay trong và ngay ngoài mép rồi chụp để kiểm tra. Cảnh báo lệch cỡ hiện chỉ có ở `FormationPreset`.
- **Sát thương xét theo tâm đối tượng**, không tính thân. Mép ngoài của hàng rào phải bằng đúng bán kính.
- **Hình sống lâu hơn sát thương:** vùng bị huỷ thì host phát `zoneend`. Chiêu vùng nhiều đợt không có `zoneGroup` cũng được theo dõi: `Strike` báo từng nạn nhân, người tung chết thì hình tắt.
- **Đợt đầu có `delay`:** đừng vẽ đòn lúc t = 0 nếu sát thương tới sau 1 s. Đợt cuối rơi đúng lúc hết `hold`, nên hình phải tắt sau đó chứ không trước.
- **Điểm đen, NaN:** kẹp UV trong [0, 1] trước khi dùng `pow` hay `sqrt`.
- **Khói bị cắt thẳng ở mặt đất:** dùng làm mờ theo chiều sâu.
- **Quả cầu loé to một khung:** tạo ở trạng thái ẩn, chỉ hiện sau `Tick` đầu.
- **Chất liệu bị nhìn nhầm:** nứt đất quá sáng thành dung nham, tia nước quá đặc thành băng. Giảm sáng, chỉ rực theo nhịp.
- **Hiệu ứng tàn bị bẹp:** thu cả bề rộng cùng chiều cao.
- **Đòn trông nhỏ so với con thú:** thú và boss phong ấn hiện đúng cỡ của map, không kẹp trần (`ActorVisualSize.PetHeight`, `SealBossHeight`), có con cao trên 6 m. Phóng nét đòn theo `Bulk`; bề rộng vùng vẫn lấy theo `Radius`.
- **Chạy từ mã nguồn thì không có tiếng:** cố ý, vì `AudioManager` tự tắt tiếng khi chạy bằng bản Godot editor. Ctrl+S để bật cho lần chạy đó. Bản đóng gói vẫn có tiếng.
- **Hình bám trên người bị chìm hoặc lơ lửng:** khung bao lưới cao hơn người thật (3,0 m so với 2,3 m). `BodyPreset.Fit` đo theo xương đầu, sau khi hoạt hoạ đứng đã chạy. Quái gù (`Stooped`) thì đặt vật lên trên lưng, không đặt sau lưng.
- **Sợi quấn thành khung thẳng:** chia cung thành đoạn ngắn (`BodyPreset.Wrap`), cho mỗi vòng nghiêng khác nhau.
- **Côn trùng thành đốm neon:** vỏ gần đen, viền sáng rất nhẹ, màu độc chỉ ở khớp và giọt.
- **Vẽ vật thật thay vì hiệu ứng:** ở Nga My, dây tơ mảnh và cây đàn nước lớn bị chê xấu, không liên quan. Vẽ thứ chiêu gây ra (sóng âm, kiếm khí, gió, sương), không vẽ nhạc cụ hay sợi dây.
- **Mọi chiêu ra cùng một kiểu cung khí:** kiếm khí chỉ hợp vài chiêu. Chọn cách riêng cho từng chiêu (vòm âm, bầy cánh, bão hoa, gợn nước) rồi đặt ảnh cả phái cạnh nhau để so.
- **Thu bán kính thì mọi thứ thấp theo:** chỉnh lại chiều cao riêng, không phóng cả preset.
- **Đòn có hình riêng vẫn bị loá trắng:** khống chế đi kèm đòn bật thêm vòng và tia dùng chung. Gọi `BuffFeedback.HoldBursts` khi đòn đã có hình, vẫn giữ hào quang và tên trạng thái.
- **Chiêu tác động lên thú mà không thấy gì:** hình phải nằm trên thú, không phải dưới chân người tung.
- **Làm mới mà mất phong cách gốc:** hình gốc có vật cụ thể (kiếm, giáo, rồng, hoa sen…) thì bản mới phải giữ đúng vật, màu và cách chuyển động đó, không thay bằng vòng nổ hay lưỡi khí chung. Trước khi chọn preset, xem hình gốc bằng `mob-cast=<mã>.<chiêu> vfx-orig`, hoặc đặt gốc cạnh preset bằng `compare=<tệp> out=<thư mục>` của `VfxLab`.
- **Rườm rà do cộng lớp:** mỗi lớp nhìn riêng thì đẹp, cộng lại thành rối. Khi soát, che từng lớp: bỏ đi mà chiêu vẫn đọc được thì bỏ hẳn.
- **Giảm số lượng hạt là không đủ, phải thay bằng hình liền:** bớt từ 60 xuống 10 hạt thì mắt vẫn thấy vụn. Khung của môn phái đặt `GuPreset.Fleck = 0`: không hạt sáng, tia toả, đá văng, đốm khói. Hào quang là một đĩa liền (`Nimbus`), không phải nhiều nan rời. Nền mép vùng là cung khí hoặc vòm, không phải vệt dựng đứng.
- **Vật thật hiện và tắt bằng độ trong, không tan bằng nhiễu:** kiểu tan `discard` theo nhiễu làm tượng và bàn tay rách thành mảnh. Dùng `Fade` ở `RelicMeshes.Batch` và `PuppetLook`.
- **Cánh hoa, lông, lá:** ít mà to, đọc ra từng cánh.
- **Khói lộ cạnh vuông:** nhiễu thấp đẩy khói chạm mép tấm. Shader nào méo bán kính bằng nhiễu thì phải nhân thêm mặt nạ theo bán kính thật.
- **Lưới của Godot (`CylinderMesh`, `SphereMesh`) phình to lúc mọc dần:** shader đặc mọc theo UV riêng của lưới tự dựng. Với lưới Godot thì để `shown` = 1 và tự thu mảnh thân.
- **`AddLight` trả về null ở mức Thấp:** gọi thẳng `.LightEnergy` thì cả hình không hiện. Luôn chụp thêm một lượt `quality=Low`.
- **Hình gắn ở ngực hay đầu bị lơ lửng:** dùng `CarriedAt()` để biết độ cao điểm gắn rồi hạ vật xuống chân.
- **Buff còn hình gốc sau khi đã thay bước hình:** người mang giữ `buffModel` suốt thời gian buff, phải thêm mục `buffs` riêng với bản dịu hơn (`Calm`).
- **Host phóng 50 kiếm mà chỉ thấy một:** đạn nhiều đợt phải dùng bước `launch` (một bước cho mỗi `effectIndex`) hoặc `sweep` có `repeat` bằng số đợt.

## 7. Kiểm tra trước khi báo xong

```powershell
dotnet build game/VLKT.csproj -v q
```

```powershell
tools/vfx-lab-sheet.ps1 -Hero minh_giao:tran_binh -Sheet thu1 -Shots 'q1|Q|2.84','r1|R|2.95'
```

- Chụp ít nhất ba thời điểm: đang lấy đà, đúng lúc trúng, lúc tan. Một ảnh dễ bỏ sót lỗi một khung.
- Trong game: Godot với `castall-smoke sects=<phái>`. Số `hits` phải bằng số đợt nhân số hình nộm trong vùng.
- FPS: phòng thử với `bench=<các phím> quality=High` rồi `Low` (hoặc `bench=none bench-presets=<tên>*<số lượt mỗi giây>,…` để đo theo tên hình), chạy riêng, không chạy cùng việc khác. Mốc tham chiếu trên RTX 3060, 5 trận cùng lúc: 338 FPS mức Cao, 519 FPS mức Thấp. Ngũ Độc E + Z và 10 nạn nhân mang 6 debuff: 254 và 278.
- Mức Thấp không có đèn động (`MaxLights` 0) và chỉ còn 35 % hạt: hình vẫn phải đọc được. Vật làm ranh giới cần số lượng tối thiểu.
- Chiêu cần thú hoặc xác: `castall-smoke` tự dựng sẵn. Phòng thử có `pets=<mã thú>`, `corpse=<mã>`, `cast=<phím>`, `attack=<giây>`; thêm `measure quality=High` để đo FPS.
- Hai máy: chạy một Godot với `castall-smoke sects=<phái> startat=24`, 7 giây sau chạy cái thứ hai với `join-smoke watch secs=75`; máy khách in từng hình đã thấy và người mang nó.
- Đổi luật trong Core thì phải có test số chính xác và chạy toàn bộ test Core.
- Phòng thử không có host: nó giả nạn nhân nên không chứng minh được sát thương. Phải thử thêm trong game.

- Phòng thử dùng CombatWorld để dựng cả loạt đạn `launch` ở cấp 1, ghi số đạn vào log `[VFX-LAUNCH]`. Chế độ so sánh dùng chung hướng, vị trí và nhịp phóng cho hai bên. [Ảnh năm lượt thử](../../plans/reports/vfx-mon-phai/loat-dan.jpg).

## 8. Tình trạng các phái

Mọi chiêu chủ động của 10 phái đã có hình mới (25/12/2026). Đợt cuối gồm Cái Bang, Dương Gia, Võ Đang, Thiếu Lâm, Nga My Phật Gia, Thúy Yên, Đường Môn: xem [báo cáo và ảnh gốc | mới](../../plans/reports/vfx-mon-phai/bao-cao-261225-lam-moi-chieu-cac-phai.md). Côn Lôn và Minh Giáo Trận Binh cố ý giữ vài model gốc (kiếm quanh người, cờ trận).
## 9. Việc còn ngỏ

- Đã thử nhận đòn và hình qua localhost, gồm một đoạn Nga My Tục Gia. Chưa thử lái Bích Nguyệt từ máy khách trên mạng thật. Chưa thử địa hình dốc thật và máy yếu hơn RTX 3060.
- Côn Lôn làm trước khi chốt nguyên tắc "hình bằng vùng sát thương". Các bước gốc của Côn Lôn đều scale 1 nên không dính lỗi phóng to, nhưng chưa đo từng chiêu. Bạo Lôi Phù (D) đã đối chiếu: `lineWidth` 5,625 m là bề rộng luồng, quả cầu trúng trong bán kính 2,81 m, sóng nova vẽ 3 m, nên không lệch.

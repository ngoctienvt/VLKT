---
title: "Port kỹ năng nhân vật và boss VLKT v2.396"
status: in-progress
priority: P1
---
# Đối chiếu toàn bộ kỹ năng VLKT v2.396

Theo [spec](../../docs/specs/nguyen-tac-port-ky-nang-tu-map-goc.md) và [kế hoạch VFX](../261217-1534-vfx-combat-rework/plan.md). Mô tả xác định phạm vi, JASS xác định số và trình tự. Không tự cân bằng. Giữ các quyết định gameplay trong spec.

## Mốc kiểm kê 19/12/2026
[Nhân vật](hero-baseline.csv): 274 ID đang sinh, 10 phái, 19 file nhánh. Chưa phải danh sách chuẩn từ map. [Boss](boss-baseline.csv): giữ cả 575 dòng gán của 162 unit; cột cuối chỉ cho biết ô có dữ liệu, không chứng minh đúng hàm.

|Ô boss/quái|Dòng gán|Cặp unitId + slot|Có dữ liệu|Thiếu|
|---|---:|---:|---:|---:|
|instant|183|139|90|49|
|line|163|133|91|42|
|point|136|136|100|36|
|attack|93|93|93|0|
|Tổng|575|501|374|129|

[Kiểm kê lại](thieu-am-audit.log): 74 lời gọi bổ sung thuộc 13 ô đa hướng (44 instant, 30 line). Giữ thứ tự và đối số trong [audit](assignment-audit.json); chưa xác minh thực thi từng hướng. 159 dòng thiếu thuộc 157 ô. Ngoài bảng: 12 ô ngoài inventory, 3 dòng inline cần kiểm. 9 hàm còn nghi vấn khớp sau chuẩn hóa nhãn rawcode, định dạng số và màu chữ; chưa kết luận về hàm con hay tài nguyên. Còn 26/281 model chưa xác định.

`zi8` (decoded.j:49716–49779, 123680, 123985): n04J ×16, n0E2 ×20; 12 hướng cách 30°, lệch tâm 100, cao 100, PossessionMissile. 200 bước × 0,03125 s = 6,25 s; cộng góc ngẫu nhiên ±45° trước mỗi bước 10, xét bán kính 100 sau bước, danh sách trúng riêng từng đạn, VrK rồi zz5(100,1). Đã port Core và đường bay VFX dùng seed host (protocol 6). [Test](zi8-full.log) 1214/1214, [build](zi8-build.log) sạch. Đã kiểm DTO và vị trí bước đầu, vòng đời và chống trùng; chưa xác minh RNG gốc, hướng khi không nhìn mục tiêu, model PossessionMissile, VfxLab và hai máy.

`zm3` (TLTT 02 và n04T/n0C7/n0BX.attack): mRz8 nhả mỗi 10 tick, dgs2b quét 40 × 20 wc3, r100. FE boss 0,255 thay sát thương trước proc; host gửi số đợt cho VFX (protocol 7). [4 ca](zm3-focused.log) kiểm đợt đơn/đôi, trúng tại tick 50/60 ở 14m. [Core](zm3-full.log) 1218/1218, [build](zm3-build.log) sạch. Chưa nghiệm thu DTd tay phải, hình thực tế, animation và mạng hai máy.

`zm2` (NMK 02 và n05S/n0C9/n0EZ.attack): rZf4 phóng tick 7/14, wC5a quét 22 × 40 wc3 r100; không W9 thì zmL nổ tại nạn nhân r140, hết tầm không nổ. Đã sửa VFX nhận tâm từ host theo cast/wave. [Test](zm2-focused.log) 5 ca, [Core](zm2-final-core.log) 1223/1223 và [build](zm2-final-build.log) sạch sau sửa pulse → wave. Còn kiểm W9, Nx30, uO, BRW7, cộng dồn zmz, hình và mạng thực tế.

`zdE` (CBB 03, n02M/n0AY): 3 đợt tại tâm ban đầu mỗi 6 tick, r150, proc từng đợt. `zHa` (n0DW/n0E6): 4 lần bám mục tiêu mỗi 0,2s, ngắt khi chết. [Test](attack-timers-focused.log), [Core](attack-timers-full.log) 1228/1228, [build](attack-timers-build.log) sạch. [Smoke](attack-timers-castall.log) 210/212: duong_gia_ck_06 và thieu_lam_08 có hit nhưng dmg=0, chưa rõ nguyên nhân, RID leak khi thoát. Còn kiểm animation tốc độ 2,5, hiệu ứng, mạng. Đã thêm CAST_ZERO ghi né cho lần chạy sau.

`zHt` n08F và `zgb` n0C4: [test](attack-chain-focused2.log), [Core](attack-chain-full.log) 1230/1230, [build](attack-chain-build.log) sạch. zHt-nova.json phân biệt zHT trên Windows; đã dựng lại zHT từ đầu ra trước lô sau va chạm tên, so 345 ô cũ khớp bằng deepStrictEqual ngay khi sinh lại. Lần so thứ hai thiếu bản tạm, hash đầu ra ổn định. Còn kiểm uW, hiệu ứng phụ, thứ tự khống chế, wg, tốc độ animation và mạng. 93/93 chỉ là độ phủ dữ liệu attack.

`zgS` (n081/n0DO/n0E3): 15 đợt cách 0,2s, 6 viên/đợt, 42 bước × 30 wc3, góc do host gửi. `zLT` (n074/n0DS/n0FB): 3 tia cách 0,3s, lấy hướng đợt trước và vị trí lúc phóng, xét 300/500/700 wc3, phong bế, trừ 10% HP còn lại sau đòn trúng và 3 nhịp bám đích. [Test tia](beam-focused.log), [Core](beam-core.log) 1239/1239, [build](beam-build.log) sạch. So snapshot khớp ngoài 6 ô mới (ô trống là null). Còn kiểm thời điểm chết, né, animation, VfxLab và đồng bộ vị trí/hướng hai máy.

Hình nộm tĩnh không né theo yêu cầu. [Smoke](no-dodge-smoke.log) 212/212 với cấu hình tạm không né, còn cảnh báo giải phóng đối tượng; sau chuyển sang luật chung đã kiểm DummyDodgeTests, cần chạy lại smoke bản cuối.

`vo_dang_tg_09` và `n030.instant`: aixo/znp → zBh → qZtc. Vùng r150 sau 10 × 0,03125s, bù ngoại phòng tối đa ×3 theo zqH. Võ Đang đặt tâm trước 150; boss chốt từng vị trí trong 1000 và choáng 2s. [Dữ liệu](thieu-am-gen.log) chỉ đổi hai ID, [Core](thieu-am-core.log) 1242/1242 gồm biên, vùng chồng và giáp, [build](thieu-am-build.log) sạch. Chưa chốt W9/uO, Ei04, hướng khi không chỉ điểm, thứ tự tê liệt, animation, VFX và mạng.

`zFf` (n02K/n0C7): batch theo handler JASS — vùng di chuyển 30 wc3 mỗi 0,03125s, bắt đầu trước boss 100 wc3, dài 900 wc3, bán kính 200 wc3, mỗi địch một lần, choáng 0,5s, proc ×1,5. [Batch report](missing-handler-batch.log), [test](batch-zff-focused3.log), [Core](batch-zff-core.log) 1244/1244, [build](batch-zff-build2.log) sạch. Generator lặp ổn định và audit chỉ đổi hai ô. Còn nghiệm thu animation/VFX/mạng.

`z2N` (n06W/n0DR.point): J4 tại điểm chọn, sau 1,5s đánh vật lý r250, choáng 5s và thọ thương 2s, thêm 5 lần FE cách 0,5s theo từng nạn nhân còn sống. [Test](batch-z2n-focused.log), [Core](batch-z2n-core.log) 1246/1246, [build](batch-z2n-build.log), [audit](batch-z2n-audit.log), [hash lặp](batch-z2n-repeat.log). Chỉ hai ô point thay đổi. Còn 155 ô thiếu (157 dòng gán); chưa nghiệm thu hình ảnh và mạng.

`z2S` (n04W/n0BP.instant) và `z27` (n0BP.line) dùng z2D → dY9le: 20 đợt × 4 hướng mỗi 0,3s hoặc quạt 8 tia. Mỗi viên 71 bước × 18, r100, làm chậm 4s. Core bù nhịp khi khung hình dài và báo tâm đạn theo vị trí quét. [Phạm vi](batch-frost-scope.log), [test góc qua DTO và tick](batch-frost-focused3.log), [Core](batch-frost-core.log) 1249/1249, [build](batch-frost-build.log), [lặp](batch-frost-repeat.log), [audit](batch-frost-audit.log). Còn 152 ô thiếu (154 dòng). Chưa xác nhận hình ảnh và hai client thực tế.

`zcq` (TLTT 12, n033/n06H/n0C7.point): bổ sung n06H ×16 và n0C7 ×24, đồng bộ trễ 10/32s, r300 và hiệu ứng trúng ở ngực. [Phạm vi boss](batch-zcq-scope2.log), [test](batch-zcq-focused.log), [Core](batch-zcq-core.log) 1251/1251, [build](batch-zcq-build.log), [lặp](batch-zcq-repeat.log), [audit](batch-zcq-audit.log). [Báo cáo handler](batch-zcq-handlers.log) phân biệt 150 ô thiếu với 152 lời gọi. Còn kiểm hình, mạng và nhánh kinh mạch Nx 30 của phái.

`z2w` (n06W/n0DN.line): 15 viên cách 0,1s, mỗi lần host chốt vị trí và hướng ±10°. Bắt đầu trước 100, quét r100, nổ r150 khi chạm hoặc hết 33 bước × 30, choáng 2s. [Phạm vi](batch-z2w-scope.log), [test Core/DTO/VFX](batch-z2w-focused2.log), [Core](batch-z2w-core2.log), [build](batch-z2w-build.log), [lặp](batch-z2w-repeat.log), [audit](batch-z2w-audit.log). Còn 148 ô thiếu (150 lời gọi). Chưa nghiệm thu VfxLab và đồng bộ hai máy.

`zBB` (vo_dang_03, n06I/n06J.point): wUvhq quét ngang từ +300 đến −300, 7 tâm cách 100 WC3, r120 mỗi 4/32s. Boss luôn áp dụng zzT 100/4, nhân vật cần phụ hiệu. [Phạm vi](batch-zbb-scope.log), [test cấp 1/5/10 và hai boss](batch-zbb-focused.log), [Core](batch-zbb-core.log), [build](batch-zbb-build.log), [lặp](batch-zbb-repeat.log), [audit](batch-zbb-audit.log). Còn 146 ô thiếu (148 lời gọi). Chưa chốt mở rộng bán kính uO/qo, hoạt ảnh, VfxLab và mạng thực tế.

`zFv` (minh_giao_07, n0F2/n0FH.instant): 5 đợt cách 4/32s, r280 tại tâm ban đầu, FE ×20 cho boss, hiệu ứng Dr1 gắn ngực. [Phạm vi](batch-zfv-scope.log), [test](batch-zfv-focused.log), [Core](batch-zfv-core.log), [build](batch-zfv-build.log), [lặp](batch-zfv-repeat.log), [audit](batch-zfv-audit.log). Chưa chốt miễn đẩy TAUREN, tốc độ hoạt ảnh boss, VfxLab và hai client.

`ziA` (n07X/n0E3.line): 8 viên ±8/24/40/56°, 166 bước × 12 WC3. Va chạm r90, nổ tại đầu đạn r200, choáng 2s; trượt hết tầm không nổ. [Phạm vi](batch-zia-scope.log), [test va chạm](batch-zia-focused.log), [Core](batch-zia-core.log), [build](batch-zia-build.log), [lặp](batch-zia-repeat.log), [audit](batch-zia-audit.log). Còn 142 ô thiếu (144 dòng gán), chưa nghiệm thu VfxLab và mạng.

`zHz` (n04U/n0DG.instant): hai đợt cách 0,5s, mỗi đợt 9 hướng, lệch lần lượt 30° và 15°. Mỗi chiều 30 bước × 32 WC3; lượt đi r150 phong bế 1,5s, lượt về r160 thọ thương 3,5s. [Phạm vi](batch-zhz-scope.log), [test hai chiều và góc DTO](batch-zhz-focused.log), [Core](batch-zhz-core.log), [build](batch-zhz-build.log), [lặp](batch-zhz-repeat.log), [audit](batch-zhz-audit.log). Còn 140 ô thiếu (142 dòng gán), chưa nghiệm thu VfxLab và mạng.

## Thứ tự và điều kiện đóng
1. [Chốt nguồn và phạm vi](phase-01-evidence.md) trước khi đổi hành vi.
2. [Lõi, nhân vật và boss](phase-02-combat.md): làm theo lô nhỏ; chốt luật chung trước nhánh và bản boss dùng lại chiêu phái.
3. [Animation, VFX và nghiệm thu](phase-03-validation.md): chạy cho từng lô ngay từ đầu, sau đó chạy toàn bộ.

Mỗi ID và biến thể phải có nguồn, kết quả kiểm cơ chế, hình ảnh và mạng tương ứng. Không áp dụng phải có lý do. Còn thiếu, lệch hoặc chưa xác định thì chưa chốt toàn hệ thống. Lưu log và báo cáo theo lô tại đây; giữ log cũ làm đối chứng, không thay thế kiểm thử mới.

## Batch 20/12/2026 — ziQ, zij, zLP

- `ziQ` (n03S/n071.line): 5 đợt cách 0,3s, mỗi đợt 5 tia lấy lại facing hiện tại với góc 0/+15/+30/-15/-30; mỗi tia bắt đầu trước 30 WC3, đi 26 bước × 30 WC3, quét r100, mỗi mục tiêu một lần và Trói chân 1s.
- `zij` (n0C6.line): cùng đường bay nhưng 7 tia, thêm -45° hai lần như JASS.
- Đã thêm `LiveFacingVolley`, host launch DTO/VFX và model `NDTH_vandocdao2.mdl` + hit `DMB_targeteffect4.mdl`; [test](livefan-green.log), [loader](ziq-loader.log), [audit](ziq-audit.log).
- `zLP` (n05X/n0FF.point): đúng công thức 21 + 12×Fg với override theo tham số JASS (n05X = 33, n0FF = 45) điểm rơi ngẫu nhiên trong ô vuông ±220 WC3, mỗi 0,12s; mỗi điểm chờ 10 tick rồi nổ r160, choáng 1s; [build/test](zlp-build-test.log).
- Chưa nghiệm thu VfxLab/hai client và chưa chốt Fg runtime của zLP.


## Batch tiếp — zLZ (20/12/2026)

- `zLZ` (n04P/n0DF.instant): 20 đợt cách 0,3s; mỗi đợt tạo 3 đạn, mỗi đạn chọn độc lập một góc trong các cung `0..120`, `120..240`, `240..360`; tốc độ 10 WC3/tick, sống 1500 WC3, quét r100, mỗi mục tiêu một lần.
- Đã thêm `LiveFacingAbsolute` và random rotation độc lập cho từng nhánh; host phát launch DTO và VFX `AvengerMissile.mdl`; trúng gây Slow 2s với -90% tốc chạy/-75% tốc đánh.
- [Test](zlz-focused.log), [Core](zlz-full-core.log), [loader](zlz-loader.log), [audit](zlz-audit.log).
- Chưa nghiệm thu VfxLab/hai client.

## Batch tiếp — zlr (20/12/2026)

- `zlr` (n04Q/n0BX.instant): 3 đợt cách 1s, mỗi đợt 9 đạn theo facing `-40..+40` mỗi 10°; đạn bắt đầu trước 50 WC3, đi 40 bước × 15 WC3 (tổng 600 WC3), quét r100, mỗi mục tiêu một lần.
- Trúng gây Slow 2,5s (-90% tốc chạy, -75% tốc đánh), VFX `LordofFlameMissile.mdl`, launch host-authoritative.
- [Test](zlr-focused.log), [Core](zlr-full-core.log), [loader](zlr-loader.log), [audit](zlr-audit.log).
- Audit sau batch: **370/501 generated**, còn **133 missing**, **3 inline-review**; chưa nghiệm thu VfxLab/hai client.

## Batch tiếp — zLQ (20/12/2026)

- `zLQ` (n074/n0DS.instant): 12 đạn đồng thời theo góc tuyệt đối `0,30,...,330`; bắt đầu trước 100 WC3, đi 1200 WC3 với tốc độ 100 WC3/tick, quét r150, Root 2s.
- Đã dùng `LiveFacingAbsolute` để không cộng facing caster sai như các fan tương đối; VFX `EFF_impale.mdx` theo vệt đạn.
- [Test](zlq-focused.log), [Core](zlq-full-core.log), [loader](zlq-loader.log), [audit](zlq-audit.log).
- Audit sau batch: **372/501 generated**, còn **131 missing**, **3 inline-review**; chưa nghiệm thu VfxLab/hai client.

## Batch tiếp — zi9 (20/12/2026)

- `zi9` (n0E9.instant, n039.line): 3 đợt cách 1s, mỗi đợt 9 đạn theo facing `0/±15/±30/±45/±60`; bắt đầu trước 100 WC3, mỗi tick đi 15 WC3 và đổi hướng ngẫu nhiên ±45°, 100 tick, quét r100, mỗi mục tiêu một lần.
- Đã nối wandering missile với seed host cho từng đạn; Slow 2,5s (-90% tốc chạy, -75% tốc đánh), VFX `RedDragonMissile.mdl`.
- [Test](zi9-focused.log), [Core](zi9-full-core.log), [loader](zi9-loader.log), [audit](zi9-audit.log).
- Audit sau batch: **374/501 generated**, còn **129 missing**, **3 inline-review**; chưa nghiệm thu VfxLab/hai client.

## Batch tiếp — zlM (20/12/2026)

- `zlM` (`n04A/n0B7.point`): 5 nhịp cách 1s, bắt đầu sau 1s, vùng r600 WC3; mỗi nhịp FE nội công và Slow 100% trong 0,5s (-90% tốc chạy, -75% tốc đánh).
- Đã thêm function guarded `zlM`, hai override, VFX `DoomDeath.mdl` lặp 5 lần và regression test cho cả hai unit.
- Loader **5/5**, test zlM **2/2**; audit sau batch: **376/501 generated**, còn **127 missing**, **3 inline-review**.

## Batch tiếp — zm5, zHI (20/12/2026)

- `zm5` (`n02M/n04G.point`): vùng r450 WC3, FE nội công bù ngoại phòng tối đa ×3, có knockback 300 WC3/0,5s; nhánh cao cấp zLD 20+5×rl%/3s và proc Du Long ×1,7.
- `zHI` (`n06U.instant`): 8 đạn lệch facing mỗi 45°, bay 1000 WC3 với 25 WC3/tick, quét r120, mỗi mục tiêu một lần; trừ 10% HP trước sát thương và Phong bế 1s.
- Đã thêm function guarded, override, VFX `CBB_slam.mdl` / `EFF_pttx446.mdl` và regression tests.
- Loader **5/5**, test zm5 **2/2**, test zHI **1/1**; audit: **379/501 generated**, còn **124 missing**, **3 inline-review**.

## Batch source-backed correction — zLI, zL4, zHf, zn4 (20/12/2026)

- `zLI` (`n05X.instant`): 50 physical missiles every 0.1s; JASS discrete origin `caster - 300` plus `(-100 + mZ*200)` with `mZ=-4..4`, `mH=-1..1`; 1200 WC3, +30 WC3/tick, r100, per-missile hit group, `zzT` Slow 100%/1s.
- `zL4` (`n0FF.instant`): 50 waves every 0.08s; two independent absolute random branches 10..170° and 190..350°, spawn 1000 WC3 away and fly inward; generic Core branch rule records chosen angles.
- `zLI` (`n0FF.line`), `zHf` (`n08B/n0DZ.instant`) and `zn4` (`n07Q/n0F3.instant`) assigned through guarded overrides. `zHf`: r300/1s + r750/0.5s, `zzs` Confuse 12%/2s. `zn4`: r600/1s + r1000/0.5s, `zzh` Wounded 100%/3s. Ring VFX uses exact models and 5°/tick rotation.
- Validation: loader 5/5, focused handler tests 9/9, full Core 1288/1288, generators clean, audit 394/501 generated, 109 missing, 3 inline-review, `git diff --check` clean.
- Not complete: VfxLab and real host/client verification remain; next missing queue starts `n02M.line -> zgj`.

## Recheck callback parity
- Verify timers, launch, single-target follow-up, ring geometry before accepting new cells. Runtime checks pending.
 - n05S.line zgy: wZ5p per-projectile group tested at ticks 1 and 40; 1292 Core passed, Godot build clean. Piercing launch visuals no longer stop at first hit. VfxLab and real host/peer remain unverified.
- n04A.instant zlP: iok5s locks 18 warnings around live caster, smsf roots before damage 0.5s later. MovingScatterTests verified timing, coordinates and HP at Root. Core 1293 passed; 399/501 generated, 104 missing records, 3 inline-review. Next: trace zHL return leg zH8; VfxLab and host/client pending.
- n04U.line zHL: five cast-relative zHV branches, 30 ticks out and 30 back. ReturningVolleyTests: five initial hits, ten total after moving caster. Loader 5/5; focused 8/8; Core 1294/1294; 400/501 generated, 103 missing records and 3 inline-review. VfxLab and host/peer remain pending.
- n04X.instant zgL: 50 independent pairs; MovingScatterTests checked 100 host warning DTOs and fixed impacts at +12/32 s. Falling pulse uses PlaceScatter. Only n04X changed in generated data. Loader 5/5, focused 12/12, Core 1295/1295, Godot build passed. Audit: 102 missing records, 3 inline-review. VfxLab and real multiplayer still open.
- zin, zlJ: n086/n0DE and n08G/n0DT line; verified locked jitter, live origins and offset. zLQ correction supersedes prior launch representation: dN96 12 × 12 repeated AoEs every .1 s, EFF_impale per point.
- ziF n054.instant: 32 cast-origin spiral points; pre-roll HP loss and optional hit field DirectHpLoss; VfxLab standalone EFF_magic destroy-after=0.3 [Death at 0.40](ziF-death.png), [log](ziF-death.log). Stand hold alone does not work without Stand. Loader 5/5, focused 14/14, [Core](spiral.log) 1302 passed. Audit 406/501 generated, 97 missing records, 3 inline-review. Still need full cast rendering, real host/peer and remaining parity checks. Continue one handler at a time.
- ziF full local replay: Godot --path game --fixed-fps 60 res://VfxLab.tscn -- mob-cast=n054.instant aim=0,1.5625. [Trace](ziF-full.log), [1.43s](ziF-mid.png), [8.4s](ziF-full.png). 32/32 impacts, 64 scatter nodes (1 and .6), 1 warning. Logged positions vs JASS formula and Core max error <0.000007 m; max spawn delay 17 ms at 60 fps. Three HP events, pending 0, no missing models. No real network or animation parity claim.
- zLQ local VfxLab at 60 fps, aim=4.6875,0: [n074](zLQ-n074.log), [n0DS](zLQ-n0DS.log), [midcast](zLQ-mid.png). Each 144 strikes and 144 impale placements within 0.000005 m of JASS; timestamps match at log precision. 3 hits, 1 Stun at 0.1s for 2s, no refresh. [Tests](zLQ-control.log): resisted 1.3s, boss immune, 15 focused and 1304 Core passed. Lab now ticks entities and forwards buffs. Cleared detached model templates; both replay logs clean on exit. Real multiplayer and animation comparison still open.
- zlM bIbe: Root before VrK. [Red](doom-root-before.log) on both variants, [green](doom-root-after.log) after guarded edit. Fixed center: r600 hit, r600+.064 WC3 missed. [n04A](doom-n04A.log), [n0B7](doom-n0B7.log), [first ring](doom-mid.png): 5 × 19 placements r300 incl. 0/360 duplicate; max error 0.000006 m, max timing offset 17 ms at 60 fps. Five 0.5 s roots. [Core](doom-root-suite.log) 1304 passed. No host/peer or source animation sign-off.
- zm5: zLD after zzy, advanced knockdown rolls (20+5×tier)/(1+Xz), fT, no refresh, duration R2I(3/(1+OH)×32)/32. [Before](zm5-red.log), [9 focused](zm5-final.log), [1311 Core](zm5-suite.log). VfxLab synthetic tier=4: [seed 1](zm5-n02M.log) Death ×1.5 → Stand ×1, x=6→10.6875; [seed 14](zm5-n04G.log) [Stun](zm5-n04G.png). Still open: KzCc/zzU charges and LWnQ mapping, exact boss lahm source, real multiplayer and source clip comparison.
- Smoke dmg=0 (duong_gia_ck_06, thieu_lam_08): nguyên nhân là hình nộm né đòn đơn, StrikeRecord tính hit với Damage=0. Luật chung `IsStaticDummy` bỏ né trong DamageCalculator. [Smoke lại](dodge-fix-castall.log) 55/55, cả hai có sát thương. CAST_ZERO còn lại (thieu_lam_07/14) là dodged=False, đợt khống chế không sát thương, không phải lỗi.
- zgj (n02M.line, decoded.j:52968–53032): đối chiếu lại định nghĩa có sẵn. V5a .25 × 3 lần phóng, mỗi lần cS + GetRandomReal(-10,10), xuất phát tại vị trí caster lúc phóng, R2I(jb10 900/aYyzy 30)=30 tick, r100, nhóm trúng riêng từng đạn, VrK WV=true (nội phòng), zzh Thọ thương 100%/3s, model EFF_FireworksDragonHead. Khớp. Đổi tên test thành ...ThreeInternalMissiles... cho đúng loại sát thương. Loader 5/5, focused 13/13, Core 1311/1311, mob-skills.json sinh lại không đổi. Chưa nghiệm thu VfxLab và hai client.
- zis (n081/n0DD.line, decoded.j:51332–51379): gI8n mỗi flaj tiến lP17 50 WC3 theo cS, SetUnitX/Y boss nếu Vel, không thì Dmw=0 (vẫn quét nhịp đó). R2I(iyiu 900/50)=18 nhịp, r250, nhóm Dmp mỗi mục tiêu một lần, VrK fW (giáp), zzy 300/0,6s từ điểm quét, zzQ 100%/3s, stop. Thêm luật chung `MissileCarriesCaster` (Core) và `StepForward` cho VFX point (EFF_sandnova mỗi nhịp, EFF_shieldball ngực 18/32s). Test BossCasterSweepTests 4/4: số liệu, boss +50 WC3/nhịp tới 900, trúng đúng nhịp 9 tại 450, dừng sau điểm không đi được. Loader 5/5, Core 1315/1315, build Godot sạch, mob-skills chỉ đổi n081/n0DD. Còn 87 hàm thiếu. Chưa nghiệm thu: Vel gốc dùng item để kiểm, Core dùng ô pathing; boss chết giữa chừng thì JASS vẫn quét tiếp, Core dừng; VfxLab và hai client.
  - Chấp nhận (20/12/2026): Vel = IsTerrainPathable WALKABILITY (Core dùng cùng cờ ô) cộng kiểm item bị đẩy ≤ scft; chỉ lệch tối đa một nhịp 50 WC3 sát doodad/vật cản. Boss chết trong 0,56s thì Core dừng quét sớm, JASS quét tiếp; tác động nhỏ, không sửa.

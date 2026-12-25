# Nguyên tắc port kỹ năng từ map gốc (rút ra từ Côn Lôn)

- **Phân loại**: Hệ thống
- **Phạm vi**: kỹ năng 10 môn phái, kỹ năng quái và boss
- **Trạng thái**: `đối chiếu` — Toàn bộ **19/19 nhánh của 10 môn phái** (`CLTS`, `MGTC`, `MGTB`, `TLTG`, `TLVT`, `TLTT`, `DGT`, `DGC`, `NMK`, `NMD`, `VDK`, `VDB`, `DMAK`, `CBB`, `CBQ`, `NDTH`, `NDCS`, `TYVT`, `TYLN`) đã được port theo đúng JASS gốc; quái/boss tiếp tục đối chiếu bổ sung
- **Nguồn**: `data/raw/war3map.readable.j` (JASS), `data/raw/abilities.json`, mô tả kỹ năng trong map

Tài liệu này ghi lại cách làm đã kiểm chứng khi hoàn thiện Côn Lôn. Mục đích là để làm phái hoặc quái tiếp theo mà không phải dò lại từ đầu.

## 1. Ba nguyên tắc gốc

1. **Mô tả quyết định phạm vi.** Chỉ làm những gì mô tả kỹ năng ghi. Nếu mô tả không nhắc tới thì không làm, dù cảm thấy "hợp lý" (ví dụ: miễn khống chế khi bay không có trong mô tả Vô Cực Phong Lôi nên không làm).
2. **JASS quyết định con số.** Mọi số liệu, công thức theo cấp, xác suất, thời gian, bán kính đều lấy từ JASS. Mô tả chỉ dùng để đối chiếu (số trong mô tả cấp 1 và cấp 10 phải khớp công thức).
3. **Không tự cân bằng, không đoán.** Nếu JASS và mô tả mâu thuẫn, hoặc không tìm ra nguồn, thì ghi vào mục "chưa xác định" trong báo cáo. Không đoán số và không tự làm giả hiệu ứng.

## 2. Quy trình cho một phái

1. Dump nguồn từng ô kỹ năng:
   `node tools/extract/src/dump-skill-sources.mjs --show <PREFIX> <slot>`.
   Kết quả gồm `descriptionL1`/`descriptionL10`, biểu thức theo cấp, các lệnh cộng chỉ số và hàm xử lý.
2. Lập bảng đối chiếu: mỗi dòng mô tả ↔ hàm/biểu thức JASS ↔ trạng thái hiện tại trong game (đã đúng / thiếu / sai).
3. Mỗi mục thiếu: đọc hàm JASS tới tận chỗ gây hiệu ứng (`VrK`, `z8m`, `zzQ`, `zzy`, `VeU` thêm ability...). Nếu hiệu ứng nằm trong object data của ability (như làm chậm Oanh Lôi `NEL6 → KTrb dataA -0.3`), tra `abilities.json`.
4. Ghi số vào override `tools/extract/data/skill-overrides/<PREFIX>.json`, rồi chạy `node tools/extract/src/build-skills.mjs`. **Không sửa tay `game/Content/skills.json`.** Mỗi con số ghi nguồn JASS vào `sources`.
5. Chỉ khi dữ liệu không diễn tả được cơ chế mới thêm trường hoặc luật vào Core (mục 5). Luật mới phải chung, dùng được cho phái khác, không viết riêng theo id kỹ năng.
6. Viết test cho từng luật mới. Chạy `dotnet test Core.Tests` và `castall-smoke sects=<phái>` (mục 7).

## 3. Đọc JASS: bảng tra đã xác minh

### 3.1 Cấp kỹ năng và hệ số

- Cấp ô kỹ năng: `LoadInteger(la,z7w(WG,lk),<slot>)`. Công thức dạng `a + b*L` → trong override ghi `base: a, perLevel: b` (`At(L) = Base + PerLevel*L`).
- Sát thương: `z8y(unit, x)` = x × công nội. Hệ số trong mô tả bằng `statScale` chia 0,7 (ví dụ 300% ↔ 2.1).
- Thời gian hiệu lực buff: `zV8(unit, t)` = t × (1 + X6), tức là chịu chỉ số kéo dài buff.
- Một tick hẹn giờ là `flaj`; thời gian = số tick × flaj.

### 3.2 Phụ hiệu (proc)

- Xác suất `ysdc = cấp + 7 + KP`, tối đa 80; gọi `V5y("<tên>")` khi phát động. Trong override: `chanceBase: 7, chancePerLevel: 1, chanceCap: 80`.
- Các dạng phụ hiệu đã có:
  - Nhân sát thương: `damageMultiplier`.
  - Choáng thêm: `stunSeconds`.
  - Thêm đợt: `extraWaves`.
  - Buff lên mục tiêu trúng đòn: `targetBuff`.
  - Buff tự thân cộng thêm % chỉ số đang có: `ownStat`, `ownStatPct`.

### 3.3 Khóa chỉ số (`z8m(unit, key, delta)`)

| Khóa JASS | Ý nghĩa | StatKey trong game |
|---|---|---|
| `Ab` | Miễn dịch sát thương (chặn 0,999) | `MienDichPct` |
| `DJv` | Hóa giải sát thương ngũ hành | `HoaGiaiNguHanhPct` |
| `OL` | Tỉ lệ hồi nội lực: hồi × (1 + OL) | `MpRegenPct` |
| `Ed` | Giảm thời gian bị chậm: thời gian ÷ (1 + Ed) | `SlowDurationReducePct` |
| `Em` | Giảm thời gian bị tê liệt | `RootDurationReducePct` |
| `ED` | Né tránh | `NeTranh` |
| `Bu` | Tốc độ xuất chiêu | `TocDoXuatChieuPct` |
| `z8K` | Tốc chạy (cộng thẳng) | `TocChay` |
| `z8W` / `z8v` | Sinh lực / nội lực tối đa | `MaxHp` / `MaxMp` |
| `fT` | Kháng khống chế (%/100) | chưa có |

Khi gặp khóa mới, tra hàm dùng nó để biết công thức (nhân, chia hay cộng) trước khi đặt tên StatKey.

### 3.4 Loại sát thương (`VrK(lA, BL, WV, dmg, <damagetype>)`)

| Biến | DAMAGE_TYPE | Ý nghĩa trong map |
|---|---|---|
| `T7` | MIND | **Quang**: không tương khắc ngũ hành, không bị hóa giải ngũ hành |
| `fZ` | UNKNOWN | Sát thương thường của phái (có tương khắc) |
| `fY` | DISEASE | Độc |
| `fa`, `fv`, `fM`, `f4`, `ft` | DIVINE, POISON, COLD, FIRE, LIGHTNING | Các hệ ngũ hành |

Tham số `WV` của `VrK` quyết định loại phòng thủ: `true` → `ATTACK_TYPE_MAGIC` → `zqz` dùng nội phòng (`E2`); `false` → `ATTACK_TYPE_HERO` → `zqV` dùng giáp (ngoại phòng). Hệ số tấn công (`z8y` nội hay `z8U` ngoại) là chuyện riêng: kỹ năng có thể tính trên công kích ngoại mà vẫn chịu nội phòng. Khi đó dùng `scaleOnBaseAttack` hoặc chọn `damageKind` theo phòng thủ.

Bảng tương khắc nằm ở hàm `zqi`. `zz3` là `VrK` × 1,5 với địch không phải Thủ Lĩnh (`UNIT_TYPE_TAUREN`) và không phải anh hùng → trường `nonBossDamageMult: 1.5`. Chỉ đặt `quang: true` khi JASS dùng `T7` **và** mô tả có ghi "thuộc tính Quang".

### 3.5 Khống chế

- `zzQ` choáng, `zzj` phong bế (điểm huyệt), `zz5` tê liệt, `zzT` làm chậm, `zzh` thọ thương, `zzs` hỗn loạn. Tham số là (nguồn, đích, tỉ lệ %, giây). Công thức kháng chung ở mục 3.10.
- `zzy(...)` là đẩy lùi (`zzk`), không phải làm chậm. `zL6` là ngã.
- Làm chậm bằng cách thêm ability (aura âm như `KTrb`) **không** đi qua `zzy`, nên không bị `Ed` rút ngắn: để `control: None` và dùng `TocChayPct` âm.

### 3.6 Gồng và tốc độ xuất chiêu

- `si40 = t/(1+Bu)` rồi `VaE(..., si40, "<tên>")` là thanh gồng → `cast.channelSeconds: t`, `gated` (nếu đòn chỉ ra khi gồng xong) và `hasteScaled: true`.
- `GetUnitCurrentOrder != order` trong vòng hẹn giờ nghĩa là gồng bị huỷ khi ra lệnh khác: hệ thống channel đã xử lý.
- `SetUnitTimeScale(u, a*(1+Bu*k))` là tốc độ diễn hoạt: `cast.animSpeed: a`, `cast.animHasteFactor: k`. Nếu có thêm bậc `if Bu>=2 then ×(1+Bu*k2)`, ghi `animHasteHighFactor: k2`. Ví dụ: F `1.5*(1+Bu/2)` → `0.5`; Bạo Lôi `1.2*(1+Bu/2)`, `Bu≥2` thêm `×(1+Bu/8)` → `0.5` và `0.125`. Host tính qua `SkillCastSpec.AnimSpeedFor(TocDoXuatChieuPct)` khi phát clip.

### 3.7 Luật theo phái

`B2[lk]` là mã phái (Côn Lôn = 15). Mỗi hàm cộng tiềm năng có nhánh riêng theo phái:

- `z8t`: Agi của WC3, tức Sức mạnh.
- `z8k`: Str của WC3, tức Gân cốt.
- `z8Y`: Int của WC3, tức Nội công.
- `z8Z`: khóa `BH`, tức Thân pháp.

Ví dụ trong `z8Z`, mỗi điểm thân pháp cho `z8I` (`EF`, công kích nội) +1 với các phái 5, 6, 15 và 18.

Luật này thuộc cấp phái, không gắn vào kỹ năng:
- Ghi trong `potentialRules` của file override phái: `{ "potential": "ThanPhap", "stat": "NoiKich", "perPoint": 1, "step": 1 }`. `step` > 1 nghĩa là cứ đủ `step` điểm mới cộng `perPoint` một lần.
- `build-skills.mjs` chép sang `sects.json`. `ContentLoader` đăng ký vào `SectPotentialRules`. `CombatEntity.GetEffectiveStats` áp theo `SectId`, kể cả khi chưa học kỹ năng nào.
- Chỉ ghi phần chênh so với nhánh mặc định của JASS. Phần mặc định đã nằm trong công thức tiềm năng chung của `CombatStats.Compute`.
- **Thuộc tính chính WC3 (Primary Attribute):** anh hùng hệ Sức mạnh (Agi trong WC3, vd. MGTC `B2==19`) nhận thêm +1 công kích ngoại mỗi điểm Agi từ chính engine WC3 bên cạnh `+2*F6` của `z8t` (tổng +3 công kích ngoại/SM, đúng `nw[1]` và mô tả ô 1). Ghi phần chênh `+1` này vào `potentialRules` của nhánh.
- Với phái có nhiều nhánh khác mã `B2` (vd. Minh Giáo `MGTC` b2=19 và `MGTB` b2=18): đặt `branchIds` và `idPrefix` trong file override; `ContentLoader` đăng ký `SectPotentialRules` theo `sectId:branchId`.
- Khi làm phái mới, đọc nhánh `B2[lk]==<mã>` trong bốn hàm trên và ghi vào `potentialRules`, kèm `potentialRulesSource`.

### 3.8 Hàm trợ giúp hay gặp

Đếm trên handler kỹ năng của 19 phái. Bỏ qua các hàm hạ tầng: hẹn giờ `Vfw`/`V5a`/`cyus`/`yz6h`, bảng `z7w`, kiểm tra chết `VjQ`, kiểm tra công trình `VeT`.

| Hàm | Ý nghĩa | Cách ghi trong dữ liệu / Core |
|---|---|---|
| `z8y(u, k)` | Sát thương = k × công kích nội (`EF`); 10% nhân thêm (1 + `DZ0`) | `statScale: k`, `damageKind: Internal` |
| `z8U(u, k)` | Sát thương = k × công kích gốc (ngoại); 10% nhân thêm (1 + `U7`) | `statScale: k`, `damageKind: Physical` |
| `VrK(a, b, WV, dmg, dt)` | `WV=true` → `ATTACK_TYPE_MAGIC` → phòng thủ nội (`zqz`, khóa `E2`); `false` → `ATTACK_TYPE_HERO` → giáp (ngoại phòng, `zqV`) | `damageKind` theo loại phòng thủ, không theo công kích |
| `zz3(...)` | `VrK` × 1,5 nếu mục tiêu không phải boss và không phải người chơi | `nonBossDamageMult: 1.5` |
| `z8c(u)` | Damagetype ngũ hành của người đánh | `Element` của người thi triển |
| `zzQ`/`zzj`/`zz5`/`zzT`/`zzh`/`zzs` | Choáng / phong bế (điểm huyệt) / tê liệt / chậm / thọ thương / hỗn loạn; tham số (tỉ lệ %, giây) | Mục 3.10 |
| `zzy(u, dist, t, …)` → `zzk` | Đẩy lùi `dist` trong `t` giây | Miễn nếu `fT`, `Wp`, `Wf`, đang lướt hoặc Thiên La Địa Võng |
| `zL6(u, t)` | Ngã: dừng, phát "death" ×1,5 trong `t` giây | `ControlStatus.Knockdown` |
| `zL7(u)` | Hướng tới chuột (`SdB`/`SdO`); nếu khóa hướng hoặc chuột quá gần thì lấy hướng mặt | `targeting: facing` / `point` |
| `zLL(lk, at)` | Điểm chuột, kẹp trong tầm `at` | `cast.pointRange = at/64` |
| `VaE(u, lk, t, tên)` | Thanh gồng `t` giây | `cast.channelSeconds` |
| `Val(u, lệnh, t)` | Sau `t` giây, nếu còn đúng lệnh đó thì "stop": thời gian đứng sau khi xuất chiêu | `cast.holdSeconds` |
| `SetUnitTimeScale(u, x)` | Tốc diễn hoạt | `cast.animSpeed` / `animHasteFactor` (mục 3.6) |
| `z8M`/`z8I` | +công kích gốc ngoại / +công kích nội | `NgoaiCong` / `NoiKich` |
| `z8C`/`z8A` | +giáp (ngoại phòng) / +`E2` (nội phòng) | `NgoaiPhong` / `NoiPhong` |
| `z8K(u, v)` | +tốc chạy, trần 840 (đang cưỡi ngựa: 640 + 30/cấp ngựa) | `TocChay` |
| `z8X(u, v)` | +`Bf`; hồi chiêu đánh = (500 − `Bf`) × 0,005 giây, `Bf` ≤ 400 | `TocDanh` (mục 3.11) |
| `z89(u, v)` / `z8w(u, %)` | Hồi máu cố định / theo % máu tối đa | |
| `VeU(u, abi)` | Thêm ability ẩn (đánh dấu trạng thái, ví dụ `SBP`) | `BuffDefinition` không hiển thị |
| `zV5`/`zVT`/`zVh` | Hiệu ứng tại điểm / ngực / chân (bị tắt nếu người chơi bật `rk`) | `vfx.steps` |
| `V5y(text, x, y)` | Chữ nổi | UI |
| `VQr`/`VQv`/`VQa` | Góc giữa hai điểm (độ) / khoảng cách / độ cao địa hình | |

### 3.9 Bảng khóa chỉ số

Khóa là số nguyên lưu trong `cO`. Nhãn lấy từ bảng hiển thị của map (dòng ~83633, ~84930, ~131990). Khóa ghi "suy từ cách dùng" thì chưa thấy nhãn.

| Khóa (số) | Ý nghĩa | StatKey hiện có |
|---|---|---|
| `E6` (25) / `Od` (26) | Chính xác / % chính xác | `ChinhXac` / `ChinhXacPct` |
| `ED` (27) / `Oc` (28) | Né tránh / % né tránh | `NeTranh` / `NeTranhPct` |
| `wg` (29) | Tỉ lệ bỏ qua né tránh (thang 0–100; `zqc` đọc ở **bên bị đánh**) | `BoQuaNeTranhPct` |
| `Dtc` (30) / `DPZ` (35) | Nâng trần né / trần bạo (suy từ cách dùng) | `CombatStats.DodgeCapBonus` / `CritCapBonus` (chưa có StatKey) |
| `ES` (31) / `On` (32) | Bạo kích / % bạo kích | `BaoKich` / `BaoKichPct` |
| `E8` (33) / `Bj` (34) | Phòng thủ bạo kích / % | `PhongThuBaoKich` / `PhongThuBaoKichPct` |
| `E7` | Sát thương bạo kích % | `StBaoKichPct` |
| `EV` | Giảm sát thương bạo kích phải chịu % | `GiamStBaoKichPct` |
| `cn` (40) / `co` (41) | Phá địch / Vô cụ (trần 2, qua `zqL`; xác nhận từ Khí Hóa Du Long `co` và init MGTC/MGTB) | `PhaDichPct` / `VoCuPct` |
| `wn` (42) | Khuếch đại sát thương gây ra | |
| `Ab` (43) | Miễn sát thương (×(1 − `Ab`), trần 0,999) | `MienDichPct` |
| `BJ` (45) | Giảm sát thương phải chịu: ÷(1 + `BJ`) | `GiamStPhaiChiuPct` |
| `X2` (46) / `Xi` (47) | Triệt tiêu sát thương ngoại / nội (trần 0,4) | `TrietTieuNgoaiPct` / `TrietTieuNoiPct` |
| `DJv` (49) | Hóa giải ngũ hành | `HoaGiaiNguHanhPct` |
| `Bi` (50) / `EF` (51) | Công kích ngoại / nội cộng thêm | `NgoaiCong` / `NoiKich` |
| `Bw` (52) / `Bc` (53) | Sát thương nội / ngoại công gây ra % | `TangStNoiPct` / `TangStNgoaiPct` |
| `rX` (54) / `TO` (55) | Giảm % lực tấn công nội / ngoại gây ra (Bàn Căn Thác Tiết `zF8`) | `ReduceNoiDmgOutPct` / `ReduceNgoaiDmgOutPct` |
| `Og` (56) / `OF` (57) | Chịu thêm sát thương ngoại / nội % (Bạo Sát Kình `zFi`, Kim Tỏa Trận `zdA`) | `TakeExtraNgoaiPct` / `TakeExtraNoiPct` |
| `OO` (74) / `oQ` (75) | Độc sát gây ra % / kháng độc | `TiLeDocSatPct` / `KhangDocPct` |
| `Ot` | Độc sát cộng thẳng (DMAK Tâm Nhãn / Tôi Độc, NDTH Vạn Độc, NDCS Bách Cổ / Huyết Đỉnh) | `DocSat` |
| `os` | Tốc độ đặt bẫy (`2 / (1 + os + Bu*0.5)`, DMAK Hàm Sa Xạ Ảnh) | chưa có |
| `DtG` | Rút ngắn thời gian xuất chiêu cầm khí (NMD Khúc Nghệ Tinh Thông) | `SongTimeReducePct` |
| `DI9` | Rút ngắn giãn cách nhịp vũ đạo (TYVT) | chưa có |
| `Bt` (76) | Hiệu lực thuốc | `HieuLucThuocPct` |
| `oe` (77) / `X6` (78) | Thời gian hỗ trợ tấn công / phòng thủ | `AttackBuffDurationPct` / `DefenseBuffDurationPct` |
| `DIB` (79) / `DIO` (80) | % cơ hội giảm `DIO` sát thương phải chịu (suy từ cách dùng) | |
| `Bl` (81) / `BK` (82) | Hồi sinh lực / hồi nội lực cố định | `HpRegenPer5s` / `MpRegenPer5s` |
| `Oz` (85) / `OL` (86) | Tỉ lệ hồi sinh lực / hồi nội lực | `HpRegenPct` / `MpRegenPct` |
| `EL` (87) / `BU` | Sinh lực gốc / % sinh lực tối đa (`z8u` → `z8f`: max = `EL` × (1 + `BU`)) | `MaxHp` / `MaxHpPct` |
| `B1` (90) / `BA` | Nội lực gốc / % nội lực tối đa (`z8P` → `z8r`) | `MaxMp` / `MaxMpPct` |
| `DtJ` (93) | Phản đòn sát thương kỹ năng (`bIfx8`: phản `dmg × DtJ`; La Hán Trận, Càn Khôn Đại Na Di) | `ReflectDamagePct` |
| `Bf` (99) | Tốc đánh (mục 3.11) | `TocDanh` |
| `OH` (101) / `Xz` (102) | Giảm thời gian / tỉ lệ mọi trạng thái bất lợi | `ControlDurationReducePct` / `ControlRateReducePct` |
| `Bu` (103) | Tốc độ xuất chiêu | `TocDoXuatChieuPct` |
| `BH` (116) | Thân pháp | |
| `GN` (124) | Sát thương thuộc tính Âm | |
| `U7` (127) / `DZ0` (128) | 10% cơ hội tăng sát thương kỹ năng ngoại / nội (`z8U`/`z8y`) (suy từ cách dùng) | |
| `Xl` (134) | 15% cơ hội tăng sát thương (`zqd`) (suy từ cách dùng) | |
| `EE`/`Ed`/`Em`/`EB`/`wE`/`wB` (164–169) | Giảm thời gian thọ thương / chậm / tê liệt / choáng / điểm huyệt / hỗn loạn | `Wound`/`Slow`/`Root`/`Stun`/`Seal`/`ConfuseDurationReducePct` |
| `wl`/`wF`/`wc`/`wm`/`wd`/`wO` (170–175) | Giảm tỉ lệ cùng thứ tự | `Wound`/`Slow`/`Root`/`Stun`/`Seal`/`ConfuseRateReducePct` |
| `fT` (176) | % miễn mọi khống chế, thang 0–100 | `ControlImmunePct` |
| `Wp` (177) / `Wf` (188) | Miễn đẩy lùi | `KnockbackResistPct` (một phần) |
| `MW` (178) / `aW` (179) / `WH` (180) | % miễn chậm / điểm huyệt / hỗn loạn, thang 0–100 | `SlowImmunePct` / `SealImmunePct` / `ConfuseImmunePct` |

Khi gặp `z8m(u, KHÓA, v)` trong handler mới: tra bảng này trước; chưa có thì tìm nhãn quanh chỗ hiển thị và bổ sung vào bảng.

### 3.10 Khống chế chung

Mọi hàm khống chế `zz?(nguồn, đích, tỉ lệ, giây)` cùng một khuôn:

- **Thời gian thật:** `giây / (1 + giảm_thời_gian_riêng + OH)`, tính theo đơn vị 0,1s rồi kẹp: choáng, tê liệt, chậm trong 0,1–10s; điểm huyệt, thọ thương trong 0,1–5s. Riêng `zzs` (hỗn loạn) không nhân ×10 và không kẹp; `zze` chạy `R2I(giây/0,3)` nhịp 0,3s (tối thiểu 1) nên thời gian thật làm tròn xuống bội 0,3s. Mỗi nhịp ra lệnh đi tới điểm ngẫu nhiên ±400 wc3 quanh vị trí hiện tại; lúc dính có lệnh "stop" và hero bị bỏ chọn. Hỗn loạn không cấm đánh hay ra chiêu (`W2xb` là spellbook rỗng): người chơi vẫn ra lệnh được, nhưng mỗi nhịp lệnh "move" đè lên và cắt đòn đánh / vận công. Quái đang theo lệnh "move" thì không tự đánh, kỹ năng theo nhịp vẫn chạy (game: `ConfuseWander`).
- **Làm chậm `zzT`:** dummy Aslo `Tc5i` giảm 90% tốc chạy và 75% tốc đánh; buff chậm từ `zzT` phải mang đủ hai chỉ số này.
- **Tỉ lệ thật:** `tỉ lệ / (1 + giảm_tỉ_lệ_riêng + Xz)`.
- **Miễn khi:** `random < fT`, có bộ đếm miễn riêng (`z8o`), mục tiêu là boss (`UNIT_TYPE_TAUREN`) hoặc có `MIEN_NHIEM_TRANG_THAI`. Một số loại còn có `%` miễn riêng: chậm `MW`, điểm huyệt `aW`, hỗn loạn `WH`.
- **Thực hiện:** dummy ability bắn lên mục tiêu: `WS` choáng "thunderbolt", `au` phong bế "silence", `aV` tê liệt "ensnare", `Mu` chậm "slow", `JY` thọ thương "drunkenhaze". Hiệu ứng buff mặc định của các ability này là VFX gốc.

- **Không làm mới:** đích đang dính đúng loại đó thì lệnh mới bị bỏ (kiểm buff dummy trước khi bắn).

**Lệch bản gốc (người dùng quyết định 2026-12-25):** boss không miễn hẳn mà kháng 90% (`ControlResistRules.BossControlImmunePct`), áp cho mọi loại trên, đẩy lùi, kéo và choáng ngược; lần nào lọt thì chịu đủ thời gian như quái thường. Buff fT 100 của boss (lúc lao) vẫn miễn hẳn. Oán Hồn `n003` cũng kháng 90% (`summonPet.controlImmunePct`) thay cho miễn nhiễm. Đổi chỗ với mục tiêu (`SwapWithTarget`) vẫn không tác dụng lên boss.

Game áp toàn bộ khuôn này trong `ControlResistRules.Resolve` (gọi từ `CombatWorld.GiveBuff` và `AttackedReactionRules`). Tỉ lệ gốc của buff là `BuffDefinition.ControlRatePct` (mặc định 100). Khi khống chế không vào, phần DoT / chỉ số khác của buff vẫn gắn, chỉ bỏ khống chế (trong JASS sát thương chạy riêng).

### 3.11 Lõi chiến đấu (đã áp dụng)

| Cơ chế | JASS |
|---|---|
| Né tránh (`zqc`) | D = `ED`×(1+`Oc`) − `E6`đánh×(1+`Od`); D ≤ 0 → 5%; ngược lại D·0,1/(D·0,1+500)·100, kẹp 5–40% |
| Bạo kích (`zql`) | C = `ES`×(1+`On`) − `E8`đích×(1+`Bj`); C ≤ 0 → 5%; ngược lại C·0,05/(C·0,05+30)·100, kẹp 5–40% |
| Tốc đánh (`z8Z` → `z8X`) | `Bf` += 400 × 0,06TP/(0,06TP+50); hồi chiêu đánh (500 − `Bf`) × 0,005 giây |
| Sức mạnh (`z8t`) | +2 công kích ngoại/điểm (phái 9, 11: +1; phái 12: 0); +1 `Bl`/điểm |
| Gân cốt (`z8k`) | +30 sinh lực gốc/điểm (phái 5: 40); `BJ` +1% mỗi 24 điểm |
| Nội công (`z8Y`) | +10 nội lực/điểm; +2 công kích nội/điểm (phái 2: 3); +0,3 hồi nội lực/điểm |
| Thân pháp (`z8Z`) | tốc đánh như trên; +1 `E6` (phái 4: 3); +1 `ED` (phái 8: 3) |

Đã áp dụng (kế hoạch `plans/261218-0725-loi-chien-dau-theo-jass/`):
- Công thức thuần ở `JassCombatCurves` (né, bạo, hệ số bạo `zqF` kẹp 1,3–4, tốc đánh). Quirk trần giữ nguyên: vượt 40 + `Dtc`/`DPZ` thì về 40. Bạo lăn trước, né sau; `Dhp` là tham số `critBonusPct`.
- Mọi chỉ số bạo / né / chính xác / phòng bạo dùng thang thô; phần % là khóa `…Pct` riêng.
- Anh hùng có sẵn 10 điểm mỗi tiềm năng (`JassCombatCurves.StartingPotential`, cộng khi `IsPlayer`), base `EL` 100, `E6` 100, `E7` 1,5. Tẩy điểm (`zCW`) chỉ hoàn điểm đã phân (`SSK`/`SSC`/`SSA`/`SSq`), không hoàn 10 điểm này.
- Khung mục tiêu của game chưa hiện chỉ số như bảng chọn đơn vị `zbV` (cần đồng bộ chỉ số mục tiêu qua mạng).
- Hồi chiêu đánh: anh hùng `(500 − Bf) × 0,005`; quái giữ hồi chiêu unit-type (`BaseAttackCooldown`) ÷ (1 + `TocDanhPct`).
- Quái: `MobJassStats` (`z85` quái thế giới, `z8h` quái phụ bản, `z8T` boss).

### 3.12 Kỹ năng ô 14: Mật tịch cao cấp

Mỗi nhánh phái có kỹ năng thứ 14, học từ tiến độ Mật Tịch (`oJ0mi`: `DMp = qV / 10`, khi đột phá `qL == 2` thì `DMp = 10`), nằm ở bảng `z7w(WG, lk)` hàng 14 (phím mặc định `X`, riêng `VDB` bị động). Ví dụ Côn Lôn: `F9SH` Cửu Thiên Phong Lôi Quyết (`zcm`): trong (14 + L) giây được +(16 + 2L)% sát thương nội, +300% tốc xuất chiêu, và đánh dấu `SBP` (`ControlImmuneWhileChanneling: true`). Khi có `SBP`, gồng chiêu được miễn khống chế (`fT` +100).

Đã bổ sung ô 14 (`isMatTich: true`) cho đủ 19 nhánh phái trong `skill-overrides/*.json`, `build-skills.mjs`, `SkillsWindow` (K) và `MatTichWindow` (Y).

## 4. Hình dạng trúng đòn: đọc theo vòng hẹn giờ

- Mỗi `GroupEnumUnitsInRange(..., bán kính)` trong hàm tick là một vùng trúng. Đơn vị wc3 chia 64 ra mét game (`Wc3ToGodotScale = 1/64`). Bán kính 160 → rộng đường 5.
- `GetUnitX(caster)` đọc lại mỗi tick nghĩa là vùng đi theo người thi triển → `followCaster: true`.
- `c8 == N` rồi `GroupClear` nghĩa là giới hạn N mục tiêu → `maxTargets: N`.
- Đạo phù bay dừng khi gặp địch rồi tách nhánh (Vạn Lôi Toái Tinh) → `probeRange`, `probeRadius`, `probeSpeed`, `branchAnglesDeg`. Không mô phỏng bằng nhiều đường thẳng từ người thi triển. Đạn dò nổ ở bước bay đầu tiên có địch trong `probeRadius`, không nổ giữa hai bước.
- Đạn xuất phát lệch khỏi người thi triển: `length` = khoảng lệch + số bước × bước (tính từ người thi triển), không phải chỉ quãng bay.
- Một nhóm `IsUnitInGroup` riêng cho mỗi đạo nghĩa là mỗi đạo chỉ trúng một mục tiêu một lần, nhưng nhiều đạo có thể trúng cùng mục tiêu.

## 5. Trường dữ liệu và luật Core có sẵn (dùng lại, đừng viết mới)

| Nhu cầu | Trường override | Nơi xử lý |
|---|---|---|
| Bị động cộng chỉ số theo cấp | `passiveMods` | `PassiveModDef` |
| Buff chỉ số theo cấp | `buffMods`, `buffDurationBase` | `LeveledBuff` |
| Thiêu đốt / DoT theo cấp | `dotScaleBase`, `dotScalePerLevel` | `LeveledBuff` |
| Phụ hiệu | `procs[]` (mục 3.2) | `RollProcs`, `WithBuffProcs` |
| Choáng ngược kẻ đánh thường | `buff.attackerStunChance`, `attackerStunSeconds` | `AttackedReactionRules` |
| Quang / ×1,5 quái thường | `quang`, `nonBossDamageMult` | `ExecuteStrike` |
| Đi theo người thi triển, giới hạn mục tiêu | `followCaster`, `maxTargets` | `ExecuteStrike` |
| Đạo phù dò rồi tách nhánh | `probe*`, `branchAnglesDeg` | `ScheduleBranches` |
| Gồng, cổng, tốc độ xuất chiêu | `cast.channelSeconds`, `gated`, `gateSeconds`, `hasteScaled` | `CombatWorld.Channel` |
| Biến thân / bay (khóa chiêu, tốc chạy, miễn dịch) | `cast.formSeconds`, `flyHeight`, `formMoveSpeed`, `formLocksSkills`, `formDamageImmunity` | `CombatWorld.Form` |
| Thể lực | `staminaCost` (Khinh Công mọi phái) | `StaminaOf` |
| Tốc diễn hoạt theo tốc xuất chiêu | `cast.animHasteFactor`, `animHasteHighFactor` | `SkillCastSpec.AnimSpeedFor` |
| Luật tiềm năng theo phái | `potentialRules` (file override phái) | `SectPotentialRules` |
| Đạn song song / hội tụ | `lateralOffsets` / `ringRadius`, `ringStartDeg`, `ringStepDeg` | `ScheduleBranches` / `ScheduleRing` |
| Đạn bay dần, trúng mỗi địch một lần | `travelSpeed` (shape `Line`) | `AdvanceMissile` |
| N đạn chia đều 360° từ điểm đích (Bạo Lôi `zFH`, boss `zF2`) | `spreadEven`, `spreadOffsetDeg`, `waves` (phụ hiệu `extraWaves` tăng số đạn) | `ScheduleSpread` |
| Hệ số trên công kích gốc (kỹ năng boss) | `scaleOnBaseAttack` | `ExecuteStrike` |
| Kỹ năng boss, AI, Cuồng Bạo | `mob-skill-overrides/<unitId>.json`, `mob-skill-functions.json` | `MobSkillBrain`, `BossRageRules` |
| Nhiều khống chế `zz?` liền nhau trên mỗi mục tiêu trúng | `hitBuffs[]` (tỉ lệ ở `controlRatePct` của buff) | `ExecuteStrike` → `ControlResistRules` |
| Đòn đánh boss không nhân Cuồng Bạo (`tUknf` OV = 1) | `ignoreRage` | `ExecuteStrike` |
| Đạn xuất phát cách gốc (`x + 50·cos cS`) | `missileStartOffset` (`length` tính từ gốc) | `AdvanceMissile` |
| Đạn bay: `v` wc3/flaj, `R2I(tầm/v)` bước, đĩa bán kính `r` | `travelSpeed` = v/2 (m/s), `length` = (lệch + số bước × v)/64, `lineWidth` = 2r/64, `sampleMissileDisc`, `delay` = lúc phóng + 0,03125 (bỏ phần cộng nếu có `liveFacingVolley`) | `AdvanceMissile`, `LaunchMissile` |
| Mũi tên dò tới địch đầu tiên rồi mở vùng (`il1z0`) | `TargetCircle` + `probeRange/probeRadius/probeSpeed` | `ProbeTravel` |
| Quay đầu bắn ra sau lưng (`zEq`/`uZ03i`) | `cast.rearTurnSeconds` = lúc quay mặt lại. Người chơi: bắn ngược hướng mặt, không theo chuột. Auto: gửi kèm mục tiêu thì quay lưng về nó | `RearShotRules`, `CombatWorld.RearShot` |
| Vùng đánh mỗi địch một lần lúc vào, rồi cháy theo người (`jhlwc` → `zEO`) | `entryZoneSeconds` + `wavesRepeatOnVictim`, `waves` = 1 + số đòn cháy; hình giữ bằng `endHold` | `EnterZone`, `ScheduleVictimRepeats` |
| Phụ hiệu chỉ đổi đòn chạm / đòn cháy | `nearHitMult` + `nearHitRadius`; `victimRepeatsQuang` | `ProcDef` |
| Gồng có nhịp đầu chỉ trừ nội lực (`pD2q`) | `cast.silentPulses`, `pulseTimerStep` (nhịp 0,3 giây thực tế dài 10 flaj) | `SongPulse` |
| Đạn chạm rồi đánh tiếp riêng từng nạn nhân (`iM80c` → `zFp`) | `waves` + `wavesRepeatOnVictim` | `ScheduleVictimRepeats` |
| Hệ ngũ hành cố định (`VrK(…, fa/fv/fM/f4/ft)` = Kim/Mộc/Thủy/Hỏa/Thổ) | `element` | `ExecuteStrike` |
| Trừ % nội lực / sinh lực hiện có (`SetUnitState(x, x × k)`) | `targetManaLossPct` / `targetHpLossPct` | `ExecuteStrike` |
| Rơi ngẫu nhiên trong ô vuông (`GetRandomReal(x − h, x + h)`) | `scatterSquareHalf` | `ScheduleDamage` |
| Đòn không gọi `VrK` (chỉ khống chế) | `statScale: 0` → không gây sát thương | `ExecuteStrike` |
| Tài nguyên Nộ Khí (tiêu hao / hồi / bị động đánh thường / bị đánh) | `noKhiCost`, `noKhiGain`, `basicAttackNoKhiGain`, `procs[].noKhiGain`, `buff.attackedNoKhiChance/Gain` | `CombatWorld.TryCast`, `ReactToBasicAttack`, `AttackedReactionRules` |
| Vùng trận pháp giới hạn số trận đồng thời (2 → 5 khi có buff) | `zoneGroup`, `zoneMaxActive`, `buff.extraZoneCap`, `procPerWave` | `CombatWorld.ScheduleDamage` |
| Rút ngắn thời gian gồng về hằng số (Quang Minh Ngũ Hành Trận 0,125s) | `buff.fastChannelSeconds` | `CombatWorld.StartChannel` |
| Xác suất hóa giải 100% sát thương nhận vào / Trần thời gian buff | `damageNegateBase/PerLevel`, `buffDurationCap` | `LeveledBuff`, `ExecuteStrike` |
| Phản đòn sát thương kỹ năng (`DtJ`) / Hồi đầy máu theo nhịp | `StatKey.ReflectDamagePct`, `buff.fullHealOnTick` | `ExecuteStrike`, `CombatEntity.TickBuffs` |
| Cộng thêm hệ số nội kích vào đòn ngoại công (Dương Viêm Bạo) | `bonusInternalScale` | `ExecuteStrike` |
| Đẩy lùi ở đợt cuối theo tỉ lệ (Chích Phong Tuyền 80% / 100% proc) | `knockbackChancePct`, `knockbackFinalWaveOnly`, `procs[].knockbackGuaranteed` | `ApplyKnockback` |
| Trừ % máu hiện có với địch không phải Thủ Lĩnh (Nghiệp Hỏa Trận 3%) | `nonBossTargetHpLossPct` | `ExecuteStrike` |
| Đổi vị trí với mục tiêu không phải Thủ Lĩnh / dịch chuyển điểm trống | `swapWithTarget` | `DashAndStrike` |

Mã nằm ở `game/Core/CombatWorld.SkillRules.cs`, `CombatWorld.Cast.cs`, `CombatWorld.Strike.cs`, `CombatWorld.Form.cs`, `AttackedReactionRules.cs`, `MobSkills.cs`, `BossRageRules.cs`.

## 6. VFX và hoạt ảnh

- Chỉ dùng model gốc VLKT, đúng tên file trong JASS (`AddSpecialEffect*`). Điểm gắn (`origin`, `chest`, `weapon`) lấy đúng từ lệnh gọi.
- Hiệu ứng gắn `origin` phải gắn vào `ModelRoot` để theo nhân vật khi bay hoặc nhảy.
- Model có global sequence phải chuyển với `--force` để giữ chuyển động lặp. Hiệu ứng giữ lâu phải dừng theo thời gian của stage, không theo vòng lặp của clip.
- Hoạt ảnh lấy theo tên clip gốc (`Spell Five`, `Stand Walk Alternate`...). Khi đang đi, ưu tiên clip Walk thay vì để nhân vật "lướt".
- Góc trong VFX theo quy ước WC3 như Core (mục 8.4). Bước `sweep` lấy hướng thi triển host gửi về (`Dx`/`Dz`), nên chiêu tự thân (điểm đích trùng người thi triển) vẫn đúng hướng mặt.
- Hiệu ứng buff mặc định của dummy khống chế (ví dụ `ThunderclapTarget` cho choáng) là VFX gốc. Model không có trong `skill-sources` thì thêm vào `ENGINE_BUFF_ART` của `extract-skill-models.mjs`.
- Kiểm tra bằng VfxLab: `--path game --windowed res://VfxLab.tscn -- hero=<phái> boss=<id> cast=<phím>`.

- Host truyền tâm rơi `zHp` qua `CastEventDto.Geometry.Scatter` theo thứ tự 25 đợt. Với `spreadEven` có gồng, host gửi góc thực tế qua `ChannelEventDto.Geometry.Angles` ở pha `release` sau khi lăn phụ hiệu (Bạo Lôi Phù: 8 hoặc 12 làn). VFX `sweep` từ đích dùng góc tuyệt đối này; VfxLab không có host dùng dữ liệu tĩnh.
- `BossCastPoint` xoay 270°. Đạn có `missileStartOffset` xuất phát theo hướng từng làn, bay quãng `Length − MissileStartOffset`.

## 7. Kiểm chứng trước khi báo xong

1. `dotnet test Core.Tests` đạt toàn bộ; mỗi luật mới có ít nhất một test kiểm đúng con số (ví dụ 4/1,38 giây, ×0,72, ×1,5, tốc chạy ×0,7).
2. `castall-smoke sects=<phái>` đạt mọi chiêu chủ động. Một chiêu một đòn có thể báo FAIL do bị né; chạy lại để xác nhận và ghi rõ trong báo cáo.
3. Đối chiếu lại bảng mục 2: mọi dòng mô tả đều có trạng thái "đã làm" hoặc nằm trong danh sách "chưa làm / lệch" kèm lý do.
4. Nhắc người chơi khởi động lại host và client để nạp bản build mới.

## 8. Áp dụng cho quái và boss

### 8.1 Map gốc thi triển kỹ năng boss thế nào

- **Bộ kỹ năng.** Mỗi boss (`UNIT_TYPE_TAUREN`) có ba ability rỗng: `EMDl` Boss_Instant 15s, `Wk3J` Boss_Line 8s, `Ofcs` Boss_Point 8s.
  - `kH7x` đặt model cảnh báo qua `z0o`: `BossCastPoint` tại chỗ (Instant) hoặc tại mục tiêu (Point); `BossCastLine` xoay theo hướng (Line).
  - Rồi gọi `z0X` / `z0K` / `z0C`. Ba hàm này rẽ nhánh theo mã unit sang hàm riêng của boss.
- **Sát thương.** `FE = BaseDamage × OV × nI0o8(0,051) × 16 = 0,816 × công kích gốc`. `OV = 1,5` khi Cuồng Bạo.
  - Hàm boss gây sát thương qua `VrK(…, WV=true, …)`, tức phòng thủ nội.
  - Đạn chung `z2L`: chờ 16 nhịp 0,03125s, bay 20wc3/nhịp (10 m/s), đi 880wc3 (60 nhịp gồm cả 16 nhịp chờ), quét đĩa tròn sau từng bước (`sampleMissileDisc`), vùng trúng tròn bán kính 100wc3, mỗi đạn trúng mỗi địch một lần, kèm phong bế 2s qua `zzj`.
- **Kích hoạt** (`qsjz`, `EVENT_PLAYER_UNIT_ATTACKED`, chỉ đòn đánh thường):
  - Boss vung đòn hoặc bị đánh thường → 0,5s sau `iMchd` ra lệnh `chainlightning` (Điểm), `breathoffrost` (Đường thẳng), `fanofknives` (Tức thì).
  - Lệnh sau đè lệnh trước, nên ưu tiên Tức thì > Đường thẳng > Điểm.
  - `z0O`: 2s sau chiêu Điểm, thử Đường thẳng nếu mục tiêu gần hơn 1000wc3.
- **Khi boss bị sát thương** (mọi nguồn, `bIfx8` → `zqd`, nhánh TAUREN):
  - 30% kiểm tra xa nhà > 4000wc3 (`z84`): dịch về nhà, hồi đầy, mất Cuồng Bạo.
  - 3% ra lệnh `chainlightning` nhắm nguồn sát thương.
  - Máu ≤ 50% → gầm (`RoarCaster`) + Cuồng Bạo `M2Ar`: Endurance Aura 900wc3, +50% tốc chạy, +50% tốc đánh cho đồng minh.
- **Khi quái giết người chơi:** quái hồi thêm 15% máu tối đa; boss lên trên 50% thì mất Cuồng Bạo.

### 8.2 Dữ liệu và luồng build

- **Nguồn dữ liệu.** `tools/extract/data/mob-skill-overrides/<unitId>.json`, mỗi file gồm `abilities.instant|line|point|attack`.
  - Mục dùng hàm chung chỉ ghi `{ fn, feCoef, feSource }`. Hình dạng, VFX và nguồn JASS của hàm ghi một lần trong `tools/extract/data/mob-skill-functions.json` (`template`: `z2L` đạn chung, `area` vùng/đạn riêng, `sect` dùng lại kỹ năng phái qua `sectSkill`).
  - Gắn một hàm cho mọi unit dùng nó: `node tools/extract/src/add-boss-function-to-mob-overrides.mjs <fn>...` (ô đã có thì giữ). Unit gọi một hàm nhiều lần trong cùng ô (ví dụ `zBE` 12 lần lệch 30°) phải ghi góc bằng tay.
  - Mặc định từng ô (ability, hồi chiêu, tầm theo `abilities.json`, model cảnh báo, `feCoef` 16) nằm ở `SLOTS` trong script build.
  - `build-mob-skills.mjs` đọc `game/Content/skills.json` cho `template: sect`: chạy `build-skills.mjs` trước, nếu không bản boss của kỹ năng phái sẽ cũ.
  - Mục viết đầy đủ (như n050) có:
  - `cooldown`, `range`, `targeting`.
  - `warning` (`model`, `anchor`, `face`).
  - `effect`: `branchAnglesDeg` / `lateralOffsets` / `ringRadius`·`ringStartDeg`·`ringStepDeg`·`waves`·`waveInterval`·`delay`.
  - `sweep` (VFX đạn từ người thi triển); `converge: true` (VFX đạn hội tụ).
  - `jass`.
- **Build.** `node tools/extract/src/build-mob-skills.mjs` → `game/Content/mob-skills.json`. Hằng chung của `z2L` (thời gian chờ, tốc bay, quãng đường, bán kính, phong bế, `damageKind: Internal`, `scaleOnBaseAttack`, `travelSpeed`) nằm trong script. Không sửa tay file sinh ra.
- **Core:**
  - `ContentLoader` nạp kỹ năng boss vào `Skills` và đăng ký `MobSkillCatalog`.
  - `BuildMobAi` gắn `MobSkillBrain`.
  - `MobAiController`:
    - Tick kỹ năng trước cổng di chuyển, nên boss bị trói vẫn ra chiêu.
    - `OnAttackedBy` (đòn đánh thường) hẹn lượt ra chiêu.
    - `OnDamagedBy` (mọi sát thương) xử lý Cuồng Bạo và 3% chiêu Điểm.
  - Host gọi `CombatWorld.TryMobCast` (cấp 1, không tốn nội lực, hồi chiêu như người chơi).
  - `BossRageRules` xử lý Cuồng Bạo, hào quang và hồi 15%.
- **Đạn bay dần:** `SkillEffectDef.TravelSpeed`. Đường Line được quét từng nhịp 0,03125s; địch bị trúng khi tâm đạn còn cách nửa bề rộng. Đạn song song lệch 1,5625 m với bán kính 1,5625 m nên một mục tiêu có thể trúng nhiều đạn, giống gốc.
- **Đòn đánh (`attack`).** `MobAiController.Update(…, attackProc)` gọi `MobSkillBrain.OnSwing` ngay khi vung đòn (cả khi bị né), host truyền `CombatWorld.TryMobAttackProc`: không hồi chiêu, không đổi hoạt hoạ Attack, không ngắt lệnh, vùng trúng lấy vị trí mục tiêu lúc vung.
- **Đã port** (36 bộ: instant 12, line 1, point 6, attack 26):
  - n050 Lam Dã Quỷ (`z2i` 12 đạn vòng, `z2g` 7 đạn song song, `z22` 15 đạn hội tụ).
  - `zHW` (attack, 17 unit): DoomDeath tại mục tiêu, 3 nhịp 0,5s bán kính 250wc3, thọ thương 100%/2s, tê liệt 25%/1,5s.
  - `zi2` (attack: n054, n0BQ, n0DF): 3 đạn 0/±15°, 15 m/s, hệ Thủy, tê liệt 15%/2s, mất 10% nội lực.
  - `z26` (attack: n04W, n0BP, n0E7): 1 đạn 7,5 m/s, hệ Thủy, chậm 50%/2s (Aslo −90% tốc chạy, −75% tốc đánh).
  - `zBU` (attack: n0BG, n0CE, n0F0): dùng lại Côn Lôn Thiên Lôi Phù `con_lon_03`, sát thương = FE, bỏ phụ hiệu, nhịp ở 0,2/0,4s.
  - `z2A` (instant, 6 unit): 600wc3 quanh boss, phong bế 3s, chậm 5s, thọ thương 5s, còn 30% sinh lực, không sát thương.
  - `zmQ` (instant, 5 unit): 800wc3 quanh boss, choáng 3s, FE.
  - `zHp` (point, 5 unit): 25 điểm mỗi 0,15s trong ô ±200wc3 quanh mục tiêu, nổ sau 0,5s bán kính 150wc3, tê liệt 50%/2s.
- **Bỏ qua vì trùng kỹ năng phái chưa port** (chỉ `CLTS` là port thật; CBB, DGT, DMAK, MGTC, NDTH, NMK, TLTG, TYVT, VDK là bản `autoDrafted` chưa đối chiếu handler; CBQ, NMD, NDCS, TLTT, VDB, DGC chưa có): `zBE`, `zm8`, `zOo`, `zoV`, `zoi`, `zOT`, `zFA`, `zFZ`, `znm`, `zET`, `zFO`, `zoB`, `zn3`, `zBT`, `zOa`, `zm4`, `zdM`, `zd3`, `znT`, `zcq`, `zm2`, `zm3`, `zBx`, `zOK` và các hàm phái khác trong inventory.
- **Đã đọc, chưa port (thiếu cơ chế):**
  - `zLu`: boss nhảy tới điểm (`Ven`, 1s, cao 300wc3) rồi dậm 350wc3 choáng 3s. Cần nhảy cho quái.
  - `zHT`: đạn dừng ở địch đầu tiên, nổ `zHh` (FE/5) và DoT `zHy` (FE × 0,2, 3s) qua phòng thủ.
  - `zgn`: 800wc3 phòng thủ ngoại, hỗn loạn 5s, kèm `zgO` 5 nhịp FE mỗi 1s qua giáp. DoT của game không qua phòng thủ.
  - `zid`: thiên thạch rơi 0,5625s rồi nổ 160wc3 kèm `zic` (FE/3, 2s).
  - `zo9`: thực chất là Đảo Hải Kích của Dương Gia (phụ hiệu theo cấp của chủ), inventory chưa đánh dấu `sectSkill`.
- **Còn lại:** khoảng 190 hàm riêng của boss. Inventory đếm `uses` theo lượt gọi, không theo unit (`zBE` 39 lượt = 3 unit). Làm từng hàm, ghi nguồn. Hình dạng mới thì thêm trường `SkillEffectDef` kèm test.

### 8.3 Kiểm kê hàm boss và đòn đánh của boss

- `node tools/extract/src/list-boss-skill-functions.mjs` sinh `data/raw/boss-skill-functions.json`: 258 hàm, 162 unit. Mỗi hàm có các unit dùng, ô (`instant`/`line`/`point`/`attack`), hệ số `k` của `FE`, tham số gọi, và kỹ năng phái trùng handler.
- **40 hàm boss chính là handler kỹ năng phái người chơi**, ví dụ `zOo` = Cái Bang Tỏa Hầu Cầm Nã Thủ, `zoV` = Dương Gia Đảo Hải Thương, `zBE` = Võ Đang Thái Ất Tam Thanh Kiếm. Hàm phái nhận thêm tham số sát thương (`DhY`/`FE`); khác 0 thì thay cho sát thương tính từ cấp kỹ năng. Vì vậy:
  - Port phái trước, boss dùng lại định nghĩa kỹ năng đó và chỉ ghi đè sát thương (`0,051 × k × công kích gốc`).
  - Hàm còn lại là hàm riêng của boss: đọc như mục 4.
- **Đòn đánh của boss** (`tUknf`, `EVENT_PLAYER_UNIT_ATTACKED`): boss có ability `OikO` (CREEP_ATTACK_SKILL, 106 unit) mỗi lần vung đòn:
  - Gọi hàm riêng theo unit với `FE = BaseDamage × 0,051 × k`. `OV` được khai báo `1.` và không đổi, nên đòn đánh không nhân Cuồng Bạo. Thường `k = 5`, có nơi 4, 6, 8, 10, 16.
  - `AncientProtectorMissile` (origin) và `GyroCopterMissile` (chest) chỉ có ở vài nhánh gọi thẳng `zq8`: n06W (dùng `fW`, giáp), n04U/n07Z/n0FA, và nhóm n039 (8 unit). Các nhánh `zq8` này không có trong inventory vì không gọi hàm boss riêng. `zq8.json` khai báo 12 đòn trực tiếp: nhóm n039 dùng `WV`, không có VFX; n06W và nhóm n04U dùng `fW` với model gắn trên nạn nhân.
  - Hàm hay gặp nhất là `zHW` (17 unit): DoomDeath tại chỗ mục tiêu, 3 nhịp mỗi 0,5s trong bán kính 250wc3, mỗi nhịp gây `FE`, thọ thương 100%/2s, tê liệt 25%/1,5s.
  - Đã có trong game (mục 8.2).

### 8.4 Quy ước góc (bẫy khi port)

- Góc trong dữ liệu (`branchAnglesDeg`, `ringStartDeg`, VFX `angles`/`startDeg`) là góc WC3: ngược chiều kim đồng hồ nhìn từ trên.
- Trục y của WC3 là −z của thế giới. Core: `DirX = cos a`, `DirZ = −sin a`. VFX (`SkillVfxPlayer.WorldDir`) dùng cùng quy ước.
- Chép thẳng góc từ JASS (`cS + 30`, `30 * Ir`, `A5*(360/n)+30`…), không đổi dấu.

### 8.5 Khác biệt so với người chơi

- Quái không có cấp kỹ năng theo ô; số là hằng hoặc theo độ khó.
- Boss mang `IsBoss`: kháng 90% khống chế, kể cả choáng ngược (mục 3.10, lệch bản gốc theo quyết định của người dùng), không nhận ×1,5 của `zz3`.
- Đòn đánh thường của quái gọi `CombatWorld.ReactToBasicAttack`. Choáng ngược của Huyền Phong (`br6w9`, sự kiện bị công kích nên chỉ đòn đánh thường, đúng gốc) phát sự kiện `Buff` qua mạng. Client hiện `ThunderclapTarget` trên đầu cho mọi buff `stun*`.

## 9. Lệch và câu hỏi còn mở

- **Lõi chiến đấu / kháng khống chế** đã áp dụng (mục 3.10, 3.11). Còn lệch:
  - `B03U` (đích ×1,1 bạo) và `DhN` (bạo cộng hệ số của kỹ năng) chưa có trong game.
  - Khóa `E1` (+60/gân cốt) và `BG` (+20/nội công) trong bảng `cX` chưa rõ nghĩa, chưa port.
  - Kinh mạch ô 15 / ô 30 của nhiều phái trong game không khớp nhánh `Fg==15` / `Fg==30` của JASS (chỉ đã bỏ các dòng đụng bạo/né: phái 7, 8 ô 15; phái 11 ô 30). `BoQuaPhongThuBaoKichPct` không còn tác dụng vì `zql` không có xuyên phòng bạo.
  - Kim Xà: chỉ số từng món, hệ, cường hóa và thưởng bộ đã khớp JASS (`KimXaRule.Modifiers`). Lực chiến: 600 × bậc + 100 × cường hóa mỗi món (`CombatPowerCalculator`).
- **Ô 14 Mật tịch cao cấp** (mục 3.12) đã hoàn thiện cho đủ 19 nhánh phái (gồm `SBP`/`VSv` miễn khống chế khi gồng, tầng phụ `rl[lk]` 1–10 của Mật Tịch Cao Cấp `qL == 2`, vòng đời nhận Sơ Cấp ở mốc 50 Sư Môn `z_2` → lên cấp bằng Tu Chân Yếu Quyết hoặc Nhân Sâm Quả `z_g` → đột phá Cao Cấp `z_i` (xem `MatTichRules`), và các luật riêng `TLTT`, `NMK`, `NMD`, `VDK`, `VDB`, `CBQ`, `CBB`, `DMAK`, `MGTB`, `NDCS`); các phần ngoài phạm vi chiến đấu cơ bản (như phong ấn thi thể thành vật phẩm `Thi Phù`, tiêu hao `Cơ Quan`/`Linh Cổ`, dựng 18 trụ vật lý `zBt`) được ghi rõ trong `sources.unmodeled`.
- **Huyền Phong `br6w9`:** khi máu ≤ 35% và bảng `z7w(qo, lk)` hàng 12 > 0 thì gọi `zdD`: 60 giây +20 tỉ lệ phụ hiệu, +30 giáp, +30 nội phòng. Nguồn của `qo` hàng 12 chưa rõ (có thể là vật phẩm hoặc mật tịch), nên chưa làm.
- **Boss:**
  - Leash 4000wc3 (62,5 m) dịch tức thời (`z84`) đã làm trong `MobAiController.OnDamagedBy`: mỗi lần boss nhận sát thương ngoài tầm này có 30% về chỗ cũ, hồi đầy máu, hết Cuồng Bạo. Leash đi bộ 22 m chỉ áp cho quái thường.
  - Phong bế của đạn boss đi qua `GiveBuff` nên đã chịu kháng khống chế (mục 3.10).
  - Luật né (quyết định của người dùng, áp cho mọi kỹ năng): né thành công thì không sát thương, không mất nội lực / sinh lực (`targetManaLossPct`, `targetHpLossPct`), không nhận buff có lợi, không chạy hiệu ứng con `onHit` (DoT). Debuff (`IsDebuff`, gồm khống chế `hitBuffs`, choáng, đẩy lùi) vẫn dính vì trong JASS `zz?`/`zzy` gọi độc lập với `VrK`. Test: `DodgedHitKeepsHpAndManaButStillTakesDebuffs`.
  - Đòn `statScale: 0` (như `z2A`) vẫn phát `HitEntry` sát thương 0, client có thể hiện số "0".
- **`U7`/`DZ0`** (10% cơ hội tăng sát thương kỹ năng) và **`Xl`** (15%) chưa có StatKey.

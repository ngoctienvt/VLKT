# Lõi chiến đấu theo JASS gốc (né, bạo, tốc đánh, tiềm năng, kháng khống chế)

- **Trạng thái**: đã làm (2026-12-18). Người dùng chốt: quái theo cấp; Kim Xà theo JASS; mọi điểm lạ port y JASS; khởi tạo như gốc: 10 điểm nền mỗi tiềm năng, tẩy điểm không hoàn (đúng `zCW`).
- **Nguồn**: `data/raw/war3map.readable.j`, spec `docs/specs/nguyen-tac-port-ky-nang-tu-map-goc.md` mục 3.9–3.11
- **Mốc test trước khi sửa**: `dotnet test game/Core.Tests` → 400/400 pass (2026-12-18)

## 1. Mục tiêu và tiêu chí xong

- `CombatStats.Compute`, `DamageCalculator`, `CombatWorld.WithControlResist` khớp JASS.
- Toàn bộ dữ liệu né / chính xác / bạo / phòng bạo / tốc đánh về **một thang JASS** (số nguyên thô, như `ED`, `ES`), phần % (`Oc`, `Od`, `On`, `Bj`) tách thành khóa riêng.
- Test cũ (đã viết lại theo mục 5) và test mới đều pass; bảng nhân vật hiển thị số thô và % như bảng gốc (`zbV` dòng 125826).

Không làm: port lại hệ Kim Xà, `U7`/`DZ0`/`Xl`, ô 14 Mật tịch, các khóa `E1`/`BG` trong bảng `cX` (chưa rõ nghĩa).

## 2. Công thức JASS đã đối chiếu lại

| Cơ chế | JASS (dòng) | Ghi chú khi port |
|---|---|---|
| Né `zqc` (105822) | D = `ED`đích×(1+`Oc`đích) − `E6`đánh×(1+`Od`đánh). `random(0,100) < wg`đích → D=0 (không né). D≤0 → 5; ngược lại D·0,1/(D·0,1+500)·100; **nếu > 40+`Dtc` thì = 40**, < 5 thì = 5 | `wg` đọc ở **bên bị đánh** (xem câu hỏi 4) |
| Bạo `zql` (105792) | C = `ES`×(1+`On`) − `E8`đích×(1+`Bj`đích); đích có `B03U` → ×1,1; C≤0 → 5; ngược lại C·0,05/(C·0,05+30)·100; > 40+`DPZ` → 40; < 5 → 5; trúng nếu `random < C + Dhp` (`Dhp` = bạo cộng thêm của kỹ năng) | |
| Hệ số bạo `zqF` (105811) | `E7` − `EV`đích, kẹp 1,3–4; sát thương × (`DhN` + zqF) | game đang `max(1,1, …)` không trần |
| Áp dụng (106125) | Mọi sự kiện sát thương (đánh thường và `VrK`), trừ khi cờ kỹ năng tắt (`Dha`/`Dhb`); bạo trước, né sau | game đang lăn trên mọi đòn không phải độc: giữ |
| Tốc đánh `z8X` (40405) | `Bf` ≤ 400; hồi chiêu đánh = `R2I(500 − Bf)` × 0,005 s | chỉ cho anh hùng; quái giữ cooldown của unit-type |
| `z8t` Sức mạnh | +2 công kích ngoại/điểm (phái 9, 11: +1; 12: 0); +1 `Bl` (hồi máu/5s)/điểm | |
| `z8k` Gân cốt | +30 `EL`/điểm (phái 5: 40); `BJ` +0,01 mỗi 24 điểm | `BJ` = `GiamStPhaiChiuPct` |
| `z8Y` Nội công | +10 nội lực, +2 công kích nội (phái 2: 3), +0,3 `BK`/điểm | |
| `z8Z` Thân pháp | `Bf` += `R2I(400·0,06TP/(0,06TP+50))`; +1 `E6` (phái 4: 3); +1 `ED` (phái 8: 3) | |
| Khởi tạo anh hùng (84365) | `EL` 100, 10 điểm mỗi tiềm năng, `E7` 1,5, `E6` 100 | câu hỏi 1 |
| Quái thường `z85` (40966) | `ED` 6·lv, `E6` 4·lv, `E8` lv, `EV`/`EE`/`Ed`/`Em`/`EB` (lv/4)% | |
| Quái boss (40876, `z8T`) | `ED`=`E6`= 6·lv + 180·cs; `E8` lv + 25·cs; `EV` + 5 giảm thời gian = (lv/2 + 15·cs)%; chuyển sinh thêm `E6`/`ED` +200, `ES` +40, `E7` +0,25, `E8` +40, `EV` +0,1 mỗi bậc; cs ≥ 8: `E8` +120, `EV` +0,15 | |
| Khống chế `zz?` | thời gian / (1 + giảm riêng + `OH`), đơn vị 0,1s, kẹp 0,1–10s (choáng, tê liệt, chậm) hoặc 0,1–5s (điểm huyệt, thọ thương); hỗn loạn không kẹp. Tỉ lệ / (1 + giảm tỉ lệ riêng + `Xz`). Miễn khi `random < fT`, boss, `MW`/`aW`/`WH` | |

Hiển thị gốc (`zbV`): "Né tránh: 550 (x%)" — số thô và % theo đường cong (không kẹp) so với nhân vật đang xem.

## 3. Truy nguồn dữ liệu đang lệch thang

| Nơi | Hiện tại | Đổi thành | Nguồn |
|---|---|---|---|
| `orig_*` items, kỹ năng (`ChinhXac 70+30/lv`, `TocDanh 18+2/lv`), `CoopDungeonMechanics` ±500/±60 | đã là thang JASS | giữ | |
| Kinh mạch `nham_12` ChinhXac 0,075/lv | phân số | `ChinhXac` 75/lv | 109206 `E6 75` |
| `doc_3` BaoKich 0,03/lv | phân số | `BaoKich` 30/lv | `ES 30` |
| `doc_4` PhongThuBaoKich 0,02/lv | phân số | 20/lv | `E8 20` |
| `doc_11` NeTranh 0,06/lv | phân số | 60/lv | `ED 60` |
| `nham_15` phái 6 BaoKich 0,05/lv | phân số | **`BaoKichPct`** (`On`) 0,05/lv | 109214 |
| `nham_15` phái 8 NeTranh 0,01/lv | không có nguồn | bỏ; JASS thêm ability `XQX4` (Thể Vân Tung) → "chưa xác định" | 109217 |
| `doi_9` ChinhXac 0,06/lv | phân số | **`ChinhXacPct`** (`Od`) | 109284 |
| Chuyển sinh Long ChinhXac 0,06+0,04·CS | phân số | **`ChinhXacPct`** | 91110 |
| Kim Xà giày NeTranh 0,02·tier, huy chương BaoKich 0,02·tier | không khớp JASS | câu hỏi 3 | JASS: `ES` 28·tier + 10·cường hóa (43184, tùy hệ) |
| Mặc định `NeTranh`/`BaoKich` = 0,05, `MobCatalogEntry` (CoopNetworkManager.cs:28–32), base người chơi (:886), `DebugLoadout` BaoKich 0,30 | phân số | 0 (sàn 5% đã nằm trong công thức) | |
| `BoQuaNeTranhPct` (`nham_15` phái 7 0,15/lv) | thuộc người đánh, phân số | câu hỏi 4 | `wg` thang 0–100 |

Sửa ở bộ sinh (`tools/extract/src/generate-content.mjs`, overrides) rồi build lại; không sửa tay `items.json`/`skills.json`.

## 4. Các bước

1. **StatKey mới** (`StatsAndFormulas.cs`, `StatLabels.cs`): `NeTranhPct` (`Oc`), `ChinhXacPct` (`Od`), `BaoKichPct` (`On`), `PhongThuBaoKichPct` (`Bj`); giảm thời gian `StunDurationReducePct`, `SealDurationReducePct`, `ConfuseDurationReducePct`, `ControlDurationReducePct` (`OH`); giảm tỉ lệ sáu loại + `ControlRateReducePct` (`Xz`); `ControlImmunePct` (`fT`), `SlowImmunePct` (`MW`), `SealImmunePct` (`aW`), `ConfuseImmunePct` (`WH`). Tách `StatsAndFormulas.cs` (451 dòng) thành `CombatStats.cs` + `DamageCalculator.cs` + `JassCombatCurves.cs` (đường cong né/bạo/tốc đánh, hàm thuần để test).
2. **`CombatStats.Compute`**: công thức tiềm năng theo bảng mục 2 (bỏ HP từ Sức mạnh, phòng thủ từ Gân cốt/Nội công, bạo/né/chính xác phân số từ Thân pháp); `TocDanh` += đường cong `Bf`, trần 400; thêm `AttackCooldownSeconds = R2I(500 − Bf) × 0,005`. Giữ `TocDanhPct` (Cuồng Bạo boss) nhân trên `Bf`.
3. **`SectPotentialRules`**: không đổi dữ liệu (đã là phần chênh với JASS mặc định); thêm test mỗi phái 3, 5, 7, 9, 11, 12, 14, 15, 16, 19 khẳng định tổng mỗi điểm (ví dụ NDTH Sức mạnh → ngoại công 0/điểm, CBB 1/điểm, NMK Gân cốt → 40 HP/điểm).
4. **`DamageCalculator`**: né `zqc`, bạo `zql` (+ `Dhp` nếu có), hệ số bạo `zqF` (câu hỏi 4), đúng thứ tự JASS.
5. **Tốc đánh**: người chơi (`CoopNetworkManager.cs:474`) dùng `AttackCooldownSeconds`; quái (`DungeonsAndProgression.cs:760`, `:415`, `CoopDungeonMechanics.cs:1102`) dùng thẳng `AttackCooldown` của catalog, chia cho (1 + `TocDanhPct`).
6. **Chỉ số quái theo cấp** (câu hỏi 2): hàm `MobJassStats.Apply(stats, level, cs, isBoss)` gọi ở mọi chỗ dựng quái trong `game/Net`.
7. **Khống chế**: thay `WithControlResist` bằng `ControlResistRules.Resolve(victim, def, baseRatePct, rng)` → null (miễn / trượt) hoặc buff đã đổi thời gian. Gọi ở `GiveBuff`, `StunBuff`, `AttackedReactionRules`, đạn boss phong bế (spec §9). `BuffDefinition` thêm `ControlRatePct` (mặc định 100).
8. **Dữ liệu**: sửa bộ sinh theo mục 3, build lại `items.json`/`skills.json`/`sects.json`.
9. **UI** (`CharacterWindow.cs:148–156`, `StatLabels.Delta`): hiện số thô; % tính theo đường cong so với một mục tiêu chuẩn (0 phòng thủ) như `zbV`. Bỏ ngoại lệ "BaoKich/NeTranh là %" trong `Delta`.
10. Cập nhật spec 3.10/3.11/§9 sang "đã áp dụng".

## 5. Test

**Test cũ phải viết lại** (giá trị mới lấy từ JASS):
- `CoreTests.cs:53–54` `EffectiveAttacksPerSecond == 2.0` → `AttackCooldownSeconds == 0,5` khi `Bf` ≥ 400.
- `BossRageAndMobAiTests.cs:30` TocDanh 150 → cooldown quái × 1/(1+0,5).
- `CoreTests.cs:628` `Delta(BaoKich, 0.05) == "+5%"` → số thô "+50".
- `CombatTestKit`, `CoreTests:26–27,43`, `PlayerDeathTests:125`, `ConLonSkillRulesTests:96–122`: đổi `NeTranh/BaoKich` = 0 hoặc giá trị thô; ý nghĩa test giữ nguyên.
- `KinhMachTests` nếu khẳng định giá trị phân số của các mạch ở mục 3.

**Test mới**:
- Đường cong né/bạo: D ≤ 0 → 5%; D = 500 → 50/(550)·… tính tay; trần nâng; `wg`; `B03U` không có trong game nên bỏ qua.
- Golden: anh hùng mới (10/10/10/10, phái mặc định) → HP 400, MP 100, ngoại 20, nội 20, `E6` 110, `ED` 10, `Bf` 4, cooldown 2,48s. Quái thường cấp 50 → `ED` 300, `E6` 200, `E8` 50.
- Tiềm năng theo phái (bước 3).
- Khống chế: mỗi loại thời gian/tỉ lệ/kẹp; `fT` = 100 → miễn; boss miễn; hỗn loạn không kẹp.

Chạy `dotnet test game/Core.Tests` và `castall-smoke` cho một phái.

## 6. Câu hỏi cân bằng cho người dùng

1. **Khởi tạo anh hùng**: JASS cho sẵn 10 điểm mỗi tiềm năng, `E6` 100, `EL` 100. Đề xuất: cộng ngầm 10 vào tiềm năng hiệu lực trong `Compute` (không đổi save cũ), base `MaxHp` 100, `MaxMp` 0, `ChinhXac` 100, hiển thị tiềm năng đã gồm 10.
2. **Quái**: đề xuất áp né/chính xác/phòng bạo/giảm khống chế theo cấp (`z85`, khối boss) thay cho mặc định 0,05.
3. **Kim Xà**: không khớp JASS. Đề xuất bỏ hai dòng NeTranh/BaoKich phân số; ghi "chưa xác định" chờ port hệ Kim Xà.
4. **Điểm lạ của JASS** (port y nguyên hay sửa): hệ số bạo `zqF` 1,3–4; `wg` đọc ở bên bị đánh; vượt trần nâng thì rơi về 40; boss miễn mọi khống chế.

## 7. Rủi ro

- Sức mạnh nhân vật đổi mạnh (bỏ HP từ Sức mạnh, phòng thủ từ tiềm năng): quái sớm có thể khó hơn. Kiểm bằng golden test và chơi thử.
- Khống chế 100% trước đây nay có thể trượt khi đích có giảm tỉ lệ.
- Cùng thư mục với phiên khác: chỉ sửa các file kể trên.

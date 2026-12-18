---
status: superseded
superseded_by: ../261217-1421-godot-vlkt-remake/plan.md
created: 2026-12-17
updated: 2026-12-17
---

# Làm lại toàn bộ "Võ Lâm Kỳ Truyện 2.396" trên Three.js

## Mục tiêu
Một bản game chạy bằng engine tự viết (TypeScript + three.js), chơi co-op với bạn bè qua **Radmin VPN**, với **cơ chế giống map gốc**: boss, kỹ năng, phó bản, đồ, lưu nhân vật. Đồ hoạ nâng cấp so với WC3.

Cách làm: **chạy chính script gốc `war3map.j`** trên một engine giả lập Warcraft III, thay vì viết lại gameplay bằng tay. Script là nguồn sự thật về cơ chế; engine chỉ cần làm đúng ngữ nghĩa các lệnh nội bộ (native) và kỹ năng gốc.

**Non-goals:** chơi qua internet công khai/matchmaking, chống gian lận, editor map, tối ưu cho map WC3 khác, phát hành public (asset Blizzard + model từ game khác chỉ dùng riêng trong nhóm).

Trong lúc làm, nhóm vẫn chơi bản gốc trên WC3 1.31.1 qua Radmin (LAN) bình thường.

## Dữ liệu nguồn (đã khảo sát)
| Thứ | Kết quả |
|---|---|
| Map | `VLKT v2.396.w3x`, bản protect (bản gốc đã mất), w3i v28 ≈ 1.31. Đọc bằng `@wowserhq/stormjs` |
| WC3 | 1.31.1 build 12164, CASC, `D:\Downloads\FullW3Upload\Warcraft III` — cùng phiên bản map. Đọc bằng `@jamiephan/casclib`. Có `common.j` (1.476 native), `blizzard.j` |
| Địa hình | 480×480 ô, nhiều khu tách rời ([minimap-reference.png](minimap-reference.png)) |
| Doodad | ~14k hiển thị / 474 loại — **100%** có model (w3x + CASC) |
| Unit | 1.499 loại trong `Units\*.slk` nhúng; model 965/975. Không có `war3mapUnits.doo` → script tạo hết |
| Script | ~147k dòng, 6.937 hàm, 732 trigger, đã obfuscate (tên biến rác, id dạng `$6E7A696E`) |
| Native dùng | 408/1.476 + 28 hàm BJ. Nhiều nhất: `SaveInteger` 2088, `I2S` 1758, `StringHash` 606, `GetRandom*` ~918, `AddSpecialEffect` 495, `GroupEnumUnitsInRange` 417 |
| Kỹ năng | 2.101 kỹ năng trên 365 loại gốc thực sự dùng; 132 loại phủ 90% mức dùng. Top: `AIat`, `ANcl` (channel, script điều khiển), `Avul`, `Aspb` (spellbook), `AInv`, `Abli`, `Aloc` |
| `GetLocalPlayer` | 370 khối `if`, chỉ đụng UI/camera/chọn unit/đọc hashtable → **mô hình lockstep phù hợp** |
| Coroutine | `TriggerSleepAction` 7, `ExecuteFunc` 273 |
| UI custom | `BlzGetFrameByName` 91, `BlzFrameSetVisible` 254; 4 file TOC + FDF có trong w3x |
| Lưu nhân vật | Kiểu Preload: `PreloadGenEnd` ghi file, `Preloader` đọc, có "KEY PASS"; thêm `InitGameCache`. Máy này chưa có file save trong `Documents\Warcraft III\CustomMapData` |

## Kiến trúc
```
packages/
  extract/   # Node: w3x + CASC + data pack → data/ (JSON, bin, PNG/KTX2, glTF, FDF)
  jass/      # parser + transpiler JASS → JS (generator cho hàm có thể "ngủ")
  engine/    # mô phỏng headless, tất định: handle, trigger, timer, unit, order, pathing,
             # combat, buff, kỹ năng, item, hashtable, gamecache, preload
  render/    # three.js: map, doodad, unit, effect, đồ hoạ nâng cấp
  ui/        # HUD kiểu WC3 + giả lập FDF frame
  net/       # lockstep qua WebSocket (host = 1 máy trong Radmin)
  app/       # Electron: gói tất cả, cùng 1 bản cho mọi người
data/        # output của extract (gitignore)
```

Nguyên tắc cốt lõi:
- **Lockstep tất định** giống WC3: mọi máy chạy cùng mô phỏng, chỉ gửi lệnh người chơi. Tick cố định, không dùng `Math.sin/cos/atan2/random` trong engine (tự port bản tất định), 1 PRNG có seed, checksum trạng thái mỗi N tick để phát hiện lệch.
- **Ngữ nghĩa JASS chính xác**: `integer` 32-bit tràn (`|0`, `Math.imul`), `real` single-precision (`Math.fround`), `StringHash` đúng thuật toán của game — save code và hashtable phụ thuộc vào chúng.
- **Native sinh tự động** từ `common.j` 1.31.1; native chưa làm thì ghi log + số lần gọi. Log này là thước đo tiến độ: làm native theo tần suất gọi thực tế.
- **Engine tách khỏi render**: engine chạy được headless trong Node (test, replay, tìm lệch); render chỉ đọc trạng thái.
- **Tham khảo hành vi**: Warsmash (engine WC3 mã nguồn mở), `mdx-m3-viewer` (render map). Kiểm tra license trước khi port code.

## Lộ trình
### Track A — Engine (rủi ro cao nhất, làm trước)
| # | Phase | Kết quả |
|---|---|---|
| A1 | [JASS transpiler + runtime](phase-a1-jass-transpiler-runtime.md) | `main()` chạy headless không crash; log native |
| A2 | [Lõi mô phỏng](phase-a2-core-simulation.md) | Unit, order, pathing `wpm`, combat, buff, timer, group, event |
| A3 | [Kỹ năng gốc theo thứ hạng](phase-a3-base-abilities.md) | 365 loại, ưu tiên top 132 |
| A4 | [Item, hero, kho đồ](phase-a4-items-heroes.md) | Item, chỉ số hero, lên cấp, túi đồ |
| A5 | [Lưu / tải nhân vật](phase-a5-save-load.md) | Giả lập Preload/gamecache; tương thích file save cũ |

### Track B — Render (song song với A)
| # | Phase | Kết quả |
|---|---|---|
| B0 | [Trích xuất asset](phase-00-asset-extraction.md) | Dữ liệu cho cả engine và render |
| B1 | [Địa hình thô](phase-01-terrain-heightmap.md) | Heightmap theo chunk |
| B2 | [Texture nền](phase-02-terrain-texturing.md) | Blend tile như WC3 |
| B3 | [Vách đá & nước](phase-03-cliffs-water.md) | Cliff, ramp, nước |
| B4 | [Doodad](phase-04-doodads.md) | InstancedMesh, ~14k |
| B5 | [Camera & điều khiển](phase-05-camera-navigation.md) | Camera RPG, chọn unit, ra lệnh vào engine |
| B6 | [Unit, hoạt ảnh, hiệu ứng](phase-06-units-animation-effects.md) | Model unit + anim, particle/ribbon từ MDX, effect của script |
| B7 | [Nâng cấp đồ hoạ](phase-b7-graphics-upgrade.md) | Bóng thật, ánh sáng, nước, cỏ, post-processing |

### Track C — UI và mạng
| # | Phase | Kết quả |
|---|---|---|
| C1 | [HUD + FDF frame](phase-c1-hud-fdf-ui.md) | Thanh lệnh, túi đồ, tooltip, chat, text tag, dialog, frame custom của map |
| C2 | [Lockstep qua Radmin](phase-c2-lockstep-netcode.md) | Host/join theo IP Radmin, đồng bộ, phát hiện lệch |
| C3 | [Đóng gói Electron](phase-c3-electron-packaging.md) | 1 bản cài giống nhau cho cả nhóm |

### Mốc
| Mốc | Định nghĩa "xong" | Phase cần |
|---|---|---|
| M1 | Script chạy headless, NPC/quái đứng đúng chỗ, xem được trong viewer | A1, B0–B4, một phần A2/B6 |
| M2 | Chơi solo: 1 thành + 1 bãi train (đi lại, đánh quái, nhặt đồ, nhận nhiệm vụ) | A2, A3 (top), A4, B5, B6, C1 |
| M3 | Co-op 2 người qua Radmin, chơi 1 giờ không lệch | C2, C3 |
| M4 | 1 phó bản + boss giống bản gốc | A3 mở rộng |
| M5 | Toàn bộ nội dung, lưu/tải nhân vật, đồ hoạ nâng cấp | A5, B7, phần còn lại |

## Tiêu chí chấp nhận
- **Chuẩn so sánh ("oracle")**: bạn quay video/ghi lại tình huống trong bản gốc WC3 1.31.1 (boss, kỹ năng, phó bản, số sát thương). Mỗi mốc đối chiếu với các bản ghi này; "giống" nghĩa là khớp bản ghi.
- Log native chưa làm = 0 lần gọi trong các tình huống của mốc.
- Co-op: checksum khớp suốt phiên; độ trễ lệnh < 150 ms qua Radmin.
- ≥ 60 FPS ở khu đông nhất trên máy tầm trung (mức đồ hoạ cao có thể thấp hơn).

## Rủi ro chính
1. **Khối lượng**: dự án nhiều tháng. Giảm rủi ro bằng mốc nhỏ và ưu tiên theo tần suất dùng thực tế.
2. **Chi tiết hành vi kỹ năng gốc** (thời gian, công thức, thứ tự sự kiện) không có tài liệu chính thức → dựa Warsmash, wiki, và bản ghi oracle.
3. **Lệch lockstep** do float/thứ tự duyệt → math tất định, checksum, replay để tìm tick lệch.
4. **Script obfuscate**: tên vô nghĩa → debug khó; duy trì "bản đồ tên" đặt lại tên dần khi hiểu từng hàm.
5. **Lưu nhân vật**: tương thích file save cũ đòi hỏi `StringHash`/số học khớp tuyệt đối.
6. Asset Blizzard và model từ game khác: chỉ dùng trong nhóm.

## Câu hỏi chưa giải quyết
1. Bạn bè có file save nhân vật cũ (`Documents\Warcraft III\CustomMapData\...`) cần giữ không? Nếu có, gửi 1–2 file làm mẫu cho A5.
2. Nhóm chơi bao nhiêu người cùng lúc?
3. Máy yếu nhất trong nhóm cấu hình thế nào (để chọn mức đồ hoạ mặc định)?

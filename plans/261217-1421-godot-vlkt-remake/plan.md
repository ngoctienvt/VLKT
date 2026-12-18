---
status: completed
created: 2026-12-17
supersedes: ../261217-1355-threejs-map-rebuild/plan.md
---

# Remake "Võ Lâm Kỳ Truyện" thành game riêng trên Godot 4.7 (C#)

## Kết luận brainstorm
| Câu hỏi | Chọn | Lý do chính |
|---|---|---|
| Hướng tiếp cận | **Port thành game riêng, data-driven** — không giả lập Warcraft III | Gameplay nằm trong dữ liệu + code sạch, dễ phát triển tiếp. Script gốc và wiki chỉ là **tài liệu đặc tả**, không phải code chạy |
| Engine | **Godot 4.7.2 (.NET)** thay vì three.js | Có sẵn editor (đặt NPC, dựng khu mới), animation, particle, navigation, multiplayer ENet, xuất 1 file exe cho bạn bè, đồ hoạ Forward+ (bóng, SSAO, volumetric fog, SDFGI) = nâng cấp đồ hoạ gần như miễn phí. Chơi qua Radmin nên không cần chạy trên web |
| Ngôn ngữ | **C#** (.NET 8/10 đã cài) | Codebase lớn (10 môn phái, 15 phụ bản, ~20 hệ thống) cần kiểu tĩnh, refactor an toàn, unit test, AI hỗ trợ code tốt. Logic game tách thành thư viện C# thuần chạy được không cần Godot |
| Mạng | **Host-authoritative** qua Godot ENet, host = 1 máy trong Radmin | Đơn giản hơn lockstep nhiều, không sợ lệch, dễ thêm tính năng. Co-op bạn bè nên không cần chống gian lận |
| Lưu nhân vật | JSON trên máy host (có backup, có version) | Dễ đọc, dễ sửa, dễ migrate khi thêm tính năng |
| Quyết định của bạn (2026-12-17) | Tối đa **4 người**; điều khiển **kiểu Warcraft III**; **giữ nguyên số liệu gốc** (chưa cân bằng lại); làm nội dung **tuần tự theo cấp chuyển sinh từ thấp lên cao**; **đồ hoạ tốt nhất có thể**, không giới hạn bởi máy yếu; **chọn môn phái lúc tạo nhân vật** |
| Độ giống bản gốc | Giống **về nội dung và cảm giác** (khu vực, NPC, quái, boss, kỹ năng, phó bản, phần thưởng, chỉ số) | Không cần giống từng mili-giây của engine WC3. Số liệu lấy từ dữ liệu map; cơ chế lấy từ wiki + đọc script + video |

Bỏ hẳn: transpile JASS để chạy, giả lập 408 native, giả lập 365 kỹ năng gốc, lockstep, Electron, three.js.

## Nguồn đặc tả (đã có)
1. **Dữ liệu map** (đọc tự động, đã kiểm chứng): địa hình 480×480, ~14k doodad (100% có model), 1.499 loại unit (model 965/975), 2.101 kỹ năng + tooltip, item, tên/mô tả tiếng Việt trong `CampaignUnitStrings.txt` v.v. Asset gốc từ WC3 1.31.1 (CASC) ở `D:\Downloads\FullW3Upload\Warcraft III`.
2. **Wiki VLKT** — 63 trang đã tải về [reference/wiki/](../../reference/wiki/) (~155k ký tự + 1.492 ảnh): cẩm nang, 14 tính năng (nhân vật, chuyển sinh, trang bị, kim xà, mật tịch, đồng hành, kỹ năng sống, thú cưỡi, bang hội, danh hiệu, dược phẩm, kinh mạch, hoá cảnh...), 10 hoạt động, 15 phụ bản, 10 môn phái. Đây là **đặc tả chức năng** chính.
3. **Script `war3map.j`** (147k dòng, obfuscate): nguồn cho chi tiết wiki không ghi (công thức, tỉ lệ rơi, thời gian, kịch bản boss). Chuỗi tiếng Việt gần như không có trong script (protector giấu), nhưng id unit/item/kỹ năng thay được bằng tên từ SLK → đọc được theo ngữ cảnh.
4. **Video/ghi chú khi chơi bản gốc** của nhóm — dùng đối chiếu.

## Kiến trúc
```
tools/                     # Node/TS — chạy offline
  extract/                 # w3x + CASC → data/raw (JSON, PNG, glTF)
  script-analysis/         # deobfuscate, call graph, cụm trigger, dump spawn
game/                      # Godot 4.7 project (C#)
  Core/                    # thư viện C# thuần: stats, combat, skill, buff, item,
                           #   quest, dungeon, save — có unit test, không phụ thuộc Godot
  Content/                 # dữ liệu game (JSON/.tres): unit, skill, item, drop, NPC,
                           #   khu vực, phụ bản — người sửa nội dung chỉ đụng chỗ này
  World/                   # terrain, doodad, zone scene (sinh từ data/raw, chỉnh tay được)
  Net/                     # host/join, đồng bộ entity, RPC lệnh
  UI/                      # HUD, túi đồ, kỹ năng (K), nhân vật (B), shop, hội thoại
  Presentation/            # model, animation, VFX, camera, âm thanh
reference/wiki/            # wiki đã tải
docs/specs/                # đặc tả từng hệ thống/phụ bản (wiki + script + video)
```

Nguyên tắc:
- **Nội dung là dữ liệu**: thêm quái/đồ/kỹ năng/phụ bản = thêm file trong `Content/`, không sửa engine.
- **Kỹ năng = tổ hợp hiệu ứng** (sát thương ngoại/nội, buff, debuff, projectile, vùng, triệu hồi, dịch chuyển...) mô tả bằng dữ liệu; boss/phụ bản đặc biệt dùng script C# nhỏ gắn vào (hook).
- **Core tách khỏi Godot** để test nhanh và để server headless chạy cùng code.
- **Mỗi hệ thống có file đặc tả** trong `docs/specs/` trước khi code: wiki → bổ sung số liệu từ script → câu hỏi còn mở.

## Lộ trình
| # | Phase | Kết quả | Phụ thuộc |
|---|---|---|---|
| 0 | [Spike kiểm chứng](phase-00-spikes.md) | 4 thử nghiệm nhỏ trả lời rủi ro lớn nhất; chốt kiến trúc | — |
| 1 | [Pipeline trích xuất](phase-01-extraction-pipeline.md) | `data/raw`: terrain, doodad, unit/item/skill JSON, glTF + PNG | 0 |
| 2 | [Bộ phân tích script + kho nội dung](phase-02-script-analysis-content-inventory.md) | Script đọc được, dump spawn, danh mục nội dung từ wiki, đặc tả mẫu | 0 |
| 3 | [Thế giới trong Godot](phase-03-world-in-godot.md) | Toàn map: địa hình, vách, nước, doodad, NPC/quái đứng đúng chỗ | 1, 2 |
| 4 | [Game Core](phase-04-game-core.md) | Thuộc tính, combat, kỹ năng/buff, item, NPC/quest, save | 2 |
| 5 | [Co-op qua Radmin](phase-05-coop-networking.md) | Host/join, đồng bộ, save trên host | 4 |
| 6 | [Vertical slice](phase-06-vertical-slice.md) | Biện Kinh + 1 bãi train + 1 môn phái, chơi 2 người | 3, 4, 5 |
| 7 | [Các đợt nội dung theo chuyển sinh](phase-07-content-waves.md) | Bậc 0 → chuyển sinh 12: môn phái, phụ bản, hệ thống, hoạt động | 6 |
| 8 | [Nâng cấp đồ hoạ](phase-08-graphics-upgrade.md) | Ánh sáng, bóng, nước, cỏ, hậu kỳ, VFX đẹp hơn | 3 (làm dần) |

### Mốc
| Mốc | Xong khi | Thô (làm bán thời gian, có AI hỗ trợ) |
|---|---|---|
| M0 | 4 spike đạt → chốt | 1–2 tuần |
| M1 | Đi lại trong toàn map 3D trên Godot, NPC/quái đứng đúng chỗ | +3–5 tuần |
| M2 | Vertical slice chơi co-op 2 người qua Radmin, có save | +6–10 tuần |
| M3 | Bậc 0 hoàn chỉnh (cấp 1–100): 10 môn phái, Tàng Kiếm, Thái Hư, Mật Thất Sư Môn, boss thế giới, nhiệm vụ | +3–5 tháng |
| M4+ | Mỗi bậc chuyển sinh tiếp theo (CS1 → CS12) là 1 mốc, chơi được ngay khi xong | ~2–6 tuần/bậc |

Từ M2 trở đi nhóm đã chơi được bản mới và nội dung tăng dần.

## Tiêu chí chấp nhận
- Mỗi tính năng trong danh mục nội dung (phase 2) có trạng thái: đặc tả → code → đối chiếu bản gốc → xong.
- Số liệu (chỉ số unit, item, kỹ năng) sinh từ dữ liệu map, không gõ tay.
- Thêm một con quái/món đồ mới chỉ cần sửa `Content/`, không build lại code.
- Co-op 4 người qua Radmin chơi 2 giờ không lỗi đồng bộ; save không mất dữ liệu.
- Số liệu (chỉ số, sát thương, thời gian hồi, tỉ lệ rơi) khớp bản gốc.
- Đồ hoạ: mặc định mức cao nhất; ≥ 60 FPS trên RTX 3060 ở khu đông nhất với 4 người.

## Rủi ro chính
1. **Khối lượng nội dung rất lớn** (10 môn phái × nhiều nhánh, 15 phụ bản, ~20 hệ thống) → danh mục nội dung + làm theo đợt, ưu tiên thứ nhóm hay chơi.
2. **MDX → glTF**: animation xương chuyển được; particle/ribbon/geoset-alpha không có trong glTF → xuất kèm file JSON và dựng lại bằng `GPUParticles3D`/shader. Kiểm chứng ở spike.
3. **Chi tiết cơ chế** wiki không ghi (công thức, tỉ lệ) → đọc script bằng bộ phân tích; chỗ không chắc ghi vào đặc tả và hỏi nhóm.
4. **Địa hình vách đá WC3** khó chuyển sang terrain heightmap thuần → sinh mesh địa hình (gồm vách) theo chunk từ dữ liệu w3e; muốn chỉnh tay sau này thì chuyển dần sang Terrain3D.
5. Asset Blizzard + model từ game khác: chỉ dùng trong nhóm, không phát hành.

## Câu hỏi chưa giải quyết
1. Điều kiện mở chính xác của Mật Tịch Giang Hồ, Hoạt Bát, Trồng Cây, Yến Tiệc Bang Hội, Tài Nguyên Chiến và "lực chiến" từng cấp Kim Xà: wiki không ghi, sẽ tra trong script ở phase 2.

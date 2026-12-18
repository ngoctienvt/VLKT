# Báo cáo cuối: VFX & combat rework (10 phái)

## Kết quả
- `dotnet test game/Core.Tests`: **339 pass / 0 fail**.
- `/castall all` (headless, 10 phái): **104/104 kỹ năng có hiệu lực**, 104 sự kiện cast, 62 model VFX nạp, 0 thiếu.
- Gate co-op: host + client thật (2 tiến trình Godot): client nhận 10 cast, 55 hit. Client gửi sai `ProtocolVersion` bị host từ chối (`rejected=True`).
- Perf (cửa sổ thật, RTX 3060): 4 nhân vật spam Trấn Phái 30s, 1218 hiệu ứng sinh ra: **FPS min 47 / avg 55**, đèn tối đa 6.
- Windowed `castall con_lon,thieu_lam` lúc đầu fail 3 kỹ năng (do dummy chết trong chế độ có hiệu ứng); đã sửa dummy HP 1e12, bản headless cuối pass hết. Windowed đầy đủ chưa chạy lại sau sửa.

## Lệnh đã chạy
- `dotnet test game/Core.Tests`, `dotnet build game/VLKT.csproj`
- `Godot --headless --path game -- castall-smoke sects=all`
- `... castall-smoke sects=con_lon realtime startat=40` (host) + `... join-smoke secs=70` (client), và `join-smoke bad-protocol`
- `... --path game -- castall-smoke stress startat=6` (cửa sổ thật, đo FPS)
- `node tools/extract/src/{dump-skill-sources,extract-skill-models,draft-sect-overrides,build-skills,bind-skill-audio,write-skill-docs}.mjs`

## Đã làm
Schema kỹ năng mới; Côn Lôn truy vết tay từ handler JASS; lõi combat (`CombatWorld`) + sự kiện mạng, `ProtocolVersion=3`; VFX runtime (model gốc, fallback procedural, giới hạn 80 hiệu ứng/6 đèn); test mode `/test /dummies /castall /reset /stress`; roster 14 ô/phái khớp map gốc (Trấn Phái ô 13, phím, tiên quyết) kèm migration save (`SkillIdMigration`); docs `docs/specs/vfx-skill-table.md` và `docs/specs/monphai-thieulam.md` (sinh tự động).

## Số liệu chưa truy vết được / hạn chế
- Chỉ **Côn Lôn** truy vết từng handler. 9 phái còn lại là bản nháp tự động (`autoDrafted`): mana, hồi chiêu, yêu cầu học chính xác từ JASS; sát thương/bán kính/số đợt lấy từ bảng `znr` + mô tả, một phần là heuristic. Cần đối chiếu tay theo bảng docs.
- Nhiều kỹ năng Ngũ Độc (4), Thuý Yên (1), Võ Đang (1) không tìm được sát thương trong dữ liệu (ghi `note`).
- Passive chưa mô hình hoá: nhiều khoá `z8m` (OL, Oz, Ed, Em, wB...) ghi vào `sources.unmodeled`; ~14 passive không có chỉ số nào.
- Kỹ năng orb/autocast-khi-đánh được mô hình như cast có mục tiêu. Hiệu ứng Côn Lôn ô 12 (giảm ngũ hành 10%, choáng kẻ đánh) và slow khi proc chưa có.
- Ô 14 mỗi phái bị loại (map gốc không có đường học). Yêu cầu vật phẩm "Bảo Điển Trấn Phái" chưa mô phỏng.
- Người vào muộn không nhận snapshot buff/bẫy/triệu hồi đang chạy.
- Phụ phái bỏ qua theo quyết định: TLVT, TLTT, DGC, NMD...
- Perf chỉ đo Côn Lôn 4 người; chưa đo mọi phái. Headless không có FPS/ảnh.
- Còn chú thích cũ "54" ở `extract-map-spawns.mjs:6` và `CoopNetworkManager.cs:182`; `audit-and-fix-skills.mjs` cũ không được chạy (sẽ ghi đè dữ liệu mới); `tools/scripts/_t1.mjs` là file nháp.
- Dự án không phải git repo nên không commit.

## Câu hỏi mở
1. Có muốn truy vết tay 9 phái còn lại giống Côn Lôn (theo thứ tự ưu tiên nào)?
2. Có thêm các phụ phái bị bỏ (TLVT, TLTT, DGC, NMD) ở vòng sau không?
3. Ô 14 và Bảo Điển Trấn Phái: bỏ hẳn hay mô phỏng?

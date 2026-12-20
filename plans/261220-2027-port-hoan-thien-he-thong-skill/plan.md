---
status: pending
created: 2026-12-20
supersedes-order-of: ../261218-skill-parity/plan.md
---

# Port hoàn thiện toàn bộ hệ thống skill VLKT

Mục tiêu: mọi skill phái và mọi ô skill boss/quái đều có dữ liệu, có nguồn JASS cho từng số, đúng cơ chế trong Core, đúng hình và đồng bộ host/peer. Plan này dựa trên kiểm kê của [261218-skill-parity](../261218-skill-parity/plan.md), dùng bộ công cụ jass-analyzer mới (hồ sơ, fixture, test đối chiếu) để làm phần còn lại theo lô rẻ hơn.

## Hiện trạng (20/12/2026)

| Mảng | Đã xong | Còn lại | Nguồn số liệu |
|---|---|---|---|
| Skill phái, sát thương | 47/47 spell gây sát thương khớp trace ở cấp 1 và 5 (94/94 dòng) | `zV6` (EltO) chưa mô hình; tiềm năng chưa tính trang bị | `vlkt-compare-traces.mjs` |
| Skill phái, còn lại | 274 mục trong `skills.json`, 184 spell trace được | 137 spell không có sát thương trong trace (bị động, buff, khống chế, cần trạng thái map) chưa đối chiếu tự động | `docs/jass-analyzer.md` mục Limits |
| Hàm boss | 3 hàm chờ chốt gán (`zis`, `zOf`, `zgw`) | 85 `needs-spec`: 73 riêng boss, 12 dùng lại skill phái | `report-missing-handlers.mjs` |
| Ô boss/quái | 406/501 ô có dữ liệu | 97 ô thiếu, 3 inline-review, 12 ô ngoài inventory, 74 lời gọi bổ sung ở 13 ô đa hướng | `assignment-audit.json` |
| 73 hàm riêng boss theo hồ sơ | — | 43 tất định có sát thương, 15 ngẫu nhiên có sát thương, 16 ngẫu nhiên không sát thương, 1 tất định không sát thương | `data/raw/boss-briefs/index.json` |
| Hình, animation, mạng | Khoảng 8 hàm boss có log VfxLab; castall-smoke 10 phái ra đòn | Kiểm mọi ô (người dùng chốt); host/peer chưa ô nào đạt | phase 03 của plan cũ |

## Các phase

| # | Phase | Phụ thuộc | Trạng thái |
|---|---|---|---|
| 1 | [Bảng trạng thái chung và chốt việc dở](phase-01-bang-trang-thai.md) | — | pending |
| 2 | [Boss tất định có sát thương (43 hàm)](phase-02-boss-tat-dinh.md) | 1 | pending |
| 3 | [Đối chiếu hàm ngẫu nhiên, rồi port 31 hàm](phase-03-boss-ngau-nhien.md) | 1, 2 (lô đầu) | pending |
| 4 | [Hàm phụ thuộc trạng thái, skill phái dùng lại, ô thiếu còn lại](phase-04-o-con-lai.md) | 2, 3 | pending |
| 5 | [Skill phái ngoài sát thương](phase-05-skill-phai-con-lai.md) | 1 | pending, chạy song song với 2–4 |
| 6 | [Hình, animation, mạng](phase-06-hinh-va-mang.md) | theo từng lô của 2–5 | pending |
| 7 | [Nghiệm thu toàn bộ và cập nhật tài liệu](phase-07-nghiem-thu.md) | 2–6 | pending |

## Cách chạy để đỡ tốn quota

- Mỗi lô khoảng 10 hàm, một phiên mới. Phiên chỉ đọc hồ sơ trong `data/raw/boss-briefs/`, không đọc lại toàn bộ lịch sử.
- Hàm cùng họ (`index.json` → `families`) đi chung một lô.
- Build dữ liệu và chạy test một lần mỗi lô, bộ test đầy đủ một lần cuối lô.
- Lô thường quy (hồ sơ có hàm mẫu ≥ 0,6) có thể giao model rẻ hơn; hàm ngẫu nhiên, hàm cần luật Core mới và phase 5 dùng model mạnh.
- Ghi log từng lô vào thư mục plan này (`lo-NN-*.log`), giữ log cũ làm đối chứng.

## Tiêu chí đóng toàn plan

1. `report-missing-handlers.mjs` không còn `needs-spec` hay `review-assignment`; audit không còn ô `missing` hay `inline-review`. Ô cố ý không port có lý do ghi trong audit.
2. Mọi hàm boss tất định có fixture trong `boss-trace-parity.json` và qua `BossTraceParityTests`. Mọi hàm ngẫu nhiên qua kiểm tra biên (phase 3).
3. `vlkt-compare-traces.mjs` khớp toàn bộ dòng sát thương, và bản đối chiếu mở rộng của phase 5 khớp buff, khống chế, thời gian cho các spell còn lại. Lệch còn lại phải có lý do.
4. `dotnet test game/Core.Tests` qua; Godot build sạch; `castall-smoke` đủ 10 phái; VfxLab và host/peer đạt theo phase 6.
5. `docs/content-inventory.md`, `docs/jass-analyzer.md` cập nhật.

## Quy tắc giữ nguyên

Mô tả skill quyết định phạm vi, JASS quyết định mọi con số. Không đoán, không cân bằng lại. Ưu tiên dữ liệu; luật Core mới phải chung và có test đúng số. Chỉ ghi định nghĩa qua API có khóa (`createMobSkillFunction`, `updateMobSkillFunction`, `saveDefinition`, `add-boss-function-to-mob-overrides.mjs`). Không sửa tay `skills.json`, `mob-skills.json`. Chỉ commit khi người dùng yêu cầu.

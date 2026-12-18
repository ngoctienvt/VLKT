# Dump đầy đủ dữ liệu map/JASS trước khi implement

- **Trạng thái:** hoàn tất giai đoạn dump nguồn/cấu trúc; chưa implement vào game.
- **Mục tiêu:** tạo JSON raw có cấu trúc từ map gốc và JASS, giữ nguồn cho phần không thể tĩnh hóa.
- **Phạm vi:** extractor, validator, manifest, `data/raw/sandbox-dump/`; không sửa `game/Content/`.

## Kết quả

- Pipeline `tools/script-analysis/dump-all.ps1` sinh **45 JSON hợp lệ**; validator pass với `fail: []`, inventory khớp.
- Đã dump toàn bộ **6.937 hàm JASS**, **12.271 khai báo global**, **1.467 trigger**, **1.504 tham chiếu**, 845 handler duy nhất.
- Callgraph gồm `config`/`main`, trigger, callbacks và ExecuteFunc: 6.778 hàm reachable; 159 hàm không có static path vẫn giữ trong source dump và audit riêng. Đủ 273 ExecuteFunc callsites: 271 target tĩnh, 2 slot không bao giờ nhận tên hàm.
- Quest: 19/19 mục điều kiện/mô tả có source line; nối 19 journal entry, 16 quest abilities, 324 bước; Dã Tẩu/Sư Môn/Bang Hội giữ source/callgraph runtime.
- NPC/shop: 171 NPC, 148 menu, 753 shop slots; tất cả tham chiếu option/grid có đích.
- Mob/boss: 358 unit, 173 stat rows từ JASS, 139 loại spawn; 162 unit boss, 575 skill assignment, 258 skill functions có source và 1.668 hàm trong closure.
- Item/recipe: 501 map item, 650 item suy ra từ tên/tooltip shop, 19 corpse summon; 631 recipe và 82 tên requirement, 1.338 occurrence. Chỉ 717 requirement có exact map item ID; tên còn lại có ứng viên hoặc trạng thái không có định nghĩa, không tự gán ID.
- Drop/reward: 216 lời gọi phát vật phẩm `Vpm` (177 exact literal, 19 dải ngẫu nhiên ánh xạ được, 20 biểu thức động giữ nguyên) và 10 điểm `CreateItem` có source line/biểu thức.
- Phụ bản: 10 hệ theo literal JASS, 93 root và 2.480 function instances trong source closure.
- Trang bị: 95 set; Kim Xà 3 slot × 15 cấp; gems/socket, kinh mạch, ngoại trang có JSON. 35/36 wrapper trigger trang bị đã nối handler; 391 closure function instances đối chiếu đúng source.
- Raw extractor không dùng item IDs từ `game/Content/`; output IDs phân biệt map catalog, ID suy ra từ slot shop, hoặc chưa có định nghĩa.

## Giới hạn được giữ nguyên trong raw JSON

- Quest/phụ bản phụ thuộc player state được giữ bằng source/callgraph, không giả lập thành bảng điều kiện tĩnh.
- 44 tên vật liệu chưa có exact definition trong map item catalogs; tên, candidate và recipe/source references vẫn được giữ.
- 20 lời gọi `Vpm` có item expression runtime; 10 `CreateItem` sites cũng giữ biểu thức, không suy diễn ID.
- Giá trị kinh mạch runtime và một số nhánh boss/cường hóa chưa chuẩn hóa thành công thức gameplay; function bodies/callgraphs đầy đủ được dump.
- 159 hàm không có static path được phân loại; source gốc vẫn còn nguyên trong JSON.

## Handoff

- Tái tạo dump + kiểm chứng: `tools/script-analysis/dump-all.ps1`.
- Coverage tổng hợp: `data/raw/sandbox-dump/dump-coverage.json`.
- Chưa implement bất kỳ JSON nào vào `game/Content/`; bước kế tiếp nếu tiếp tục là đọc các source closures và quyết định schema/runtime cho phần động.

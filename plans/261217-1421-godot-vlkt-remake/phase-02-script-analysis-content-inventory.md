# Phase 2 — Bộ phân tích script + kho nội dung

## Mục tiêu
Biến script obfuscate thành tài liệu đọc được, và lập danh mục mọi nội dung cần làm.

## Việc cần làm — phân tích script (tools/script-analysis)
1. Parser JASS → AST (chỉ để phân tích, không chạy game).
2. **Khử obfuscate**:
   - thay mã `$xxxxxxxx` / `'abcd'` bằng tên unit/item/kỹ năng từ SLK (`/* Cửu Tuyệt Kiếm Ma */`);
   - suy kiểu + đặt tên biến global theo cách dùng (timer, group, hashtable, mảng theo player...);
   - phát hiện mẹo giấu chuỗi của protector (đọc tooltip kỹ năng `BlzGetAbilityExtendedTooltip(id, lv)` → thay bằng chuỗi thật).
3. Call graph + gom cụm: mỗi trigger → unit/item/vùng/NPC nó dùng → gán vào hệ thống/khu/phụ bản.
4. **Harness dump nhẹ**: chạy riêng phần khởi tạo với native giả chỉ ghi log `CreateUnit/CreateItem/Rect` → `spawns.json` (vị trí NPC, quái, boss lúc bắt đầu). Không phải engine chơi game.
5. Bản đồ tên (`rename-map.json`) tích luỹ dần; mỗi lần chạy lại sinh file `war3map.readable.j`.
6. Dùng AI tóm tắt từng cụm thành nháp đặc tả; người đọc lại và sửa.

## Việc cần làm — kho nội dung
1. Từ [reference/wiki](../../reference/wiki/) lập `docs/content-inventory.md`: từng môn phái/nhánh, phụ bản, hoạt động, hệ thống, NPC chính — kèm link wiki, cụm script liên quan, trạng thái.
2. Ảnh wiki (tooltip kỹ năng, bảng boss) chỉ tham khảo; số liệu lấy từ dữ liệu map.
3. Mẫu đặc tả `docs/specs/_template.md`: mục tiêu, luật chơi, số liệu, kịch bản, phần thưởng, câu hỏi mở, nguồn (wiki/script/video).

## Xác minh
- Đặc tả Tàng Kiếm Sơn Trang + 1 môn phái + hệ thống nhân vật/thuộc tính hoàn chỉnh, nhóm xác nhận đúng.
- `spawns.json` hiển thị NPC/quái đúng chỗ khi xem trong Godot (phase 3).

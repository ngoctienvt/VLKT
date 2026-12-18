# A1 — JASS transpiler + runtime

## Mục tiêu
Chạy `main()` và `config()` của `war3map.j` trong Node, không crash, ghi log mọi native được gọi.

## Việc cần làm
1. **Parser JASS** đầy đủ (globals, type, native, function, local, set, call, if/elseif/loop/exitwhen, return, array, mã `$hex`, `'abcd'`, chuỗi escape). Kiểm thử trên `common.j`, `blizzard.j`, `war3map.j`.
2. **Transpiler JASS → JS**:
   - Hàm có thể chạm tới `TriggerSleepAction`/`PolledWait`/`TriggerSyncReady` (tính bao đóng bắc cầu trên call graph) → `function*`, gọi bằng `yield*`. Hàm còn lại → hàm thường cho nhanh.
   - Bảng tên hàm cho `ExecuteFunc`, `code` (function reference), `Filter/Condition`.
   - `integer`: `|0`, nhân `Math.imul`, chia cắt về 0; `real`: `Math.fround` sau mỗi phép; so sánh/đổi kiểu theo đúng JASS (`I2R`, `R2I`, `S2I` lạ của game).
   - Biến chưa khởi tạo, giới hạn mảng 8192 (1.31: 32768), giới hạn op (thread crash im lặng như game).
3. **Runtime**: hệ handle (id tăng dần từ 0x100000 như game, tái sử dụng id khi huỷ — hashtable của map dựa vào `GetHandleId`), `StringHash` (port đúng thuật toán SStrHash2 của game), hashtable, gamecache, chuỗi (`SubString`, `StringLength` theo byte UTF-8).
4. **Sinh stub native** từ `common.j` (1.476 cái): có chữ ký kiểu, mặc định ghi log + trả giá trị rỗng.
5. **Harness headless** `pnpm sim --ticks N`: chạy `main`, xuất `native-usage.json` (tên, số lần gọi, đã làm/chưa).

## Xác minh
- Parse 3 file JASS không lỗi; test đơn vị số học/`StringHash` với giá trị tra từ game thật (đo bằng một map test nhỏ chạy trên WC3 1.31.1).
- `main()` chạy hết; danh sách native chưa làm sắp xếp theo số lần gọi.

## Rủi ro
- Script obfuscate có thể dùng mẹo lỗi của JASS (return bug, typecast qua hashtable) → mô phỏng y hệt hành vi game.

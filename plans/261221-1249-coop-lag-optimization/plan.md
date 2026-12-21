# Kế hoạch tối ưu lag co-op

Trạng thái: **pha 1–4 và 3 sửa phía client đã làm (2026-12-21), chưa thử khi chơi thật qua Radmin**. Pha 0 bỏ qua theo yêu cầu (không có thời gian chơi để đo). Pha 4 chỉ làm phần delta, chưa làm định dạng nhị phân.

## Đã làm

- Pha 1: lệnh di chuyển gửi tin cậy trên kênh 2 (`CoopNetworkManager.MoveOrderChannel`). Snapshot kèm thời điểm mô phỏng của host; client vẽ người/quái khác bằng nội suy trễ 2 nhịp (`Core/SnapshotInterpolation.cs`, test `SnapshotInterpolationTests`).
- Pha 1, phần thu nhỏ snapshot: **không làm**. Client xoá mọi thực thể không có trong khung, nên bỏ bớt quái/trường khỏi khung đòi đổi giao thức (pha 4). Tên/mã quái lặp lại đã được Deflate nén gần hết.
- Pha 2: ghi file lưu trên luồng riêng (`Core/SaveWriteQueue.cs`), chờ ghi xong khi ngắt kết nối, thoát game và trước khi nạp lại nhân vật. Chữ ký trạng thái băm thẳng từ bộ đệm dùng lại, không dựng cây JSON. Luật hào quang dùng một danh sách chung mỗi nhịp, bỏ cấp phát theo từng thực thể.
- Pha 3: Cài đặt → "Chất lượng đồ hoạ" Thấp/Trung bình/Cao (`Core/GraphicsQualityPresets.cs`); Cao giữ nguyên hình cũ. Giới hạn FPS đã có sẵn.
- Client, đánh quái: bấm chuột phải vào quái thì nhân vật tự chạy tới tầm đánh ngay, không chờ host (`Net/CoopClientChasePrediction.cs`, `LocalMovePredictor.Order(..., stopWithin)`). Đặt lại đích mỗi 0,2 s theo vị trí quái; dừng khi ra lệnh khác, quái chết hoặc bị khống chế.
- Client, ra chiêu: diễn động tác ngay khi bấm nếu chắc host sẽ nhận (đã học, hết hồi, đủ nội lực/nộ khí, có mục tiêu khi cần) (`Core/CastAnimationPrediction.cs`). Host xác nhận thì không diễn lại; quá 0,8 s không xác nhận thì dừng động tác.
- Client, kéo về vị trí host: đã mượt sẵn từ trước, không sửa. Chỉ kéo khi lệch quá 1,6 m so với vết 1,2 s; khi kéo, dự đoán tắt và nhân vật trượt dần về vị trí host (`posAlpha = 1 − e^(−22·dt)`, khoảng 0,1–0,15 s). Chỉ nhảy thẳng khi lệch hơn 8 m (dịch chuyển thật).
- Pha 4: snapshot chỉ gửi dòng đổi so với khung client đã xác nhận (`Core/SnapshotDelta.cs`, ack qua `RpcAckSnapshot`). Mất gói không làm hỏng khung sau. Giao thức lên p8: host và client phải cùng bản mới.

## Hợp đồng brainstorm

- **Kết quả mong muốn:** chơi co-op qua Radmin (tối đa 4 người) không còn bị kéo lùi khi di chuyển, quái/người chơi khác không còn đứng-rồi-nhảy, cả phòng không còn khựng định kỳ.
- **Ràng buộc:** giữ mô hình host-authoritative hiện tại (host vừa mô phỏng vừa chơi). Không đổi luật combat/số liệu. Mỗi thay đổi Core có test. Không làm hỏng save cũ.
- **Ngoài phạm vi:** đổi sang server riêng chạy nền, relay Steam, chống gian lận, viết lại toàn bộ hệ hiển thị.
- **Tiêu chí nghiệm thu:** đo bằng bảng chỉ số ở pha 0, so trước/sau trong cùng một buổi chơi 2–4 người (số mục tiêu dưới đây là đề xuất, chốt sau khi có số đo gốc):
  - Lệnh di chuyển bị mất: 0 (không còn kéo lùi khi mạng rớt gói).
  - Tỉ lệ khung snapshot bị bỏ < 2% khi mất gói 1–2%.
  - Không có khung > 50 ms trên host do lưu game hay kiểm tra trạng thái.
  - Thời gian tick mô phỏng của host p99 < 4 ms ở bản đồ thế giới.

## Câu trả lời: có lag do game nặng không?

Có thể, và chỗ đáng lo nhất là **máy host**:

- Host vừa chạy mô phỏng (`_PhysicsProcess`, 60 lần/giây, [CoopNetworkManager.cs:479](../../game/Net/CoopNetworkManager.cs)) vừa vẽ hình trên **cùng một luồng chính**. Khi FPS host tụt dưới 60, Godot chạy dồn nhiều bước vật lý trong một khung, nên snapshot gửi ra không đều. Client thấy thế giới giật dù mạng tốt.
- Đồ hoạ đang bật nhiều thứ tốn GPU cho mọi máy: SSAO, bóng 4 tầng xa 120 m, glow, MSAA 2x cộng FXAA ([GraphicsUpgrade.cs:63-103](../../game/Presentation/GraphicsUpgrade.cs), `project.godot`). Chưa có lựa chọn chất lượng thấp.
- Mỗi tick, `CombatWorld.Tick` duyệt `AllEntities()` (người chơi + **mọi quái của thế giới**, kể cả quái ở xa) qua LINQ nhiều lần, có cả `.ToList()` ([CombatWorld.cs:165-173](../../game/Core/CombatWorld.cs)). AI quái thì đã chỉ chạy cho quái gần người chơi, nhưng các vòng này thì không. Việc này tốn CPU và tạo rác bộ nhớ, dễ gây khựng do GC.
- Phía client: snapshot là chuỗi văn bản, 20 lần/giây phải giải nén và tách chuỗi, cũng tạo rác.

Chưa đo nên chưa biết phần nặng chiếm bao nhiêu so với phần mạng. Pha 0 trả lời câu này.

## Các hướng đã cân nhắc

| Hướng | Phụ thuộc giả định nào nhất | Hỏng trước tiên khi |
|---|---|---|
| **A. Sửa tại chỗ theo pha (đề xuất)** | Lag chủ yếu do vài điểm nóng đã thấy | Đo xong thấy nút thắt nằm ở chỗ khác. Rẻ để bỏ dở vì mỗi pha độc lập. |
| B. Tách server chạy nền (headless) trên máy host | Máy host đủ nhân CPU, chấp nhận chạy 2 tiến trình | Đổi lớn ở luồng kết nối/lưu game. Host vẫn tự chơi nên không bỏ được vẽ hình. |
| C. Viết lại giao thức snapshot dạng nhị phân + delta ngay | Băng thông là nút thắt chính | Nếu nút thắt là FPS host hay mất lệnh di chuyển thì tốn công mà không đỡ lag. |

**Hướng tốt hơn:** không có — hướng A là hướng đề xuất (bằng chứng: các điểm nóng tìm thấy đều sửa được cục bộ; C được giữ làm pha 4 nếu số đo cho thấy cần).

## Các pha

### Pha 0 — Đo trước (bắt buộc làm trước mọi pha khác)

- Thêm bảng chỉ số bật/tắt bằng phím (mở rộng `UI/FpsProbe.cs` hoặc tạo `NetStatsOverlay`): FPS, thời gian khung p99, thời gian tick mô phỏng host, kích thước snapshot (byte, số mảnh), tỉ lệ khung snapshot bị bỏ, ping/mất gói từ ENet (`ENetPacketPeer.GetStatistic`), số lần GC.
- Ghi số liệu ra file log theo buổi chơi để gửi lại sau khi chơi với bạn bè.
- Nghiệm thu: một buổi chơi thật có file log, chỉ ra được phần lag do mạng và phần do FPS/CPU.

### Pha 1 — Sửa nhanh phần mạng

- `RpcRequestMove` chuyển sang gửi tin cậy trên kênh riêng, không chung kênh với sự kiện combat, để một gói mất không chặn các gói khác.
- Client đệm vị trí người/quái khoảng 100 ms rồi nội suy giữa 2 snapshot, thay cho kéo dần về vị trí mới nhất ([MainController.cs:603](../../game/MainController.cs)). Khi mất 1–2 khung thì ngoại suy ngắn thay vì đứng khựng.
- Giảm số mảnh mỗi snapshot: xem lại bán kính 135 m (boss 243 m), bỏ trường không đổi (tên, cấp, MaxHp) khỏi mỗi khung.
- Nghiệm thu: test Core cho bộ đệm nội suy; thử với mất gói giả lập, không còn kéo lùi.

### Pha 2 — Giảm khựng của host

- Lưu game: dựng dữ liệu trên luồng chính, ghi file (và bản sao lưu) trên luồng nền ([CoopNetworkManager.cs:2342](../../game/Net/CoopNetworkManager.cs)).
- Kiểm tra trạng thái đổi mỗi 0,5 s: dùng bộ đếm phiên bản thay vì serialize cả túi đồ ra JSON ([CoopClientSync.cs:67](../../game/Net/CoopClientSync.cs)).
- `CombatWorld.Tick`: chỉ duyệt thực thể đang hoạt động (người chơi + quái gần), bỏ `.ToList()` và LINQ trong vòng nóng.
- Nghiệm thu: test Core giữ nguyên kết quả combat; số đo pha 0 cho thấy tick host giảm và hết khung khựng mỗi 60 s.

### Pha 3 — Tuỳ chọn đồ hoạ

- Thêm mức chất lượng Thấp/Trung bình/Cao: SSAO, số tầng và tầm bóng, MSAA, glow, sương mù.
- Gợi ý host dùng mức Trung bình. Cho phép giới hạn FPS.
- Nghiệm thu: FPS ở mức Thấp tăng rõ trên máy yếu nhất trong nhóm; ảnh chụp so sánh.

### Pha 4 — Chỉ làm nếu số đo cho thấy băng thông vẫn là nút thắt

- Snapshot nhị phân, chỉ gửi thực thể/trường đã đổi so với khung client đã xác nhận.
- Đã làm phần "chỉ gửi thứ đã đổi" ở mức dòng. Chưa làm nhị phân: khung đã nén Deflate, và đổi định dạng phải viết lại bộ đọc P/M/C/L, thú cưng, Linh Điệu cùng ChestSmoke mà chưa có buổi chơi thật để kiểm.

## Rủi ro

- Gửi tin cậy cho lệnh di chuyển làm tăng trễ khi mạng mất gói nhiều; client vẫn đi trước theo dự đoán nên ít cảm thấy.
- Nội suy thêm khoảng 100 ms trễ hiển thị cho người/quái khác; nhân vật mình không bị ảnh hưởng.
- Ghi file trên luồng nền phải tránh hai lần lưu chồng nhau và lưu dở khi thoát game.

## Câu hỏi chưa giải quyết

- Có cần định dạng nhị phân không, sau khi đo băng thông thật với delta?

- Máy host (CPU/GPU) và FPS thực tế khi chơi hôm qua?
- Ping Radmin giữa các máy là bao nhiêu, có dao động không?
- Lag hôm qua xảy ra ở bản đồ thế giới hay trong phụ bản? Có bao nhiêu người?
- Thế giới có tổng bao nhiêu quái (ảnh hưởng chi phí các vòng `AllEntities()`)?

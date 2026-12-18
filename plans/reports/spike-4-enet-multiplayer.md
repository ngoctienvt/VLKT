# Spike 4 — Godot ENet host-authoritative (2026-12-17)

Kết quả: **đạt trên một máy** (host + 3 client = 4 người). Phần qua Radmin cần 2 máy thật, chưa chạy.

## Đã làm
- Project thử nghiệm `spikes/net` (Godot 4.7.2 .NET, `NetSpike.cs`). Host là một người chơi (peer 1) và là nguồn sự thật. Client gửi input (unreliable ordered) và lệnh đánh (reliable). Host kiểm tra tầm đánh và hồi chiêu, trừ máu quái, phát snapshot 20 Hz.
- Bot tự đi tới quái và đánh. Cuối phiên host gửi trạng thái cuối bằng RPC reliable, client so với bản sao cục bộ.

## Số đo (4 tiến trình Godot headless cùng máy, 40 s)
| Chỉ số | Kết quả |
|---|---|
| Đồng bộ cuối phiên (kills, máu quái) | 3/3 client `SYNC_OK`, 0 lệch |
| Độ trễ input → snapshot xác nhận | trung bình 27–29 ms, p95 ~47 ms, max ~80 ms |
| RTT ping | trung bình 14–17 ms (do 4 tiến trình tranh CPU) |
| Khoảng cách snapshot lớn nhất | 108–125 ms |
| Lệnh đánh bị host từ chối (ngoài tầm/chưa hồi) | có, và client không thấy lệch |

Với 3 người: độ trễ trung bình 18–19 ms, RTT ~7 ms, 0 lệch.

## Chưa kiểm
- Qua Radmin VPN thật (cần 2 máy). Lệnh chạy: `Godot_console.exe --headless --path spikes/net -- host bots secs=40 name=host` trên máy host, `... -- join=<IP Radmin> bots secs=40 name=c1` trên máy kia. Log nằm ở `spikes/net/log_<name>.txt`.
- Ngưỡng 100 ms chỉ đánh giá được khi có số đo qua Radmin.

## Kết luận
Mô hình host-authoritative bằng ENet chạy đúng và đủ nhẹ cho 4 người. Giữ kiến trúc mạng.

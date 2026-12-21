namespace VLKT.Core;

/// <summary>
/// Ghi file lưu game trên một luồng nền, lần lượt từng việc, để luồng chính (mô phỏng + vẽ hình của host)
/// không bị khựng khi tự lưu. Dữ liệu phải được chụp (serialize) trên luồng chính trước khi đưa vào đây.
/// Một khoá (người chơi) chưa kịp ghi mà có bản mới thì chỉ ghi bản mới nhất.
/// </summary>
public sealed class SaveWriteQueue
{
    private readonly object _lock = new();
    private readonly Dictionary<string, Action> _pending = new();
    private readonly Queue<string> _order = new();
    private readonly Action<string, Exception>? _onError;
    private Task _worker = Task.CompletedTask;
    private bool _running; // đổi trong _lock: luồng nền thoát là báo ngay, không chờ Task kết thúc hẳn

    public SaveWriteQueue(Action<string, Exception>? onError = null) => _onError = onError;

    public void Enqueue(string key, Action write)
    {
        lock (_lock)
        {
            if (!_pending.ContainsKey(key)) _order.Enqueue(key);
            _pending[key] = write;
            if (!_running)
            {
                _running = true;
                // Luồng riêng (không lấy từ thread pool) để việc ghi không phải xếp hàng sau các tác vụ khác.
                _worker = Task.Factory.StartNew(Drain, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            }
        }
    }

    /// <summary>Chờ mọi việc ghi đang chờ xong (khi ngắt kết nối / thoát game). Trả false nếu quá thời gian.</summary>
    public bool Flush(TimeSpan timeout)
    {
        Task worker;
        lock (_lock) worker = _worker;
        return worker.Wait(timeout);
    }

    private void Drain()
    {
        while (true)
        {
            string key;
            Action write;
            lock (_lock)
            {
                if (_order.Count == 0) { _running = false; return; }
                key = _order.Dequeue();
                write = _pending[key];
                _pending.Remove(key);
            }
            try { write(); }
            catch (Exception ex) { _onError?.Invoke(key, ex); }
        }
    }
}

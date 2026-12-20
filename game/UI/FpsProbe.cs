using Godot;

namespace VLKT.UI;

/// <summary>
/// Đo FPS trung bình/thấp nhất trong một khoảng thời gian (dùng khi chụp so sánh đồ hoạ), rồi in log và tự huỷ.
/// Tắt VSync và giới hạn FPS trong lúc đo để số đo không bị kẹp ở tần số màn hình.
/// </summary>
public partial class FpsProbe : Node
{
    private readonly string _label;
    private readonly double _seconds;
    private double _elapsed;
    private double _sum;
    private double _min = double.MaxValue;
    private int _samples;

    public FpsProbe() : this("probe", 4.0) { }

    public FpsProbe(string label, double seconds)
    {
        _label = label;
        _seconds = seconds;
    }

    public override void _Ready()
    {
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = 0;
    }

    public override void _Process(double delta)
    {
        _elapsed += delta;
        // Bỏ nửa giây đầu: khung hình vừa đổi cảnh/đổi vật liệu thường chậm do biên dịch shader.
        if (_elapsed < 0.5) return;
        double fps = Engine.GetFramesPerSecond();
        _sum += fps;
        _min = System.Math.Min(_min, fps);
        _samples++;
        if (_elapsed < _seconds) return;

        double texMb = Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed) / (1024.0 * 1024.0);
        double vidMb = Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / (1024.0 * 1024.0);
        double staticMb = Performance.GetMonitor(Performance.Monitor.MemoryStatic) / (1024.0 * 1024.0);
        GD.Print($"[FPS_PROBE] {_label} avg={_sum / System.Math.Max(_samples, 1):F1} min={_min:F1} samples={_samples} " +
                 $"texMB={texMb:F0} vidMB={vidMb:F0} staticMB={staticMb:F0}");
        QueueFree();
    }
}

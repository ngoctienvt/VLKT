using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace VLKT.UI;

/// <summary>Màn tải: tên khu vực, thanh tiến độ theo từng bước thật, mẹo chơi ngẫu nhiên.</summary>
public partial class LoadingScreen : UiScreen
{
    private static string[] Tips => new[]
    {
        $"Nhấn {Keybinds.Label("character")} để xem Nhân Vật, {Keybinds.Label("inventory")} mở Hành Trang, {Keybinds.Label("skills")} mở Kỹ Năng.",
        "Chuột phải trên mặt đất để di chuyển, chuột phải vào quái để tự đánh.",
        "Nhấn Enter để chat. Gõ /help để xem các lệnh.",
        "Muốn đi xa thì gặp Xa Phu ở các thành. Phụ bản đăng ký ở NPC của phụ bản đó.",
        $"Nhấn {Keybinds.Label("progression")} để mở Tiến Cấp: Chuyển Sinh, Hoá Cảnh và Kim Xà.",
        "Phím dùng chiêu in ở góc mỗi ô trên thanh kỹ năng.",
        "Giữ Shift khi nhấp vào vật phẩm để dùng hoặc trang bị nhanh.",
        "Chơi co-op: bạn bè vào phòng bằng IP Radmin hiện ở màn sảnh.",
    };

    private ProgressBar _bar = null!;
    private Label _step = null!, _zone = null!, _tip = null!;

    protected override void Build()
    {
        var col = new VBoxContainer { CustomMinimumSize = new Vector2(720, 0) };
        col.AddThemeConstantOverride("separation", 14);
        col.AddChild(ScreenKit.Text("VÕ LÂM KỲ TRUYỆN", 44, UiColors.Accent, true, HorizontalAlignment.Center));
        _zone = ScreenKit.Text("", VlktTheme.FontTitle, UiColors.JadeLight, true, HorizontalAlignment.Center);
        col.AddChild(_zone);
        col.AddChild(new Control { CustomMinimumSize = new Vector2(0, 24) });
        _bar = new ProgressBar { MinValue = 0, MaxValue = 1, Value = 0, CustomMinimumSize = new Vector2(0, 22), ShowPercentage = false };
        VlktTheme.StyleBar(_bar, UiColors.Exp);
        col.AddChild(_bar);
        _step = ScreenKit.Text("", VlktTheme.FontBody, UiColors.TextDim, false, HorizontalAlignment.Center);
        col.AddChild(_step);
        col.AddChild(new Control { CustomMinimumSize = new Vector2(0, 24) });
        _tip = ScreenKit.Dim("", VlktTheme.FontBody);
        _tip.HorizontalAlignment = HorizontalAlignment.Center;
        col.AddChild(_tip);
        AddChild(ScreenKit.Centered(col));
    }

    /// <summary>Chỉ dùng khi chụp ảnh: hiện màn tải ở một mức tiến độ cố định.</summary>
    public void Preview(string zoneName, double progress, string step)
    {
        _zone.Text = zoneName; _bar.Value = progress; _step.Text = step;
        _tip.Text = "Mẹo: " + Tips[0];
    }

    /// <summary>Chạy lần lượt từng bước; nhường 2 khung hình giữa các bước để thanh tiến độ kịp vẽ.</summary>
    public async void Run(string zoneName, IReadOnlyList<(string label, Action work)> steps, Action done)
    {
        _zone.Text = zoneName;
        _tip.Text = "Mẹo: " + Tips[(int)(GD.Randi() % (uint)Tips.Length)];
        _bar.Value = 0;
        for (int i = 0; i < steps.Count; i++)
        {
            _step.Text = steps[i].label + "…";
            _bar.Value = (double)i / steps.Count;
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            try { steps[i].work(); }
            catch (Exception ex) { GD.PushError($"[LoadingScreen] {steps[i].label}: {ex}"); ToastService.Show("Có lỗi khi tải, xem log để biết chi tiết.", ToastKind.Error, 5); }
        }
        _bar.Value = 1;
        _step.Text = "Sẵn sàng!";
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        done();
    }
}

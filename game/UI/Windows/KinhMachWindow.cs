using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;
using VLKT.Net;

namespace VLKT.UI;

/// <summary>
/// Cửa sổ Kinh Mạch chuẩn bản gốc VLKT v2.396 (phím L):
/// - Nền FrameUI_KinhMach.png (1024×576) với 4 đại mạch (Nhâm, Đốc, Đới, Xung) × 15 huyệt vị = 60 huyệt.
/// - Tọa độ từng huyệt vị tính chính xác từ zx485 + gmdhh trong war3map.deob.j.
/// - Đan Điền ở giữa để dung nạp chân khí (50.000/lần, Shift+Click: 250.000/lần).
/// </summary>
public partial class KinhMachWindow : GameWindow
{
    private const float CanvasW = 1024f;
    private const float CanvasH = 576f;

    private readonly MainController _main;
    private Label _lblRealm = null!;
    private Label _lblPoints = null!;
    private Label _lblChanKhi = null!;
    private Label _lblDanDien = null!;
    private Button _btnReset = null!;
    private readonly Dictionary<string, (TextureButton btn, Label lvLabel, Panel border)> _nodes = new();

    public KinhMachWindow(MainController main)
    {
        _main = main;
        WindowId = "kinhmach";
        WindowTitle = "Kinh Mạch";
       
        HelpText = "Nhấp huyệt vị để đả thông (tốn 1 điểm Kinh Mạch). Nhấp Đan Điền ở giữa để dung nạp 20.000 chân khí (giữ Shift để nạp 100.000). Dùng Đồng/Ngân/Kim Nhân để mở rộng Khí Hải.";
        SetContentSize(new Vector2(CanvasW, CanvasH + 54));
    }

    protected override void Build()
    {
        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 6);
        Body.AddChild(root);

        // Thanh thông tin trên cùng
        var bar = new HBoxContainer { CustomMinimumSize = new Vector2(CanvasW, 42) };
        bar.AddThemeConstantOverride("separation", 14);
        _lblRealm = ScreenKit.Text("Cảnh giới: Võ Giả (1/6)", VlktTheme.FontBody, UiColors.Accent, false);
        _lblPoints = ScreenKit.Text("Điểm KM: 0", VlktTheme.FontBody, UiColors.Good, false);
        _lblChanKhi = ScreenKit.Text("Chân khí: 0", VlktTheme.FontBody, UiColors.Text, false);
        _lblDanDien = ScreenKit.Text("Đan Điền: 0 / 200.000", VlktTheme.FontBody, UiColors.TextDim, false);
        _lblDanDien.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        _btnReset = new Button
        {
            Text = "Tẩy điểm",
            CustomMinimumSize = new Vector2(96, 30),
            FocusMode = Control.FocusModeEnum.None
        };
        _btnReset.Pressed += () => ConfirmDialog.Ask(
            "Hoàn trả toàn bộ điểm Kinh Mạch đã đả thông về trạng thái ban đầu?",
            () => _main.Net.DoUiAction("kinhmach_reset"),
            "Tẩy điểm");

        bar.AddChild(_lblRealm);
        bar.AddChild(_lblPoints);
        bar.AddChild(_lblChanKhi);
        bar.AddChild(_lblDanDien);
        bar.AddChild(_btnReset);
        root.AddChild(bar);

        // Khung canvas 1024x576 chứa FrameUI_KinhMach.png + 60 huyệt + Đan Điền
        var canvas = new Control
        {
            CustomMinimumSize = new Vector2(CanvasW, CanvasH),
            Size = new Vector2(CanvasW, CanvasH),
            ClipContents = true
        };

        var bgTex = UiAssets.Load("ui/frames/FrameUI_KinhMach.png");
        if (bgTex != null)
        {
            var bg = new TextureRect
            {
                Texture = bgTex,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                Position = Vector2.Zero,
                Size = new Vector2(CanvasW, CanvasH),
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            canvas.AddChild(bg);
        }
        else
        {
            var fallback = new ColorRect
            {
                Color = new Color(0.05f, 0.08f, 0.14f, 0.95f),
                Position = Vector2.Zero,
                Size = new Vector2(CanvasW, CanvasH),
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            canvas.AddChild(fallback);
        }

        // Nhãn 4 đại mạch ở 4 góc
        AddBranchTag(canvas, "NHÂM MẠCH", new Vector2(18, 8));
        AddBranchTag(canvas, "ĐỐC MẠCH", new Vector2(CanvasW - 122, 8));
        AddBranchTag(canvas, "ĐỚI MẠCH", new Vector2(18, CanvasH - 26));
        AddBranchTag(canvas, "XUNG MẠCH", new Vector2(CanvasW - 130, CanvasH - 26));

        // 60 nút huyệt vị đặt đúng tọa độ bản gốc
        foreach (var def in KinhMachCatalog.All)
        {
            var (px, py, size) = def.CanvasRect;
            var btn = new TextureButton
            {
                Position = new Vector2(px, py),
                Size = new Vector2(size, size),
                CustomMinimumSize = new Vector2(size, size),
                IgnoreTextureSize = true,
                StretchMode = TextureButton.StretchModeEnum.Scale,
                FocusMode = Control.FocusModeEnum.None,
                MouseDefaultCursorShape = Control.CursorShape.PointingHand,
                TextureNormal = UiAssets.Load(def.IconInactiveRelPath)
            };

            var border = new Panel
            {
                Position = new Vector2(-2, -2),
                Size = new Vector2(size + 4, size + 4),
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Visible = false
            };
            var sb = new StyleBoxFlat
            {
                BgColor = Colors.Transparent,
                BorderColor = new Color(1f, 0.85f, 0.35f, 0.9f),
                BorderWidthLeft = 2,
                BorderWidthTop = 2,
                BorderWidthRight = 2,
                BorderWidthBottom = 2,
                CornerRadiusTopLeft = 4,
                CornerRadiusTopRight = 4,
                CornerRadiusBottomLeft = 4,
                CornerRadiusBottomRight = 4
            };
            border.AddThemeStyleboxOverride("panel", sb);
            btn.AddChild(border);

            var lvLabel = new Label
            {
                Text = "",
                Position = new Vector2(0, size - 15),
                Size = new Vector2(size - 2, 16),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            lvLabel.AddThemeFontSizeOverride("font_size", 12);
            lvLabel.AddThemeColorOverride("font_color", new Color(1f, 0.92f, 0.45f));
            lvLabel.AddThemeColorOverride("font_outline_color", Colors.Black);
            lvLabel.AddThemeConstantOverride("outline_size", 3);
            btn.AddChild(lvLabel);

            var capturedDef = def;
            btn.Pressed += () => _main.Net.DoUiAction("acupoint", capturedDef.Id);
            TooltipService.Attach(btn, () => BuildAcupointTooltip(capturedDef));

            canvas.AddChild(btn);
            _nodes[def.Id] = (btn, lvLabel, border);
        }

        // Nút Đan Điền trung tâm (bấm để dung nạp 50.000 chân khí; Shift+bấm: 250.000)
        var (dx, dy, dSize) = KinhMachCatalog.DanDienCanvasRect;
        var danDienBtn = new Button
        {
            Position = new Vector2(dx - 8, dy - 8),
            Size = new Vector2(dSize + 16, dSize + 16),
            Flat = true,
            FocusMode = Control.FocusModeEnum.None,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
            Text = ""
        };
        var ddNormal = new StyleBoxFlat
        {
            BgColor = new Color(1f, 0.85f, 0.3f, 0.04f),
            BorderColor = new Color(1f, 0.85f, 0.35f, 0.35f),
            BorderWidthLeft = 2, BorderWidthTop = 2, BorderWidthRight = 2, BorderWidthBottom = 2,
            CornerRadiusTopLeft = 32, CornerRadiusTopRight = 32, CornerRadiusBottomLeft = 32, CornerRadiusBottomRight = 32
        };
        var ddHover = new StyleBoxFlat
        {
            BgColor = new Color(1f, 0.88f, 0.4f, 0.18f),
            BorderColor = new Color(1f, 0.92f, 0.5f, 0.95f),
            BorderWidthLeft = 2, BorderWidthTop = 2, BorderWidthRight = 2, BorderWidthBottom = 2,
            CornerRadiusTopLeft = 32, CornerRadiusTopRight = 32, CornerRadiusBottomLeft = 32, CornerRadiusBottomRight = 32
        };
        danDienBtn.AddThemeStyleboxOverride("normal", ddNormal);
        danDienBtn.AddThemeStyleboxOverride("hover", ddHover);
        danDienBtn.AddThemeStyleboxOverride("pressed", ddHover);
        danDienBtn.Pressed += () =>
        {
            bool bulk = Input.IsKeyPressed(Key.Shift);
            _main.Net.DoUiAction("dandien_absorb", bulk ? "bulk" : "normal");
        };
        TooltipService.Attach(danDienBtn, BuildDanDienTooltip);
        canvas.AddChild(danDienBtn);

        root.AddChild(canvas);
    }

    private static void AddBranchTag(Control parent, string text, Vector2 pos)
    {
        var lbl = new Label
        {
            Text = text,
            Position = pos,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        lbl.AddThemeFontSizeOverride("font_size", 13);
        lbl.AddThemeColorOverride("font_color", new Color(0.85f, 0.92f, 1f, 0.78f));
        lbl.AddThemeColorOverride("font_outline_color", Colors.Black);
        lbl.AddThemeConstantOverride("outline_size", 3);
        parent.AddChild(lbl);
    }

    public override void Refresh()
    {
        var s = _main.Net.LocalSession;
        if (s == null || _lblRealm == null) return;
        var p = s.Progression;
        p.NormalizeKinhMachState();

        var realmDef = KinhMachCatalog.GetRealmDef(p.DanDienRealm);
        _lblRealm.Text = $"Đan Điền: {realmDef.Name} ({p.DanDienRealm}/6)";
        _lblPoints.Text = $"Điểm KM: {p.KinhMachPoints}";
        _lblChanKhi.Text = $"Chân khí: {UiTextFormatter.Number(p.ChanKhi)}";
        _lblDanDien.Text = $"Khí hải: {UiTextFormatter.Number(p.DanDienChanKhi)} / {UiTextFormatter.Number(p.KhiHaiCap)}";
        _btnReset.Disabled = p.Acupoints.Values.Sum() <= 0;

        foreach (var def in KinhMachCatalog.All)
        {
            if (!_nodes.TryGetValue(def.Id, out var ui)) continue;
            int lv = p.Acupoints.GetValueOrDefault(def.Id, 0);
            var tex = UiAssets.Load(lv > 0 ? def.IconActiveRelPath : def.IconInactiveRelPath)
                      ?? UiAssets.Load(def.IconInactiveRelPath);
            if (tex != null) ui.btn.TextureNormal = tex;

            ui.lvLabel.Text = lv > 0 ? lv.ToString() : "";

            int nextLv = lv + 1;
            bool canUpgrade = lv < KinhMachCatalog.MaxAcupointLevel
                && p.KinhMachPoints > 0
                && p.DanDienRealm >= nextLv
                && KinhMachCatalog.MeetsPrerequisites(def, p.Acupoints, nextLv);
            ui.border.Visible = canUpgrade;
        }
    }

    private string BuildAcupointTooltip(AcupointDefinition def)
    {
        var s = _main.Net.LocalSession;
        if (s == null) return def.Name;
        var p = s.Progression;
        p.NormalizeKinhMachState();

        int lv = p.Acupoints.GetValueOrDefault(def.Id, 0);
        string effectLine = KinhMachCatalog.FormatEffectLine(def, lv, s.Entity.SectId, s.Entity.Branch);
        string effectColor = lv > 0 ? "#72ef98" : "#9aa4b5";

        var lines = new List<string>
        {
            $"[b]{def.Name}[/b]  [color=#ffcc00]({lv}/{KinhMachCatalog.MaxAcupointLevel})[/color]",
            $"Kích hoạt hiệu quả:\n[color={effectColor}]{effectLine}[/color]"
        };

        if (lv < KinhMachCatalog.MaxAcupointLevel)
        {
            int nextLv = lv + 1;
            var reqRealm = KinhMachCatalog.GetRealmDef(nextLv);
            bool realmOk = p.DanDienRealm >= nextLv;
            bool prereqOk = KinhMachCatalog.MeetsPrerequisites(def, p.Acupoints, nextLv);
            bool ptsOk = p.KinhMachPoints > 0;

            lines.Add("");
            lines.Add($"[color=#ffd166]Tầng kế tiếp ({nextLv}/6):[/color]");
            if (def.IsBranchRoot)
            {
                string rc = realmOk ? "#72ef98" : "#ff8070";
                lines.Add($"[color={rc}]- Yêu cầu cảnh giới Đan Điền: {reqRealm.Name}[/color]");
            }
            else
            {
                string rc = realmOk ? "#72ef98" : "#ff8070";
                string pc = prereqOk ? "#72ef98" : "#ff8070";
                lines.Add($"[color={rc}]- Cảnh giới Đan Điền: {reqRealm.Name} (tầng {nextLv})[/color]");
                lines.Add($"[color={pc}]- Huyệt tiền đề: {KinhMachCatalog.FormatPrereqHint(def, nextLv)}[/color]");
            }
            string ptc = ptsOk ? "#72ef98" : "#ff8070";
            lines.Add($"[color={ptc}]- Tiêu hao: 1 điểm Kinh Mạch (hiện có {p.KinhMachPoints})[/color]");
        }
        else
        {
            lines.Add("\n[color=#72ef98]Đã đạt tầng tối đa.[/color]");
        }

        return string.Join("\n", lines);
    }

    private string BuildDanDienTooltip()
    {
        var s = _main.Net.LocalSession;
        if (s == null) return "Đan Điền";
        var p = s.Progression;
        p.NormalizeKinhMachState();

        var curRealm = KinhMachCatalog.GetRealmDef(p.DanDienRealm);
        var lines = new List<string>
        {
            "[b]Đan Điền[/b]",
            $"Cảnh giới: [color=#ffd166]{curRealm.Name}[/color] (tầng tối đa huyệt vị: {p.DanDienRealm}/6)",
            $"Điểm kinh mạch: [color=#72ef98]{p.KinhMachPoints}[/color]  (tổng đã nhận: {p.TotalKinhMachPointsEarned}/{KinhMachCatalog.MaxTotalKinhMachPoints})",
            $"Chân khí hiện có: [color=#7dd3fc]{UiTextFormatter.Number(p.ChanKhi)}[/color]",
            $"Chân khí Đan Điền: [color=#7dd3fc]{UiTextFormatter.Number(p.DanDienChanKhi)}[/color] / Khí hải: [color=#7dd3fc]{UiTextFormatter.Number(p.KhiHaiCap)}[/color]"
        };

        if (p.DanDienRealm < KinhMachCatalog.MaxAcupointLevel)
        {
            var next = KinhMachCatalog.GetRealmDef(p.DanDienRealm + 1);
            lines.Add($"Chân khí để đạt cảnh giới [color=#ffd166]{next.Name}[/color]: [color=#ff8070]{UiTextFormatter.Number(next.RequiredChanKhi)}[/color]");
        }
        else
        {
            lines.Add("[color=#72ef98]Đã đạt cảnh giới Võ Thánh tối cao![/color]");
        }

        lines.Add("");
        lines.Add($"[color=#c9d1d9]Nhấp chuột: dung nạp {UiTextFormatter.Number(KinhMachCatalog.AbsorbStepNormal)} chân khí[/color]");
        lines.Add($"[color=#c9d1d9]Shift + Nhấp: dung nạp {UiTextFormatter.Number(KinhMachCatalog.AbsorbStepBulk)} chân khí[/color]");
        lines.Add("[color=#9aa4b5]Dùng Đồng Nhân (+20.000), Ngân Nhân (+40.000), Kim Nhân (+60.000) để mở rộng Khí Hải.[/color]");

        return string.Join("\n", lines);
    }
}

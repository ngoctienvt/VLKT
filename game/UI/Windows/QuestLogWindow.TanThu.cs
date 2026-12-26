using Godot;
using VLKT.Core;
using VLKT.Net;

namespace VLKT.UI;

/// <summary>
/// Mục "Nhiệm Vụ Tân Thủ" (chuỗi 11 bước của Dã Tẩu) trong Sổ Nhiệm Vụ: tiến độ từng bước, việc cần làm ngay,
/// lời dặn vừa nhận, phần thưởng còn lại và nút bỏ qua cho người chơi lại.
/// </summary>
public partial class QuestLogWindow
{
    private const string TanThuChainId = "tan_thu_chain";

    private void AddTanThuChainButton(PlayerSession s)
    {
        var st = s.Progression.Repeatable;
        bool done = TanThuRules.IsDone(st);
        bool selected = _selectedId == TanThuChainId;
        string label = done
            ? "✔ Nhiệm Vụ Tân Thủ"
            : $"{(st.TanThuStage == 0 ? "!" : "▶")} Nhiệm Vụ Tân Thủ ({st.TanThuStage}/{TanThuRules.FinalStage})";
        AddTreeButton(TanThuChainId, label, done ? UiColors.TextDim : st.TanThuStage == 0 ? UiColors.GoldBright : UiColors.Text, selected);
    }

    private void RenderTanThuChainDetail(PlayerSession s)
    {
        var st = s.Progression.Repeatable;
        bool done = TanThuRules.IsDone(st);
        _detailBox.AddChild(ScreenKit.Text("Nhiệm Vụ Tân Thủ", VlktTheme.FontBody + 2, UiColors.GoldBright, true));
        _detailBox.AddChild(ScreenKit.Text(
            done ? "Trạng thái: Đã hoàn thành" : $"Tiến độ: {st.TanThuStage}/{TanThuRules.FinalStage} bước",
            VlktTheme.FontSmall, done ? UiColors.TextDim : UiColors.GoldBright, true));

        if (!done)
        {
            var bar = new ProgressBar { MinValue = 0, MaxValue = TanThuRules.FinalStage, Value = st.TanThuStage, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 8) };
            VlktTheme.StyleBar(bar, UiColors.Exp);
            _detailBox.AddChild(bar);

            var now = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false };
            now.AddThemeFontSizeOverride("normal_font_size", VlktTheme.FontBody);
            now.AddThemeFontSizeOverride("bold_font_size", VlktTheme.FontBody);
            string at = WhereText(TanThuRules.TargetUnit(st));
            now.Text = $"[color=#{UiColors.Hex(UiColors.Accent)}]Việc cần làm:[/color] [b][color=#{UiColors.Hex(UiColors.Good)}]{TanThuRules.ObjectiveText(st)}[/color][/b]"
                + (at == "" ? "" : $"\n[color=#{UiColors.Hex(UiColors.Link)}]{at}[/color]");
            _detailBox.AddChild(now);

            // Đặt nút ngay dưới việc cần làm để không phải cuộn mới thấy.
            var skip = ScreenKit.Small("Bỏ qua Tân Thủ và nhận thưởng", AskSkipTanThu, 260);
            skip.TooltipText = "Dành cho người đã chơi lại nhiều lần: hoàn tất ngay các bước còn lại và nhận đủ phần thưởng.";
            _detailBox.AddChild(skip);
        }

        string tip = TanThuRules.LastTip(st);
        if (!done && tip.Length > 0)
        {
            var tipLbl = ScreenKit.Text("Lời dặn: " + tip, VlktTheme.FontSmall, UiColors.TextDim, false);
            tipLbl.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _detailBox.AddChild(tipLbl);
        }

        // Danh sách bước: ✔ đã xong, ▶ đang làm, • chưa tới
        _detailBox.AddChild(ScreenKit.Text("Các bước:", VlktTheme.FontSmall, UiColors.Accent, true));
        var steps = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false };
        steps.AddThemeFontSizeOverride("normal_font_size", VlktTheme.FontSmall);
        steps.AddThemeFontSizeOverride("bold_font_size", VlktTheme.FontSmall);
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < TanThuRules.FinalStage; i++)
        {
            string what = i == 0 ? "Nhận nhiệm vụ từ Dã Tẩu"
                : i == 7 ? $"Tiêu diệt {TanThuRules.RabbitsRequired} Thỏ Xám rồi báo Dã Tẩu"
                : $"Gặp {TanThuRules.StageNpcName(i)}";
            if (i < st.TanThuStage) sb.Append($"[color=#{UiColors.Hex(UiColors.TextDim)}]✔ {i + 1}. {what}[/color]\n");
            else if (i == st.TanThuStage) sb.Append($"[b][color=#{UiColors.Hex(UiColors.GoldBright)}]▶ {i + 1}. {what}[/color][/b]\n");
            else sb.Append($"[color=#{UiColors.Hex(UiColors.Text)}]• {i + 1}. {what}[/color]\n");
        }
        steps.Text = sb.ToString().TrimEnd('\n');
        _detailBox.AddChild(steps);

        if (done) return;

        long exp = TanThuRules.RemainingExp(st);
        var rew = ScreenKit.Text(
            $"Thưởng còn lại: {UiTextFormatter.Number(exp)} kinh nghiệm, bạc và danh vọng mỗi bước, trang bị tân thủ, vũ khí môn phái, dược phẩm" +
            (st.TanThuRewardGiven ? "." : $"; hoàn thành nhận thêm {GoldRate.Of(20)} vàng, 10 mảnh thiên thạch, 5 Thần Hành Tán, 5 Bách Chuyển Đan, 5 Hội Thần Đan."),
            VlktTheme.FontSmall, UiColors.GoldBright, false);
        rew.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _detailBox.AddChild(rew);

    }

    private void AskSkipTanThu()
    {
        var s = _main.Net.LocalSession;
        if (s == null || TanThuRules.IsDone(s.Progression.Repeatable)) return;
        long exp = TanThuRules.RemainingExp(s.Progression.Repeatable);
        ConfirmDialog.Ask(
            $"Bỏ qua Nhiệm Vụ Tân Thủ?\nBạn sẽ nhận ngay {UiTextFormatter.Number(exp)} kinh nghiệm cùng toàn bộ phần thưởng các bước còn lại. Không thể làm lại chuỗi này.",
            () => { _main.Net.DoUiAction("tanthu_skip"); Refresh(); },
            "Bỏ qua & nhận thưởng");
    }
}

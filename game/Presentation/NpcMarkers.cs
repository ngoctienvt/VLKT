using Godot;
using VLKT.Core;
using VLKT.Net;
using VLKT.UI;

namespace VLKT.Presentation;

/// <summary>Gắn dấu '!' (nhiệm vụ mới, vàng) và '?' (chờ trả, xanh) lên đầu NPC; cập nhật 2 lần mỗi giây.</summary>
public partial class NpcMarkers : Node
{
    private readonly MainController _main;
    private double _t;
    public NpcMarkers(MainController main) { _main = main; }

    public override void _Process(double delta)
    {
        _t -= delta;
        if (_t > 0) return;
        _t = 0.5;
        var session = _main.Net?.LocalSession;
        foreach (var (rawUnitId, node) in _main.World.ChunkNpcNodes) Apply(node, MarkOf(rawUnitId, session, _main.Content));
    }

    /// <summary>
    /// '!' trên NPC cần gặp ở bước Tân Thủ hiện tại hoặc NPC giao chuỗi cốt truyện nhận được ngay, '?' trên NPC cần gặp ở bước cốt truyện đang làm.
    /// Chưởng Môn phái mình: '?' chờ trả, '!' có thể nhận nhiệm vụ Sư Môn. Bản đồ nhỏ dùng chung luật này.
    /// </summary>
    public static char MarkOf(string rawUnitId, PlayerSession? session, ContentDatabase content)
    {
        if (session == null || rawUnitId.Length == 0) return '\0';
        var quests = session.Progression.Repeatable;
        char mark = rawUnitId == TanThuRules.MarkerNpc(quests) ? '!'
            : content.Story is { } story ? StoryObjectives.Marker(story, rawUnitId, session.Progression, session.Entity.Level, session.Entity.ChuyenSinh)
            : '\0';
        if (rawUnitId != SuMonTravel.MasterOf(session.Entity.SectId)) return mark;
        char master = SuMonRules.Marker(quests);
        return mark == '\0' || master == '?' ? master : mark;
    }

    private static void Apply(Node3D node, char c)
    {
        if (!GodotObject.IsInstanceValid(node)) return;
        var lbl = node.GetNodeOrNull<Label3D>(Interned.Path("QuestMark"));
        if (c == '\0') { if (lbl != null) lbl.Visible = false; return; }
        if (lbl == null)
        {
            lbl = new Label3D { Name = "QuestMark", Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 76, OutlineSize = 14, NoDepthTest = true, Shaded = false, Position = new Vector3(0, 2.85f, 0) };
            node.AddChild(lbl);
        }
        lbl.Visible = true;
        lbl.Text = c.ToString();
        lbl.Modulate = c == '!' ? new Color(1f, 0.85f, 0.2f) : new Color(0.45f, 0.9f, 1f);
    }
}

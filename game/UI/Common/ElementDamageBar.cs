using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>Thanh sát thương ghép ba đoạn: xanh lá có lợi, xám trung tính, đỏ bất lợi. Chiều dài cả thanh so với người (nguồn) cao nhất.</summary>
public partial class ElementDamageBar : Control
{
    private static readonly Color Track = new(0, 0, 0, 0.45f);
    private float _fill, _advantage, _disadvantage;

    public ElementDamageBar()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(0, 7);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    public void ShowPlayer(BossMeterPlayerDto player, double longest)
    {
        double total = player.Damage;
        if (total <= 0 || longest <= 0) { Set(0, 0, 0); return; }
        Set(total / longest, player.AdvantageDamage / total, player.DisadvantageDamage / total);
    }

    public void ShowSource(BossMeterSourceDto source, double longest)
    {
        var relation = DamageTag.RelationOf(source.Tag.ElementMult);
        Set(longest > 0 ? source.Damage / longest : 0, relation == ElementRelation.Advantage ? 1 : 0, relation == ElementRelation.Disadvantage ? 1 : 0);
    }

    private void Set(double fill, double advantage, double disadvantage)
    {
        (_fill, _advantage, _disadvantage) = ((float)fill, (float)advantage, (float)disadvantage);
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), Track);
        float width = Size.X * _fill, good = width * _advantage, bad = width * _disadvantage;
        DrawRect(new Rect2(0, 0, good, Size.Y), UiColors.ElementAdvantage);
        DrawRect(new Rect2(good, 0, Mathf.Max(0, width - good - bad), Size.Y), UiColors.ElementNeutral);
        DrawRect(new Rect2(width - bad, 0, bad, Size.Y), UiColors.ElementDisadvantage);
    }
}

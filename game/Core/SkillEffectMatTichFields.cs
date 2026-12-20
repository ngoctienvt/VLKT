namespace VLKT.Core;

public sealed partial class SkillEffectDef
{
    /// <summary>Bản sao nông với Delay mới (đòn phát ngay khi gồng bị ngắt).</summary>
    public SkillEffectDef CloneWithDelay(double delay)
    {
        var c = (SkillEffectDef)MemberwiseClone();
        c.Delay = delay;
        return c;
    }
}

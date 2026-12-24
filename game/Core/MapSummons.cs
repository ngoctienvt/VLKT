namespace VLKT.Core;

public sealed record MapSummon(int Kind, string Unit, double X, double Y)
{
    public bool OwnerOnly => Kind is >= 1 and <= 7;
    public bool WorldBoss => Kind is 8 or 9;
    public const int Lifetime = 600;

    public static int KindFor(int id) => id switch
    {
        >= 419 and <= 425 => id - 418,
        >= 202 and <= 204 => id - 194,
        496 => 11,
        _ => 0
    };

    // zX7 looks at Warcraft coordinates. zXS uses the center of each spawn rect.
    public static MapSummon? Resolve(int kind, double x, double y, Random rng)
    {
        bool Inside(int left, int bottom, int right, int top) => x >= left && x <= right && y >= bottom && y <= top;
        bool chamber = Inside(2784,15296,9152,21888);
        return kind switch
        {
            1 when Inside(-29888,-30400,-13152,-13280) => new(kind,"n0E1",-29088,-17360),
            2 when Inside(-1280,-21952,7200,-9312) => new(kind,"n0E2",3264,-17680),
            3 when Inside(2688,1472,10208,14592) => new(kind,"n0E3",7264,11920),
            4 when Inside(17696,-11104,30240,-4448) => new(kind,"n0E4",28064,-7920),
            5 when Inside(-11520,-17120,-2656,-6752) => new(kind,"n0DY",-7360,-14096),
            6 when chamber => new(kind,"n0DZ",7744,20496),
            7 when Inside(17728,-3712,23840,7904) => new(kind,"n0E0",20160,-2416),
            8 when !Inside(-24928,-25408,-18112,-18592) && !Inside(17792,3840,23616,7616)
                && !Inside(3424,2176,9568,5856) => new(kind,new[]{"n08H","n082","n083","n03X","n084","n085"}[rng.Next(6)],x,y),
            9 when chamber => new(kind,new[]{"n08A","n08B","n08C"}[rng.Next(3)],7968,16880),
            10 when chamber => new(kind,"n0FA",7968,16880),
            11 when chamber => new(kind,"n0FB",7968,16880),
            _ => null
        };
    }

    // zXD checks the killing player against GL, not the party leader.
    public bool AwardOwner(RepeatableQuestEnv env, long owner, long killer)
    {
        if (!OwnerOnly || owner != killer) return false;
        int coins = new[]{2,6,10,14,18,16,12}[Kind-1];
        int energy = new[]{2,2,3,4,5,4,3}[Kind-1] * RepeatableQuestConst.FZ;
        if (Kind == 5) env.GiveItem(411);
        if (Kind == 7) env.GiveItem(410);
        env.GiveItem(316, coins);
        env.GiveItem(Kind switch { 1 => 396, 2 or 3 or 7 => 397, _ => 398 });
        env.GiveItem(453);
        env.GiveBac(energy);
        EventItemRules.GiveChanKhi(env.Prog, energy);
        return true;
    }
}

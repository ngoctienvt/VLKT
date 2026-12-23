using VLKT.Core;

namespace VLKT.Net;

public partial class CoopNetworkManager
{
    /// <summary>nn1fg: cống hiến bang đến từ nhiều nguồn, nên so cấp mỗi nhịp và tính lại chỉ số khi lên cấp.</summary>
    private void TrackGuildLevel(PlayerSession s)
    {
        int level = s.Progression.GuildLevel;
        if (level == s.GuildLevelSeen) return;
        bool levelUp = s.GuildLevelSeen >= 0 && level > s.GuildLevelSeen;
        s.GuildLevelSeen = level;
        RefreshEntityModifiers(s);
        if (levelUp) SendSystemMsgToPeer(s.PeerId, $"Bang hội {GuildRank.NameOf(level)} đạt cấp {level}!");
    }
}

using System.Linq;
using VLKT.Core;
using VLKT.Net;

namespace VLKT.UI;

/// <summary>Quyết định dấu trên đầu NPC: '!' có nhiệm vụ mới nhận được, '?' có nhiệm vụ đã xong chờ trả, '\0' không có.</summary>
public static class NpcQuestMarker
{
    public static char For(string npcId, PlayerSession? s, ContentDatabase content)
    {
        if (s == null || !content.Npcs.TryGetValue(npcId, out var npc) || npc.QuestIds.Count == 0) return '\0';
        bool available = false;
        foreach (var qid in npc.QuestIds)
        {
            var prog = s.Quests.FirstOrDefault(x => x.QuestId == qid);
            if (prog != null)
            {
                if (prog.Completed && !prog.TurnedIn) return '?';
                continue;
            }
            if (content.Quests.TryGetValue(qid, out var q) && s.Entity.Level >= q.ReqLevel && s.Progression.ChuyenSinh >= q.ReqChuyenSinh)
                available = true;
        }
        return available ? '!' : '\0';
    }
}

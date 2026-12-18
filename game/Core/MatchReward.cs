namespace VLKT.Core;

public sealed record MatchReward(int Points,int Kills,int Gold,int Energy,int Merit,int GuildFund,Dictionary<string,int> Rewards)
{
    public int FlameLine { get; init; }
    public int GemGrade { get; init; }
    public string[] GemNames { get; init; } = Array.Empty<string>();

    public bool Claim(ProgressionState state, Inventory inv, ContentDatabase db, int qty, out string message)
    {
        string key=$"hoatbat_{Points}";
        if (qty!=1 || state.ClaimedRewards.Contains(key))
        { message="Mỗi mốc hoạt bát chỉ nhận một lần."; return false; }
        foreach(var slot in db.NpcCatalog.ShopSlots.Values)
            if (slot.MatchReward is { } prev && prev.Points<Points && !state.ClaimedRewards.Contains($"hoatbat_{prev.Points}"))
            { message=$"Cần nhận mốc {prev.Points} hoạt bát trước."; return false; }
        if (Points>=1200 && Math.Max(state.TotalHoatBat,state.HoatBat)<10000)
        { message="Cần tích lũy 10.000 hoạt bát."; return false; }
        if (state.HoatBat<Points && (Kills<=0 || state.MatchKills<Kills))
        { message=$"Chưa đủ điều kiện mốc {Points} hoạt bát."; return false; }
        if (state.ChanKhi>long.MaxValue-Energy || state.DanhVong>int.MaxValue-Points || state.CongTrang>int.MaxValue-Merit)
        { message="Không thể cộng thêm điểm."; return false; }
        var items = new Dictionary<string,int>(Rewards);
        int gemKey = 0, gemIndex = 0;
        if (Points >= 800)
        {
            if (GemNames.Length != 4 || GemGrade != (Points >= 1200 ? 3 : 2) ||
                db.Sandbox?.ResolveGrant(FlameLine,new GrantContext(),Random.Shared) is not { } flame)
            { message="Thiếu dữ liệu thưởng Hoạt Bát."; return false; }
            items.Add(flame.ItemId,flame.Quantity);
            gemIndex = Random.Shared.Next(GemNames.Length);
            gemKey = gemIndex*8 + GemGrade;
        }
        if (!new RebirthReward(0,Gold,GuildFund,items).Grant(state,inv,db,out message)) return false;
        if (gemKey > 0)
        {
            int stock = state.GemStock.GetValueOrDefault(gemKey);
            if (stock < 80) state.GemStock[gemKey] = stock+1;
            message += $", {GemNames[gemIndex]} cấp {GemGrade}: " + (stock < 80 ? "+1" : "kho đầy");
        }
        state.ChanKhi+=Energy;
        state.DanhVong+=Points;
        state.CongTrang+=Merit;
        state.ClaimedRewards.Add(key);
        message=$"Mốc {Points} hoạt bát: {Energy} chân khí, {Points} danh vọng, {Merit} công trạng, " + message;
        return true;
    }
}

namespace VLKT.Core;

public sealed record RebirthReward(int Tier, int Gold, int GuildFund, Dictionary<string,int> Rewards)
{
    public bool TryClaim(ProgressionState state, Inventory inv, ContentDatabase db, int qty, out string message)
    {
        string key = $"cs_reward_{Tier}";
        if (qty != 1 || Tier is < 1 or > 12 || state.ChuyenSinh < Tier)
        { message = $"Cần đạt Chuyển Sinh {Tier} và nhận từng mốc."; return false; }
        if (state.ClaimedRewards.Contains(key))
        { message = "Đã nhận thưởng mốc này."; return false; }
        for (int i=1; i<Tier; i++)
            if (!state.ClaimedRewards.Contains($"cs_reward_{i}"))
            { message = $"Hãy nhận thưởng Chuyển Sinh {i} trước."; return false; }

        if (!Grant(state,inv,db,out message)) return false;
        state.ClaimedRewards.Add(key);
        message = $"Đã nhận thưởng Chuyển Sinh {Tier}: " + message;
        return true;
    }

    public static bool ClaimActivity(NpcShopSlotDef slot, ProgressionState state, Inventory inv, ContentDatabase db, int qty, out string message)
    {
        int tier=1;
        while (tier<=6 && state.ClaimedRewards.Contains($"activity_total_{tier}")) tier++;
        if (tier>6) { message="Đã nhận đủ 6 mốc tích lũy hoạt bát."; return false; }
        if (qty!=1 || Math.Max(state.TotalHoatBat,state.HoatBat)<6000*tier)
        { message=$"Cần tích lũy {6000*tier:N0} hoạt bát và nhận từng mốc."; return false; }
        if (state.ChanKhi>long.MaxValue-PointRate.Of(60000*tier) || state.DanhVong>int.MaxValue-PointRate.Of(1000*tier))
        { message="Không thể cộng chân khí hoặc danh vọng."; return false; }
        var items=new Dictionary<string,int>{{slot.ActivityFlower,5}};
        if (tier==6) items.Add(slot.ActivityPill,1);
        var reward=new RebirthReward(tier,100*tier,60000,items);
        if (!reward.Grant(state,inv,db,out message)) return false;
        EventItemRules.GiveChanKhi(state,60000*tier);
        state.DanhVong+=PointRate.Of(1000*tier);
        state.ClaimedRewards.Add($"activity_total_{tier}");
        message=$"Mốc {6000*tier:N0} hoạt bát: {PointRate.Of(60000*tier):N0} chân khí, {PointRate.Of(1000*tier):N0} danh vọng, " + message;
        return true;
    }

    internal bool Grant(ProgressionState state, Inventory inv, ContentDatabase db, out string message)
    {
        if (Gold <= 0 || GuildFund <= 0 || inv.Gold > long.MaxValue-GoldRate.Of(Gold) || state.GuildFund > long.MaxValue-GuildFund)
        { message = "Không thể cộng vàng hoặc ngân quỹ."; return false; }
        foreach (var (id,count) in Rewards)
        {
            if (count <= 0 || !db.Items.ContainsKey(id))
            { message = "Phần thưởng không hợp lệ."; return false; }
            var stack = inv.Bag.FirstOrDefault(x=>x.ItemId==id && x.EnhanceLevel==0 && x.SocketedGems.Count==0);
            if (stack != null && stack.Quantity > int.MaxValue-count)
            { message = "Số lượng vật phẩm vượt giới hạn chồng."; return false; }
        }
        foreach (var (id,count) in Rewards) inv.AddItem(id,count);
        inv.Gold += GoldRate.Of(Gold);
        state.GuildFund += GuildFund;
        message = $"{GoldRate.Of(Gold)} vàng, {GuildFund:N0} ngân quỹ bang hội, "
            + string.Join(", ",Rewards.Select(x=>$"{x.Value} {db.Items[x.Key].Name}"));
        return true;
    }
}

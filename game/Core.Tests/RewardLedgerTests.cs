using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class RewardLedgerTests
{
    private readonly CombatEntity _hero = new() { Level = 10, Exp = 9_900 };
    private readonly Inventory _bag = new() { Silver = 900, Gold = 5 };
    private readonly ProgressionState _prog = new();

    private RewardLedger Now() => new(_hero, _bag, _prog);

    [Fact]
    public void Lists_every_kind_of_gain_with_exact_amounts()
    {
        _bag.AddItem("da", 2);
        var before = Now();
        _bag.AddSilver(1_250);
        _bag.AddItem("da", 3);
        _prog.DanhVong += 200;
        _prog.ChanKhi += 40_000;
        _prog.AddPoint("hoat_bat", 8);
        Assert.Equal(new[] { "+1 vàng", "+250 bạc", "+200 danh vọng", "+40.000 chân khí", "+8 hoạt bát", "Đá ×3" },
            before.GainsUntil(Now(), _ => "Đá"));
    }

    [Fact]
    public void Experience_is_counted_across_a_level_up()
    {
        var before = Now();
        _prog.AddExp(_hero, 1_500, out int levels);
        Assert.Equal(1, levels);
        Assert.Equal(new[] { "+3.000 kinh nghiệm" }, before.GainsUntil(Now(), id => id));
    }

    [Fact]
    public void Max_level_hero_reports_hoa_canh_experience()
    {
        _hero.Level = 100;
        var before = Now();
        _prog.AddExp(_hero, 5_000, out _);
        Assert.Equal(new[] { "+100 kinh nghiệm Hoá Cảnh" }, before.GainsUntil(Now(), id => id));
    }

    [Fact]
    public void Spent_money_and_handed_in_items_are_not_gains()
    {
        _bag.AddItem("nop", 5);
        var before = Now();
        _bag.RemoveItem("nop", 5);
        _bag.TrySpendSilver(3_000);
        Assert.Empty(before.GainsUntil(Now(), id => id));
    }

    [Fact]
    public void Item_waiting_for_delivery_counts_once()
    {
        var before = Now();
        _bag.PendingStageRewards["sach"] = 1;
        var waiting = Now();
        _bag.DeliverStageRewards();
        Assert.Equal(new[] { "sach" }, before.GainsUntil(waiting, id => id));
        Assert.Empty(waiting.GainsUntil(Now(), id => id));
    }

    [Fact]
    public void Line_names_the_source_what_was_received_and_what_lies_on_the_ground()
    {
        Assert.Equal("Hạ Như Hoa: nhận +5 vàng, Kiếm. Rơi dưới đất, hãy nhặt: Đá ×2.",
            RewardLedger.Describe("Hạ Như Hoa", new[] { "+5 vàng", "Kiếm" }, RewardLedger.ItemList(new[] { ("Đá", 1L), ("Đá", 1L) }).ToList()));
        Assert.Equal("", RewardLedger.Describe("Hạ Như Hoa", [], []));
    }

    [Fact]
    public void Entries_carry_item_ids_and_craft_materials_for_the_icons()
    {
        var before = Now();
        _bag.AddItem("da", 3);
        _prog.CraftResources["Eitn:4"] = 5;
        _prog.DanhVong += 20;
        var entries = before.EntriesUntil(Now(), id => id);
        Assert.Equal(new RewardEntry[] { new("danh vọng", "danh vọng", 20, IsItem: false), new("da", "da", 3), new("craft:Eitn:4", "craft:Eitn:4", 5) }, entries);
        Assert.Equal("icons/lifeskill/BTNnguyenlieu_khoang4.png", entries[2].CraftIcon);
        Assert.Null(entries[1].CraftIcon);
        Assert.Equal(entries.Skip(1), RewardEntry.Unpack(RewardEntry.Pack(entries)));   // danh vọng không gửi lên bảng thưởng
    }

    [Theory]
    [InlineData(9_999, "9.999")]
    [InlineData(12_590, "12,5k")]
    [InlineData(1_792_000, "1,7tr")]
    [InlineData(2_000_000_000, "2tỷ")]
    public void Card_numbers_are_short_and_never_rounded_up(long amount, string text) => Assert.Equal(text, RewardEntry.Compact(amount));

    [Theory]
    [InlineData("[Hệ thống]", ChatChannel.System)]
    [InlineData("[Thưởng]", ChatChannel.Reward)]
    [InlineData("[Sự kiện]", ChatChannel.Event)]
    [InlineData("[Phụ Bản]", ChatChannel.Event)]
    [InlineData("Độc Cô", ChatChannel.Player)]
    public void Sender_decides_the_chat_tab(string sender, ChatChannel channel) => Assert.Equal(channel, ChatFeed.ChannelOf(sender));

    [Fact]
    public void Player_text_cannot_inject_bbcode() => Assert.Equal("[lb]b]hi[lb]/b]", ChatFeed.EscapeBbcode("[b]hi[/b]"));

    [Theory]
    [InlineData("shop_slot", "38", "Nhiệm vụ Dã Tẩu")]
    [InlineData("shop_slot", "123", "Nhiệm vụ Sư Môn")]
    [InlineData("shop_slot", "395", null)]
    [InlineData("buy", "x", null)]
    public void Only_reward_actions_are_reported(string kind, string arg, string? source) => Assert.Equal(source, RewardActions.SourceOf(kind, arg));

    [Fact]
    public void Activity_opening_is_seen_once_at_the_period()
    {
        Assert.DoesNotContain(ActivityTable.ThaiHu, ActivityTable.OpenedBetween(1_100, 1_199.9));
        Assert.Contains(ActivityTable.ThaiHu, ActivityTable.OpenedBetween(1_199.9, 1_200));
        Assert.DoesNotContain(ActivityTable.ThaiHu, ActivityTable.OpenedBetween(1_200, 1_201));
    }
}

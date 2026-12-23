using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core.Wiki;

/// <summary>Build môn phái: mỗi nhánh một trang gồm bộ môn phái, đồ nên mặc theo mốc, chuỗi nâng cấp hợp nhánh và liên hệ với chiêu, kinh mạch, yếu quyết.</summary>
public static partial class WikiBuilder
{
    /// <summary>Các mốc chuyển sinh có đồ mới đáng thay.</summary>
    private static readonly int[] Milestones = { 0, 1, 3, 5, 8, 10, 12 };

    public static string BuildId(string sect, string branch) => $"build/{sect}/{branch}";

    private static IEnumerable<WikiPage> BuildPages(WikiContext c, GearBook g)
    {
        // Nhánh chưa có kỹ năng thì chưa chơi được, không có gì để gợi ý.
        var branches = c.Db.Sects.Values.SelectMany(s => s.Branches.Select(b => (Sect: s, Branch: b)))
            .Where(x => HasSkills(c, x.Sect.Id, x.Branch.Id)).ToList();
        // Chấm đồ là phần nặng nhất của wiki và chỉ đọc dữ liệu, nên chạy song song.
        var pages = branches.AsParallel().AsOrdered().Select(x => BuildPage(c, g, BuildAdvisor.Profile(c.Db, g.Costs, x.Sect, x.Branch))).ToList();

        var overview = new WikiPage("build", Builds, "Cách đọc trang build") { Subtitle = "Chọn nhánh của bạn ở danh sách dưới" };
        overview.Text("Mỗi trang build trả lời bốn câu: bộ môn phái tiến hoá thế nào, ở mốc chuyển sinh này nên mặc gì, món đang mặc nâng tiếp lên đâu, và món nào làm chiêu nào mạnh hơn.")
            .Heading("Dấu hiệu theo dõi").List(
                "Dấu ✓ xanh: bạn đang mặc món đó. Chữ \"túi\": món đang nằm trong hành trang.",
                "Ô mờ: bạn chưa đủ cấp hoặc chuyển sinh để mặc.",
                "Rê chuột vào ô để xem chỉ số và so với món đang mặc.")
            .Heading("Hai hướng gợi ý").List(
                "Dồn sát thương: đánh đau nhất, hợp khi có đồng đội đỡ đòn hoặc đánh boss đã quen.",
                "Cân bằng: tích của sát thương và độ trụ cao nhất, hợp khi đi một mình.")
            .Heading("Gợi ý được tính thế nào")
            .Text($"Máy thử mọi món nhánh đó dùng được bằng đúng công thức sát thương của game, ở cấp {BuildAdvisor.Level}, tiềm năng chia đôi cho tiềm năng chính và Gân cốt, đồ chưa cường hóa, chưa khảm, chưa uẩn linh. " +
                "Kết quả chưa tính tốc độ xuất chiêu, tỉ lệ phát động và hiệu ứng riêng của nón Hoàng Kim hay vũ khí Trấn Phái, nên xem thêm mục Liên hệ trước khi bỏ bộ môn phái. Độ khó kiếm đồ cũng không được tính.")
            .Heading("Chọn nhánh");
        foreach (var page in pages) overview.Entry(page.Icon, page.Title, page.Subtitle, "", page.Id);
        yield return overview;
        foreach (var p in pages) yield return p;
    }

    private static bool HasSkills(WikiContext c, string sect, string branch) => c.Db.Skills.Values.Any(k => k.SectId == sect && k.Branch == branch);

    private static string DamageText(BranchProfile b) => KindName(b.Kind) + (b.UsesPoison ? " kèm độc" : "");

    private static WikiPage BuildPage(WikiContext c, GearBook g, BranchProfile b)
    {
        var skills = c.Db.Skills.Values.Where(k => k.SectId == b.Sect.Id && k.Branch == b.Branch.Id).OrderBy(k => k.Slot).ToList();
        var page = new WikiPage(BuildId(b.Sect.Id, b.Branch.Id), Builds, b.Branch.Name)
        {
            Group = b.Sect.Name, Subtitle = $"{b.Branch.WeaponType} · {DamageText(b)}",
            Icon = skills.Where(k => k.IconPath.Length > 0).OrderBy(k => k.IsPassive || k.Slot == 0).FirstOrDefault()?.IconPath ?? "",
        };
        page.Facts(
            ("Sát thương", DamageText(b)),
            ("Tiềm năng", $"{StatLabels.Name(b.MainPotential).Replace(" (tiềm năng)", "")} và Gân cốt, mỗi thứ một nửa"),
            ("Bộ môn phái thiên về", g.TraitsOf(SectGear.TiersOf(b.B2)[3].Codes)));

        // Chuỗi và gợi ý theo mốc đứng trước vì hay tra nhất; chi tiết từng bậc dài nên để sau.
        AddSectEvolution(page, g, b);
        AddMilestones(page, c, g, b);
        AddSectTiers(page, g, b);
        AddLines(page, g, b);
        AddSynergies(page, c, g, b, skills);
        return page;
    }

    // ---------------- Bộ môn phái ----------------

    private static void AddSectEvolution(WikiPage page, GearBook g, BranchProfile b)
    {
        page.Heading("Bộ môn phái và cách tiến hoá");
        var tiers = SectGear.TiersOf(b.B2);
        page.Evolution("Từ cấp 50 đến chuyển sinh 10", tiers.Select((t, i) =>
        {
            var pieces = g.Pieces(t.Codes);
            return new WikiStep(t.Name, pieces, pieces.Min(p => p.ChuyenSinh), i == tiers.Count - 1, string.Join('\n', g.CostLines(t.Codes, code => SectCost(g, b, code))));
        }).ToList());
    }

    /// <summary>Vũ khí Trấn Phái nâng từ vũ khí Hoàng Kim, các món khác làm mới.</summary>
    private static GearCost? SectCost(GearBook g, BranchProfile b, int code) => code == 8600 + b.B2 ? g.Costs.Upgrade(7400 + b.B2, code) : g.Costs.Craft(code);

    private static void AddSectTiers(WikiPage page, GearBook g, BranchProfile b)
    {
        page.Heading("Chi tiết từng bậc đồ môn phái");
        var tiers = SectGear.TiersOf(b.B2);
        GearCost? CostOf(int code) => SectCost(g, b, code);
        var master = tiers[2].Codes.Select(CostOf).OfType<GearCost>().SelectMany(k => k.NpcUnits).ToHashSet();
        foreach (var t in tiers)
        {
            // Bậc cao bán ở cao thủ mọi phái; chỉ ghi người của phái mình, là người bán bộ cao cấp.
            var npcs = t.Codes.Select(CostOf).OfType<GearCost>().SelectMany(k => k.NpcUnits).Distinct().ToList();
            var npc = (npcs.Where(master.Contains).ToList() is { Count: > 0 } own ? own : npcs).Select(g.NpcName).Distinct().Take(3).ToList();
            var cost = g.CostLines(t.Codes, CostOf);
            var text = new List<string> { $"Đặc trưng: {g.TraitsOf(t.Codes)}." };
            if (cost.Count > 0) text.Add((npc.Count > 0 ? $"Làm ở {string.Join(", ", npc)}. " : "") + string.Join("; ", cost) + ".");
            if (t.Codes[0] == 8600 + b.B2) text.Add("Nâng thẳng từ vũ khí Hoàng Kim, giữ nguyên cường hóa và đá khảm.");
            var pieces = g.Pieces(t.Codes);
            int from = pieces.Min(p => p.ChuyenSinh), to = pieces.Max(p => p.ChuyenSinh);
            page.GearSet(t.Name, to == 0 ? $"Cấp {pieces.Max(p => p.Level)}" : Span(from, to), string.Join('\n', text), pieces, g.BonusLines(t.Codes), GearTraits.Summary(g.ModsOf(t.Codes)));
        }
        AddMaterials(page, g, tiers.SelectMany(t => t.Codes).Select(CostOf).OfType<GearCost>());
    }

    // ---------------- Theo mốc ----------------

    private static void AddMilestones(WikiPage page, WikiContext c, GearBook g, BranchProfile b)
    {
        var advisor = new BuildAdvisor(c.Db, g.Costs, b);
        page.Heading("Nên mặc gì ở từng mốc");
        page.Text("So bằng công thức của game với đồ chưa cường hóa. Phần trăm của hướng Cân bằng là so với hướng Dồn sát thương cùng mốc.");
        foreach (int cs in Milestones)
        {
            var attack = advisor.Best(cs, balanced: false);
            var balanced = advisor.Best(cs, balanced: true);
            bool same = attack.Codes.SequenceEqual(balanced.Codes);
            string when = cs == 0 ? "Cấp 100, chưa chuyển sinh" : RebirthText(cs);
            AddPick(page, g, b, $"{when}: {(same ? "cả hai hướng" : "dồn sát thương")}", "", attack.Codes);
            if (!same)
                AddPick(page, g, b, $"{when}: cân bằng", $"Sát thương {Pct(System.Math.Round(balanced.Damage / attack.Damage, 2))}, độ trụ {Pct(System.Math.Round(balanced.Toughness / attack.Toughness, 2))}", balanced.Codes);
        }
    }

    private static void AddPick(WikiPage page, GearBook g, BranchProfile b, string title, string meta, IReadOnlyList<int> codes)
    {
        string names = string.Join(", ", codes.GroupBy(code => FamilyName(code, b.B2))
            .Select(x => $"{x.Key} ({string.Join(", ", x.Select(code => UiTextFormatter.Slot(g.Costs.Item(code)!.Slot).ToLowerInvariant()))})"));
        page.GearSet(title, meta, names + ".", g.Pieces(codes), g.BonusLines(codes, withName: true), System.Array.Empty<(string, string)>());
    }

    private static string FamilyName(int code, int b2)
        => SectGear.TiersOf(b2).FirstOrDefault(t => t.Codes.Contains(code)) is { } tier
            ? tier.Codes.Length > 1 ? $"{tier.Name} môn phái" : tier.Name
            : GearFamilies.Of(code)?.Name ?? "";

    // ---------------- Chuỗi ngoài môn phái ----------------

    private static void AddLines(WikiPage page, GearBook g, BranchProfile b)
    {
        page.Heading("Chuỗi nâng cấp ngoài môn phái");
        page.Text("Chỉ hiện những món hợp nhánh này. Bấm vào tên một bậc để xem cả dòng, nơi làm và nguyên liệu.");
        foreach (var line in GearFamilies.Lines)
            foreach (var path in line.Paths)
                page.Evolution($"{line.Name}: {GearFamilies.Get(path[^1]).Name}",
                    g.Steps(path, f => PickFor(g, b, f)));
    }

    /// <summary>Món của một bậc hợp với nhánh. Ô có nhiều loại theo tiềm năng thì chỉ giữ loại cộng tiềm năng chính.</summary>
    private static IEnumerable<int> PickFor(GearBook g, BranchProfile b, GearFamily f)
        => f.CodesFor(b.B2).Select(code => (Code: code, Item: g.Costs.Item(code))).Where(x => x.Item != null && BuildAdvisor.Suits(x.Item, b))
            .GroupBy(x => x.Item!.Slot).SelectMany(slot =>
            {
                double Main(ItemDefinition i) => i.BaseModifiers.Where(m => m.Stat == b.MainPotential).Sum(m => m.Value);
                double top = slot.Max(x => Main(x.Item!));
                return slot.Where(x => Main(x.Item!) >= top).Select(x => x.Code);
            });

    // ---------------- Liên hệ ----------------

    private static void AddSynergies(WikiPage page, WikiContext c, GearBook g, BranchProfile b, List<SkillDefinition> skills)
    {
        page.Heading("Liên hệ: món nào mạnh cùng chiêu nào");
        AddGateLink(page, g, skills, "Xg", 7901 + 5 * (b.B2 - 1), "bật thêm hiệu ứng ẩn của");
        AddGateLink(page, g, skills, "XF", 8600 + b.B2, "tăng lực tấn công của");
        foreach (bool nham in new[] { true, false })
        {
            var info = KinhMachCatalog.GetSectUltimateInfo(b.Sect.Id, b.Branch.Id, nham);
            page.Entry("", nham ? "Huyệt cuối mạch Nhâm" : "Huyệt cuối mạch Đốc", "Kinh Mạch · trị số mỗi tầng", $"{info.Prefix.TrimStart(' ', '-')}{info.ValuePerLevel}{info.Suffix}.", "grow/kinhmach");
        }
        AddSpirits(page, b);

        page.Heading("Chiêu nên ưu tiên và Yếu Quyết đi kèm");
        page.Text($"Thứ tự theo bộ tự đánh có sẵn của game. Trị số Yếu Quyết là khi Mật Tịch mở đủ {YeuQuyetRules.SlotCountMax} ô.");
        var byId = skills.ToDictionary(k => k.Id);
        int rank = 0;
        foreach (string id in c.Db.GetAutoPreset(b.Sect.Id, b.Branch.Id)?.Priority ?? new())
            if (byId.TryGetValue(id, out var k)) page.Entry(k.IconPath, k.Name, $"Ưu tiên {++rank}", YeuQuyetText(b.B2, k.Slot));

        page.Heading("Xem thêm")
            .Entry(page.Icon, "Kỹ năng của nhánh", "", "Mô tả đầy đủ và điều kiện học.", BranchId(b.Sect.Id, b.Branch.Id))
            .Entry("", "Các dòng trang bị", "", "So các dòng với nhau.", "gear")
            .Entry("", "Cường hóa, khảm đá và uẩn linh", "", "Làm đồ đang mặc mạnh thêm.", "grow/enhance")
            .Entry("", "Mật Tịch và Yếu Quyết", "", "Nhận và nâng ở đâu.", "grow/mattich");
    }

    private static string YeuQuyetText(int b2, int slot)
    {
        if (YeuQuyetRules.Row(b2, slot - 1) is not { } row) return "";
        const int tier = YeuQuyetRules.SlotCountMax;
        // Vài dòng không có trị số trong bảng, khi đó chỉ ghi mô tả.
        static string Line(string desc, double value) => LowerFirst(desc) + (value > 0 ? $": {value}." : ".");
        return $"{row.Name}: {Line(row.Desc, row.QdBase + tier * row.QdPer)}" +
            (row.CaoCapDesc.Length > 0 ? $"\nCao Cấp: {Line(row.CaoCapDesc, row.QoBase + tier * row.QoPer)}" : "");
    }

    /// <summary>Chiêu có hiệu ứng chỉ bật khi mặc món này (cờ Xg của nón Hoàng Kim, XF của vũ khí Trấn Phái).</summary>
    private static void AddGateLink(WikiPage page, GearBook g, List<SkillDefinition> skills, string gate, int code, string verb)
    {
        var linked = skills.Where(k => k.MatTich.Any(m => m.Gate == gate)).ToList();
        if (linked.Count == 0 || g.Piece(code) is not { } piece) return;
        page.Entry(linked[0].IconPath, piece.Name, $"{UiTextFormatter.Slot(piece.Slot)} · {RebirthText(piece.ChuyenSinh).ToLowerInvariant()}",
            $"Mặc vào thì {verb} {string.Join(", ", linked.Select(k => k.Name))}.");
    }

    /// <summary>Thuộc tính uẩn linh hợp hướng sát thương của nhánh ở cấp cao nhất; chỉ số lấy từ GearSpirit.</summary>
    private static void AddSpirits(WikiPage page, BranchProfile b)
    {
        const int level = 6;
        bool phys = b.Kind == DamageKind.Physical;
        var picks = new (EquipSlot Slot, int Variant)[] { (EquipSlot.Helm, phys ? 9 : 10), (EquipSlot.Armor, phys ? 13 : 14), (EquipSlot.Pants, phys ? 13 : 14) };
        page.Entry("", "Uẩn linh nên tìm", $"Trị số ở cấp {level}",
            string.Join('\n', picks.Select(p => $"{UiTextFormatter.Slot(p.Slot)}: {GearTraits.Line(new GearSpirit(level, p.Variant).Modifiers(p.Slot))}.")), "grow/enhance");
    }
}

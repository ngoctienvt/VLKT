using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core.Wiki;

namespace VLKT.Core;

/// <summary>Cơ chế riêng của ải mà boss đứng (CoopDungeonMechanics), viết cho người chơi. Khoá là MechanicType của ải.</summary>
public static class BossMechanicNotes
{
    private static readonly Dictionary<string, BossNote[]> ByMechanic = new()
    {
        ["tang_kiem_ngu_hanh"] = new[]
        {
            new BossNote("Trước trận", "Boss bị phong ấn, bất tử cho tới khi cắm đủ 5 Du Long Kiếm vào 5 kiếm đài.", "Ghi lại thứ tự ngũ hành lúc rút kiếm rồi cắm đúng thứ tự đó."),
            new BossNote("Mỗi lần cắm sai", $"Công kích boss ×{WikiContext.Num(SwordAltarRitual.WrongAttackMult)} và giảm thêm {SwordAltarRitual.WrongDamageImmunity * 100:0}% sát thương nhận vào, cộng dồn. Chỉ số trong bảng này chưa tính phần đó.", "Để một người giữ thứ tự và gọi cho cả đội."),
        },
        ["tang_kiem_kiem_ma"] = new[]
        {
            new BossNote("Mỗi 90 giây", "Gọi 9 Kiếm Hồn, tồn tại 30 giây.", "Dọn nhanh hoặc chạy vòng tới khi chúng tan."),
            new BossNote("Sau 3 phút", "Boss mất hệ Âm, đổi sang ngẫu nhiên một trong Kim, Mộc, Thủy, Hỏa, Thổ.", "Xem lại hệ của boss trên bảng này để đổi người khắc hệ lên đánh."),
        },
        ["tqc_ai1_li_yen"] = new[] { new BossNote("Mỗi 120 giây", "12 Li Yên Nữ Tướng xuất hiện. Không diệt hết trong 120 giây là thua ải.", "Bỏ boss, dồn sức dọn Nữ Tướng trước.") },
        ["tqc_ai2_ba_kieu"] = new[]
        {
            new BossNote("Cả trận", "Bá Kiều sống lại, phải hạ đủ 3 lần.", "Giữ chiêu mạnh cho lần thứ ba."),
            new BossNote("Mỗi 60 giây", "Gọi 10 Cấm Vệ Binh. Có từ 30 lính trên sân là thua ải.", "Dọn lính đều đặn, đừng để dồn sang đợt thứ ba."),
        },
        ["tqc_ai3_song_boss"] = new[]
        {
            new BossNote("Mỗi 10 giây", "Hai boss cách nhau từ 2,3 m: cả đội mất 10% sinh lực tối đa. Từ 7,8 m: mất 40%.", "Kéo Phong Dương và Vân Thùy đứng sát nhau."),
            new BossNote("Khi một boss chết", "Cả đội mất 40% sinh lực tối đa mỗi 10 giây.", "Đánh đều cả hai rồi hạ gần như cùng lúc."),
        },
        ["tqc_ai4_dia_huyen"] = new[] { new BossNote("Mỗi 30 giây", "Một nửa sân nổ, mất 99% sinh lực tối đa, luân phiên phải trước rồi tới trái. Báo trước 5 giây, kèm 4 Tứ Đại Tiện Nhân.", "Thấy vùng đỏ thì chạy ngay sang nửa sân còn lại.") },
        ["tqc_ai5_tiet_hoanh"] = new[] { new BossNote("Tới khi còn 30% sinh lực", "Boss không nhận sát thương thường.", "Dẫn boss tới gần Tử Quang Các Cơ Quan (trong 5,5 m) rồi phá, mỗi cái trừ 7% sinh lực boss.") },
        ["tqc_ai6_hoa_vu"] = new[]
        {
            new BossNote("Mỗi 10 giây", "Cả đội mất 10% sinh lực tối đa, cộng thêm đúng phần chênh lệch % sinh lực giữa Hỏa Vũ và Lưu Quang.", "Giữ sinh lực hai boss bằng nhau."),
            new BossNote("Khi một boss chết", "Cả đội mất 90% sinh lực tối đa mỗi 10 giây.", "Hạ hai boss gần như cùng lúc."),
        },
        ["tmt_ai1_tu_mon"] = new[] { new BossNote("Trước trận", "Phải phá 4 cửa. Phá trúng Trận Nhãn khi còn cửa khác thì nó sống lại với 130% sinh lực, các cửa còn lại hồi đầy.", "Đọc kênh chat để biết cửa nào là Trận Nhãn và phá nó cuối cùng.") },
        ["tmt_ai2_phao_dai"] = new[] { new BossNote("Mỗi 3 giây", "Cả đội mất 15% sinh lực tối đa chừng nào còn Pháo Đài.", "Phá 2 Pháo Đài trước khi đánh boss.") },
        ["tmt_ai3_te_dan"] = new[] { new BossNote("Trước trận", "Phá 2 Tế Đàn để gọi boss. Chạm vào vòng Cơ Quan đang chạy thì bị đưa về đầu ải.", "Né các vòng tím; chúng biến mất khi phá xong 2 Tế Đàn.") },
        ["tvtc_ai2_ho_tong"] = new[] { new BossNote("Trước trận", "Hộ tống Vô Ưu Thư Sinh qua 7 đợt phục kích, mỗi đợt 5 Mật Thám. Thư Sinh chết là thua ải.", "Đi sát Thư Sinh và dọn Mật Thám ngay khi xuất hiện.") },
        ["tvtc_ai4_ngu_hon_thach"] = new[] { new BossNote("Trước trận", $"Mỗi {StoneFormation.IntervalSeconds:0} giây một Ngự Hồn Thạch, {StoneFormation.Waves} lần. Quá {StoneFormation.MaxAlive} viên cùng lúc là thua ải.", "Phá từng viên ngay khi xuất hiện.") },
        ["npd_ai4_phan_don"] = new[] { new BossNote("5 phút đầu", "Thiên Môn Thuẫn phản lại 100% sát thương bạn gây ra.", "Đứng gần boss và dùng Hắc Khuyển Linh Huyết để phá thuẫn, hoặc đợi hết 5 phút.") },
    };

    /// <summary>Loại ải có ghi chú, để test đối chiếu với dungeons.json.</summary>
    public static IReadOnlyCollection<string> KnownMechanics => ByMechanic.Keys;

    public static IReadOnlyList<BossNote> For(ContentDatabase db, string unitId)
    {
        var notes = new List<BossNote>();
        foreach (var stage in db.Dungeons.Values.SelectMany(d => d.Stages).Where(s => WikiBuilder.StageBosses(s).Contains(unitId)))
        {
            if (stage.MechanicType is { Length: > 0 } type && ByMechanic.TryGetValue(type, out var own)) notes.AddRange(own);
            notes.AddRange(PartnerNotes(db, stage, unitId));
            if (stage.BossLifetimeSeconds > 0) notes.Add(Expires(stage.BossLifetimeSeconds));
        }
        double limit = unitId switch
        {
            QuyMonZone.HuyetLien => QuyMonZone.HuyetLienLifetime, QuyMonZone.SatLuc => SatLucRules.BossLifetimeSeconds,
            QuyMonZone.VanCot => QuyMonZone.VanCotLifetime, QuyMonZone.LaThien => QuyMonZone.LaThienLifetime, _ => 0,
        };
        if (limit > 0) notes.Add(Expires(limit));
        return notes.Distinct().ToList();
    }

    private static BossNote Expires(double seconds) => new($"Sau {WikiContext.Time(seconds)}", "Boss biến mất nếu chưa bị hạ.", "Vào trận với đủ người và thuốc.");

    private static IEnumerable<BossNote> PartnerNotes(ContentDatabase db, DungeonStageDef stage, string unitId)
    {
        var extras = stage.ExtraBosses ?? new List<DungeonBossSpawnDef>();
        string Name(string id) => id == stage.BossUnitId ? stage.BossName : extras.First(b => b.UnitId == id).Name;
        var together = WikiBuilder.StageBosses(stage).Where(id => id != unitId && (extras.FirstOrDefault(b => b.UnitId == id)?.SpawnDelaySeconds ?? 0) <= 0).Select(Name).ToList();
        if (together.Count > 0) yield return new("Cả trận", $"Cùng xuất hiện với {string.Join(", ", together)}.");
        foreach (var late in extras.Where(b => b.SpawnDelaySeconds > 0 && b.UnitId != unitId))
            yield return new($"Sau {WikiContext.Time(late.SpawnDelaySeconds)}", $"{late.Name} vào trận" + (late.SkipWhenDead is { Count: > 0 } ? ", hoặc sớm hơn nếu các boss trước đã gục." : "."), "Hạ boss hiện tại trước giờ đó.");
    }
}

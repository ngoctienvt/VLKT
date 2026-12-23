namespace VLKT.Core;

public sealed record CompanionEssence(int Type, int Aptitude);

// zCP dispatches by the map item index, independent of localized shop names.
public static class MapItemUse
{
    public static bool Handles(int id) => CompanionTraining.Handles(id) || id is 135 or >= 142 and <= 152 or 192 or >= 194 and <= 199
        or >= 208 and <= 214 or >= 250 and <= 267 or 323 or 324 or >= 355 and <= 362 or 394 or 395 or >= 401 and <= 407 or 494 or 495;

    public static (bool used, string message) Use(RepeatableQuestEnv env, int id, string name)
    {
        if (!Handles(id) || env.CountItem(id) < 1) return (false, "Không tìm thấy vật phẩm.");
        var p = env.Prog;
        var rng = env.Rng;
        string message;
        switch (id)
        {
            case 191 or >= 105 and <= 118 or >= 246 and <= 249:
                var learned = p.CompanionTraining.Use(id);
                if (!learned.used) return learned;
                message = learned.message;
                break;
            case 135:
                if (env.Hero.ChuyenSinh < 1) return (false, "Cần chuyển sinh để dùng Tiên Linh Quả.");
                int energy = RepeatableQuestConst.FZ + 4 * RepeatableQuestConst.Fh * env.Hero.ChuyenSinh;
                p.ChanKhi += energy;
                message = $"+{energy:N0} chân khí.";
                break;
            case 142:
                p.HiepNghia = Math.Min(180000, p.HiepNghia + 100);
                message = "Đã dùng Lệnh Bài Cống Hiến Bang.";
                break;
            case >= 143 and <= 145:
                int amount = 5000 << (id - 143);
                p.GuildFund += amount;
                message = $"Ngân quỹ bang hội +{amount:N0}.";
                break;
            case >= 146 and <= 150:
                if (env.Hero.Buffs.ActiveBuffs.Any(b => b.Def.Id == "thien_menh"))
                    return (false, "Không thể dùng hai Thiên Mệnh Đan cùng lúc.");
                int grade = id - 145;
                env.Hero.Buffs.Replace(new BuffDefinition { Id = "thien_menh", Name = name, Duration = 600,
                    Dispellable = false, Modifiers = [new("dan", StatKey.NgoaiCong, 100*grade),
                        new("dan", StatKey.NoiKich, 100*grade), new("dan", StatKey.NgoaiPhong, 5+5*grade),
                        new("dan", StatKey.NoiPhong, 5+5*grade), new("dan", StatKey.MaxHpPct, .12+.03*grade, true)] }, "");
                message = $"Đã dùng {name} trong 10 phút.";
                break;
            case 151 or 152:
                if (p.MatTichLevel is <= 0 or >= 100) return (false, "Cần Mật Tịch cấp 1 đến 99.");
                if (rng.NextDouble()*100 <= (id == 151 ? 30 : 80) + p.MatTichChanceBonus)
                {
                    p.MatTichLevel++;
                    p.MatTichPower += 30;
                    p.MatTichChanceBonus = 0;
                    message = $"Mật Tịch tăng lên cấp {p.MatTichLevel}.";
                }
                else
                {
                    p.MatTichChanceBonus += 3;
                    message = $"Nâng cấp thất bại. Lần sau được cộng {p.MatTichChanceBonus}%.";
                }
                break;
            case 192:
                if (ResourceChests.Study(p, rng, out message)) break;
                if (p.HiepNghia < 180000)
                {
                    p.HiepNghia = Math.Min(180000, p.HiepNghia + 100);
                    message = "Đã nhận cống hiến bang.";
                }
                else if (rng.Next(2) == 0)
                {
                    int silver = rng.Next(4000, 6001);
                    env.GiveBac(silver);
                    message = $"+{silver:N0} bạc.";
                }
                else
                {
                    int bonus = rng.Next(2000, 4001);
                    p.ChanKhi += bonus;
                    message = $"+{bonus:N0} chân khí.";
                }
                break;
            case >= 194 and <= 199:
                if (p.CompanionEssences.Count >= 4) return (false, "Đã đầy 4 ô Chân Nguyên Đồng Hành.");
                int tier = id - 193;
                int min = 10 * tier;
                int aptitude = rng.Next(min, (tier switch { 5 => 80, 6 => 120, _ => min + 20 }) + 1);
                int type = rng.Next(Math.Max(1, 4 * tier - 4), 4 * tier);
                p.CompanionEssences.Add(new(type, aptitude));
                message = $"Nhận Chân Nguyên Đồng Hành số {type}, tư chất {aptitude}/120.";
                break;
            case 208:
                if (p.UsedAncientGinseng) return (false, "Nhân Sâm Vạn Năm chỉ được dùng một lần.");
                p.UsedAncientGinseng = true;
                message = "Tất cả thuộc tính +100.";
                break;
            case >= 209 and <= 214:
                env.GiveBac(2 * RepeatableQuestConst.FZ);
                message = "Nhận 20 vàng.";
                break;
            case >= 250 and <= 267:
                var spirit = GearSpirit.Apply(env.Inv, id, rng);
                if (!spirit.used) return spirit;
                message = spirit.message;
                break;
            case 323 or 324 or 394 or 395:
                int book = id switch { 323 => rng.Next(6,11), 324 => rng.Next(11,16), 394 => rng.Next(16,20), _ => 20 };
                int fragments = JianghuTomeRules.Learn(p, book, out message);
                if (fragments > 0) env.GiveItem(242, fragments);
                break;
            case 355 or 356 or 357 or 362:
                int herbs = id == 362 ? 120 : (id - 354) * 3;
                var draws = new int[10];
                if (id == 362) Array.Fill(draws, 12);
                else for (int i = 0; i < herbs; i++) draws[rng.Next(10)]++;
                for (int i = 0; i < draws.Length; i++)
                    if (p.CraftResources.GetValueOrDefault($"KjFc:{i+1}") > int.MaxValue - draws[i])
                        return (false, "Kho thảo dược đã đầy.");
                for (int i = 0; i < draws.Length; i++)
                    if (draws[i] > 0)
                    {
                        string key = $"KjFc:{i+1}";
                        p.CraftResources[key] = p.CraftResources.GetValueOrDefault(key) + draws[i];
                    }
                message = $"Nhận {herbs} thảo dược.";
                break;
            case 358:
                if (p.BatBaoUses >= 10) return (false, "Bánh Ít Bát Bảo chỉ được dùng 10 lần.");
                p.BatBaoUses++;
                env.Hero.Potentials.UnspentPoints += 40;
                message = "Tiềm năng +40.";
                break;
            case 359 or 360 or 361:
                string keyId = $"food_{id}";
                if (env.Hero.Buffs.ActiveBuffs.Any(b => b.Def.Id == keyId))
                    return (false, "Dược phẩm vẫn còn hiệu quả!");
                var stat = id switch { 359 => StatKey.SucManh, 360 => StatKey.NoiCong, _ => StatKey.GanCot };
                var buff = new BuffDefinition { Id = keyId, Name = name, Duration = 300, Dispellable = false,
                    Modifiers = [new(keyId, stat, 120)] };
                if (id == 361) buff.Modifiers.Add(new(keyId, StatKey.MaxHp, 4000));
                env.Hero.Buffs.Replace(buff, "");
                message = $"Đã dùng {name} trong 300 giây.";
                break;
            case >= 401 and <= 407:
                int gem = rng.Next(1, 5);
                if (EventNpcRules.AddGem(p, gem, id - 400, 1) == 0) return (false, "Kho đá quý đã đầy.");
                message = $"Nhận {EventNpcRules.GemTypeNames[gem-1]} cấp {id-400}.";
                break;
            case 494:
                if (p.HoaCanhLevel >= 6 || p.HoaCanhMeridian != 10)
                    return (false, "Cần mở đủ 10 mạch Hóa Cảnh và chưa đạt cấp 6.");
                p.HoaCanhLevel++;
                p.HoaCanhMeridian = 0;
                env.Hero.Potentials.UnspentPoints += 130;
                message = $"Hóa Cảnh cấp {p.HoaCanhLevel}, tiềm năng +130.";
                break;
            case 495:
                p.HoaCanhExp += ExperienceRate.Of(RepeatableQuestConst.FZ);
                message = $"Kinh nghiệm Hóa Cảnh +{UiTextFormatter.Number(ExperienceRate.Of(RepeatableQuestConst.FZ))}.";
                break;
            default: return (false, "Không thể sử dụng.");
        }
        if (!env.TakeItem(id)) throw new InvalidOperationException($"Missing item after validation: {id}");
        return (true, message);
    }
}

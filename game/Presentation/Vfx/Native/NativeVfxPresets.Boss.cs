namespace VLKT.Presentation.Vfx.Native;

public static partial class NativeVfxPresets
{
    /// <summary>Hình giữ dáng gốc của chiêu boss (binh khí, sinh vật, hoa, lửa lốc, trận đồ, Phật môn).</summary>
    private static NativePreset? CreateBoss(string name) => name switch
    {
        "dream_sword" => new SwordDropPreset(SwordDropLook.Dream),
        "frost_colossus" => new SwordDropPreset(SwordDropLook.Colossus),
        "frostfall_sword" => new SwordDropPreset(SwordDropLook.Frostfall),
        "thunderfall_sword" => new SwordDropPreset(SwordDropLook.Thunderfall),
        "tassel_spear" => new TasselSpearPreset(),
        "dragon_saber" => new DragonSaberPreset(),
        "whirling_blade" => new WhirlingBladePreset(),
        "ember_sickle" => new ShadowSicklePreset(venom: false),
        "venom_sickle" => new ShadowSicklePreset(venom: true),
        "jade_shuriken" => new JadeShurikenPreset(),
        "spirit_wolf" => new SpiritWolfPreset(),
        "fire_dragon" => new FireDragonPreset(),
        "bat_swarm" => new BatSwarmPreset(),
        "golden_butterfly" => new GoldenButterflyPreset(small: false),
        "golden_butterfly_small" => new GoldenButterflyPreset(small: true),
        "rising_petals" => new RisingPetalsPreset(),
        "white_lotus" => new LotusPreset(LotusLook.White),
        "blood_lotus" => new LotusPreset(LotusLook.Blood),
        "frost_tornado" => new FrostTornadoPreset(),
        "lava_boulder" => new LavaBoulderPreset(),
        "fire_hoop" => new FireHoopPreset(),
        "fire_hoop_field" => new FireHoopFieldPreset(4.6875f, 1f),
        "fel_gate" => new FelGatePreset(),
        "tai_chi_disc" => new TaiChiDiscPreset(),
        "tai_chi_wheel" => new TaiChiWheelPreset(),
        "tai_chi_seal" => new TaiChiSealPreset(),
        "ink_tai_chi" => new InkTaiChiPreset(2.34375f),
        "ink_tai_chi_wave" => new InkTaiChiPreset(3.90625f),
        "ink_tai_chi_wide" => new InkTaiChiPreset(12.5f),
        "golden_van" => new GoldenVanPreset(),
        "vajra_flame_field" => new VajraFlamePreset(4.6875f, 1f),
        "vajra_flame_slow_field" => new VajraFlamePreset(4.6875f, 2f),
        "woodfish_field" => new WoodFishFieldPreset(6.25f, 0.5f),
        "golden_bell" => new GoldenBellPreset(),
        "octagon_wall" => new OctagonWallPreset(),
        "ancient_burst" => new AncientBurstPreset(),
        _ => null,
    };
}

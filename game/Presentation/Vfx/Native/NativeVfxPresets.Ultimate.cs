namespace VLKT.Presentation.Vfx.Native;

public static partial class NativeVfxPresets
{
    /// <summary>Hình riêng của các chiêu trấn phái (phím Z).</summary>
    public static readonly string[] UltimateNames =
    {
        "dragon_gather", "dragon_palm", "emperor_dragon", "coiling_spear_dragon", "spear_fan",
        "phoenix_draw", "king_phoenix", "phoenix_dance",
        "thousand_hand_buddha", "golden_pulse", "golden_pulse_wide", "marrow_sutra", "sutra_thunder", "tathagata", "tathagata_palm", "tathagata_palm_great",
        "bodhisattva_lotus", "lotus_breath", "tai_chi_divine", "tai_chi_sword_wheel", "tai_chi_sword_volley",
        "nine_tail_gather", "nine_tail_fox", "iron_lotus", "star_absorb_shuriken", "staff_array",
    };

    private static NativePreset? CreateUltimate(string name) => name switch
    {
        "dragon_gather" => new DragonGatherPreset(),
        "dragon_palm" => new DragonPalmPreset(great: false),
        "emperor_dragon" => new DragonPalmPreset(great: true),
        "coiling_spear_dragon" => new CoilingSpearPreset(),
        "spear_fan" => new SpearFanPreset(),
        "phoenix_draw" => new PhoenixDrawPreset(),
        "king_phoenix" => new KingPhoenixPreset(),
        "phoenix_dance" => new PhoenixDancePreset(),
        "thousand_hand_buddha" => new ThousandHandBuddhaPreset(),
        "golden_pulse" => new GoldenPulsePreset(6.25f),
        "golden_pulse_wide" => new GoldenPulsePreset(9.375f),
        "marrow_sutra" => new MarrowSutraPreset(),
        "sutra_thunder" => new LightningImpactPreset(new(1, 1.0f, 0, 0, 1.8f, false, 4, 1.6f, 0.15f, -1, 0, 0.02f, 5, 0, 0, 0), NativePalette.Metal),
        "tathagata" => new TathagataPreset(),
        "tathagata_palm" => new TathagataPalmPreset(great: false),
        "tathagata_palm_great" => new TathagataPalmPreset(great: true),
        "bodhisattva_lotus" => new BodhisattvaLotusPreset(),
        "lotus_breath" => new LotusBreathPreset(),
        "tai_chi_divine" => new TaiChiDivinePreset(),
        "tai_chi_sword_wheel" => new TaiChiSwordWheelPreset(),
        "tai_chi_sword_volley" => new TaiChiSwordVolleyPreset(),
        "nine_tail_gather" => new NineTailFoxPreset(gather: true),
        "nine_tail_fox" => new NineTailFoxPreset(gather: false),
        "iron_lotus" => new IronLotusPreset(),
        "star_absorb_shuriken" => new StarAbsorbShurikenPreset(),
        "staff_array" => new StaffArrayPreset(),
        _ => null,
    };
}

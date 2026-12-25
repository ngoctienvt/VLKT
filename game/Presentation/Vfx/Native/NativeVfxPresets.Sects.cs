using System;
using System.Collections.Generic;
using T = VLKT.Presentation.Vfx.Native.SectTone;

namespace VLKT.Presentation.Vfx.Native;

public static partial class NativeVfxPresets
{
    private static Func<NativePreset> Hit(StrikeSpec s) => () => new SchoolStrikePreset(s);
    private static Func<NativePreset> Fly(BoltSpec s) => () => new SchoolBoltPreset(s);
    private static Func<NativePreset> Ward(WardSpec s) => () => new SchoolWardPreset(s);

    /// <summary>Hình các chiêu thường của Cái Bang, Dương Gia, Võ Đang và Thiếu Lâm; bán kính lấy đúng vùng trúng của chiêu.</summary>
    private static readonly Dictionary<string, Func<NativePreset>> MartialArts = new()
    {
        // Cái Bang – Ô Y (trúc bổng)
        ["staff_flurry"] = Hit(new(T.Beggar, 1.7f, StrikeMove.Cross, Motif.Staff, 2, 1.9f, 0.08f, 0.6f, Arcs: 4, Puffs: 0)),
        ["stealing_hand"] = Hit(new(T.Gale, 1.5f, StrikeMove.Converge, Motif.Palm, 3, 0.75f, 0.2f, 0.9f, Arcs: 4)),
        ["stealing_touch"] = Hit(new(T.Beggar, 1.1f, StrikeMove.Cross, Arcs: 3, Puffs: 0, Seconds: 0.7f)),
        ["loach_mud"] = Ward(new(T.Mud, 1.5f, Ribbons: 7, Puffs: 8, Motif: Motif.Rock, Count: 8, Size: 0.12f, Turn: 3.4f)),
        ["dragon_phoenix_swap"] = Ward(new(T.Beggar, 1.6f, Motif: Motif.Staff, Count: 3, Size: 1.7f, Flight: WardFlight.Guard, Ribbons: 6, Turn: 7)),
        ["beggar_rest"] = Ward(new(T.Jade, 1.5f, 2.2f, Motif.Leaf, 14, 0.24f, Ribbons: 4, Puffs: 4, Turn: 1.6f)),
        ["armour_breaker"] = Hit(new(T.Beggar, 2.1f, StrikeMove.Slam, Motif.Staff, 1, 2.6f, 0.14f, 1.1f, Arcs: 3, Light: 6)),
        ["armour_shards"] = Hit(new(T.Ember, 1.3f, StrikeMove.Cross, Arcs: 3, Puffs: 0, Seconds: 0.8f)),
        ["dog_beating"] = Hit(new(T.Beggar, 4.375f, StrikeMove.Slam, Motif.Staff, 3, 2.3f, 0.1f, 0.75f, Arcs: 3, Fronts: 4, Puffs: 5)),
        ["dog_beating_finish"] = Hit(new(T.Beggar, 5.625f, StrikeMove.Rise, Motif.Staff, 7, 2.4f, 0.08f, 0.9f, Arcs: 0, Fronts: 6, Puffs: 6)),
        ["heaven_exchange"] = Ward(new(T.Beggar, 1.6f, Ribbons: 6, Bell: 0.7f, Turn: 3)),
        ["kneeling_dragon_staff"] = Hit(new(T.Beggar, 7.03f, StrikeMove.Slam, Motif.Staff, 1, 4.6f, 0.2f, 1.6f, Arcs: 4, Fronts: 9, Puffs: 12, Light: 10)),
        // Cái Bang – Tịnh Y (quyền, rượu)
        ["tyrant_fist"] = Hit(new(T.Ember, 1.6f, StrikeMove.Converge, Motif.Palm, 2, 1.1f, 0.12f, 0.85f, Arcs: 3, Puffs: 4)),
        ["piercing_arm"] = Ward(new(T.Ember, 1.5f, Motif: Motif.Palm, Count: 4, Size: 0.6f, Flight: WardFlight.Orbit, Ribbons: 5, Turn: 5)),
        ["throat_lock"] = Hit(new(T.Wine, 6.56f, StrikeMove.Thrust, Motif.Palm, 1, 1.9f, 0.22f, 1.0f, Arcs: 4, Puffs: 6)),
        ["six_harmony_gather"] = Hit(new(T.Ember, 3.125f, StrikeMove.Converge, Motif.Palm, 6, 1.0f, 0.2f, 0.9f, Arcs: 0, Fronts: 5, Light: 7)),
        ["six_harmony_fist"] = Hit(new(T.Ember, 1.4f, StrikeMove.Cross, Arcs: 4, Puffs: 0, Seconds: 0.8f)),
        ["drunken_roar"] = Hit(new(T.Wine, 6.25f, StrikeMove.Burst, Arcs: 0, Fronts: 12, Hit: 0.05f, Seconds: 1.5f, Puffs: 12, Light: 8)),
        ["drunken_butterflies"] = Ward(new(T.Wine, 1.7f, 2f, Motif.Butterfly, 12, 0.42f, Ribbons: 5)),
        ["mountain_palm"] = Hit(new(T.Ember, 1.8f, StrikeMove.Converge, Motif.Palm, 1, 1.7f, 0.1f, 0.7f, Arcs: 2, Puffs: 0)),

        // Dương Gia – Cung Kỵ
        ["volley_arrow"] = Fly(new(T.Moon, 0.45f, Motif.Arrow, 1, 1.3f, Fans: 1, Tail: 2.8f, Puffs: 2)),
        ["returning_dragon_arrow"] = Fly(new(T.Dusk, 0.8f, Motif.Arrow, 1, 2f, Fans: 3, Tail: 4.2f, Plume: Motif.Feather, Plumes: 10, Spin: 12)),
        ["cloud_piercing_rain"] = Hit(new(T.Dusk, 3.9f, StrikeMove.Rain, Motif.Arrow, 22, 1.5f, 0.3f, 1.4f, Arcs: 0, Fronts: 4, Puffs: 6, Light: 7)),
        ["righteous_arrow"] = Fly(new(T.Tide, 0.7f, Motif.Arrow, 1, 1.9f, Fans: 3, Tail: 4, Plume: Motif.Feather, Plumes: 8)),
        ["righteous_field"] = Ward(new(T.Tide, 4.69f, 8, Motif.Arrow, 12, 1.2f, WardFlight.Fall, Ribbons: 9, Beat: 1, Height: 2.8f)),
        ["metal_breaker_arrow"] = Fly(new(T.Moon, 1.2f, Motif.Arrow, 1, 3.4f, Fans: 5, Tail: 6, Puffs: 6, Light: 6, Spin: 9)),
        ["gate_shield"] = Ward(new(T.Spear, 1.6f, 5, Motif.Arrow, 8, 1.3f, WardFlight.Guard, Ribbons: 5, Bell: 0.3f)),
        ["gate_shield_beat"] = Hit(new(T.Spear, 2.2f, StrikeMove.Burst, Motif.Feather, 8, 0.4f, 0.03f, 0.8f, Arcs: 0, Fronts: 4, Puffs: 0)),
        ["gate_arrow"] = Fly(new(T.Spear, 0.5f, Motif.Arrow, 1, 1.5f, Fans: 2, Tail: 3.4f, Puffs: 2)),
        ["fleeting_light_draw"] = Ward(new(T.Moon, 1.7f, 2.2f, Motif.Feather, 14, 0.4f, Ribbons: 6, Turn: 4)),
        ["fleeting_light_arrow"] = Fly(new(T.Moon, 0.45f, Motif.Arrow, 1, 1.2f, Fans: 0, Tail: 3.4f, Puffs: 0)),
        ["rainbow_fall_arrow"] = Hit(new(T.Frost, 4.69f, StrikeMove.Rise, Motif.Ice, 18, 2.2f, 0.12f, 1.5f, Arcs: 0, Fronts: 7, Plume: Motif.Feather, Plumes: 14, Puffs: 9, Light: 8)),
        // Dương Gia – Thương Kỵ
        ["wind_breaking_spear"] = Hit(new(T.Spear, 2.6f, StrikeMove.Thrust, Motif.Spear, 2, 2.4f, 0.08f, 0.55f, Arcs: 2, Puffs: 2)),
        ["spear_hit"] = Hit(new(T.Spear, 1.3f, StrikeMove.Cross, Arcs: 2, Puffs: 0, Seconds: 0.65f)),
        ["wolf_rush_spear"] = () => new WolfRushPreset(),
        ["heaven_sweep_spear"] = Hit(new(T.Spear, 4.69f, StrikeMove.Sweep, Motif.Spear, 4, 2.8f, 0.1f, 1.6f, Arcs: 5, Fronts: 4, Puffs: 8)),
        ["heaven_sweep_finish"] = Hit(new(T.Spear, 6.25f, StrikeMove.Slam, Motif.Spear, 6, 2.9f, 0.14f, 1.5f, Arcs: 3, Fronts: 8, Puffs: 10, Light: 8)),
        ["cunning_step"] = Ward(new(T.Spear, 1.3f, 3, Motif.Feather, 8, 0.32f, Ribbons: 4, Puffs: 3, Calm: true, Turn: 4)),
        ["horse_charm"] = Ward(new(T.Gale, 1.4f, 3, Ribbons: 5, Puffs: 5, Calm: true, Turn: 4.5f)),
        ["battle_stance"] = Ward(new(T.Spear, 1.7f, 2f, Motif.Spear, 6, 2.2f, WardFlight.Guard, Ribbons: 4, Light: 5)),
        ["sea_turning_spear"] = Hit(new(T.Tide, 4.69f, StrikeMove.Slam, Motif.Spear, 1, 3.8f, 0.1f, 1.4f, Arcs: 4, Fronts: 8, Puffs: 9, Light: 8)),
        ["horse_stomp"] = Hit(new(T.Spear, 7.81f, StrikeMove.Rise, Motif.Rock, 9, 0.95f, 0.08f, 1.5f, Arcs: 0, Fronts: 10, Puffs: 14, Light: 8)),
        ["moon_star_guard"] = Ward(new(T.Spear, 1.9f, 3, Motif.Spear, 5, 1.9f, WardFlight.Orbit, Ribbons: 6, Turn: 6)),
        ["flying_star_spear"] = Hit(new(T.Spear, 1.6f, StrikeMove.Slam, Motif.Spear, 1, 2.3f, 0.12f, 0.8f, Arcs: 2, Puffs: 0)),
        ["army_guard"] = Ward(new(T.Spear, 1.35f, 8, Motif.Spear, 8, 1.8f, WardFlight.Guard, Ribbons: 4, Vans: 1, Puffs: 2, Calm: true, Turn: 1.6f)),

        // Võ Đang – Tục Gia (bút mực)
        ["seven_star_brush"] = Hit(new(T.Ink, 1.5f, StrikeMove.Cross, Arcs: 3, Puffs: 3, Seconds: 0.75f)),
        ["lesser_yang_wave"] = () => new LesserYangPreset(),
        ["six_breath_jade"] = Ward(new(T.Moon, 1.5f, 2f, Motif.Leaf, 8, 0.24f, Ribbons: 6, Bell: 0.2f)),
        ["lesser_yin_ink"] = () => new InkTaiChiPreset(2.34375f, motes: false),
        ["northern_dipper"] = Ward(new(T.Moon, 2.4f, 2.4f, Motif.Sword, 7, 1.5f, WardFlight.Guard, Ribbons: 6, Turn: 3, Light: 6)),
        ["supreme_clarity"] = Hit(new(T.Ink, 2.5f, StrikeMove.Cross, Arcs: 4, Puffs: 5, Seconds: 0.7f)),
        ["supreme_clarity_finish"] = Hit(new(T.Ink, 3.125f, StrikeMove.Slam, Arcs: 5, Fronts: 7, Puffs: 12, Seconds: 1.4f, Light: 6)),
        // Võ Đang – Đạo Gia (kiếm)
        ["sword_spark"] = Hit(new(T.Moon, 0.6f, StrikeMove.Burst, Arcs: 0, Puffs: 0, Seconds: 0.5f, Lift: 0)),
        ["wudang_sword"] = Fly(new(T.Moon, 0.7f, Motif.Sword, 1, 1.7f, 0, Fans: 2, Tail: 3.4f, Puffs: 2)),
        ["sword_hit"] = Hit(new(T.Moon, 1.2f, StrikeMove.Cross, Arcs: 2, Puffs: 0, Seconds: 0.65f)),
        ["supreme_purity_sword"] = Hit(new(T.Dharma, 1.875f, StrikeMove.Rise, Motif.Sword, 4, 2.1f, 0.05f, 0.8f, Arcs: 0, Fronts: 3, Puffs: 3)),
        ["setting_sun_gather"] = Ward(new(T.Ember, 1.6f, 3, Motif.Sword, 4, 1.5f, WardFlight.Guard, Ribbons: 5, Turn: 3)),
        ["setting_sun_sword"] = Fly(new(T.Ember, 1.6f, Motif.Sword, 1, 2.8f, Fans: 3, Tail: 5, Crescent: 1.0f, Puffs: 5, Light: 7)),
        ["thunder_blast"] = () => new LightningImpactPreset(new(3, 2.34f, 2.0f, 0.08f, 0.8f, false, 10, 2.4f, 0.3f, -1, 0, 0.05f, 9, 0, 0, 0)),
        ["thunder_call"] = () => new LightningImpactPreset(new(1, 0.8f, 0, 0, 0.6f, false, 5, 1.4f, 0.2f, -1, 0, 0.01f, 4, 0, 0, 0)),
        ["thunder_rush_sword"] = Hit(new(T.Moon, 2.34f, StrikeMove.Slam, Motif.Sword, 1, 3.4f, 0.1f, 1.1f, Arcs: 0, Fronts: 4, Puffs: 5, Light: 8)),
        ["dream_binding_swords"] = Hit(new(T.Orchid, 1.5f, StrikeMove.Rain, Motif.Sword, 56, 1.7f, 0.2f, 8, Arcs: 0, Fronts: 4, Puffs: 6)),
        ["tortoise_gather"] = Ward(new(T.Moon, 1.6f, 1.5f, Motif.Sword, 6, 1.5f, WardFlight.Guard, Ribbons: 5, Turn: 5)),
        ["tortoise_mark"] = Hit(new(T.Moon, 2.4f, StrikeMove.Converge, Arcs: 0, Fronts: 6, Hit: 0.1f, Seconds: 1.4f, Puffs: 6)),
        ["tortoise_sword"] = Hit(new(T.Moon, 0.7f, StrikeMove.Slam, Motif.Sword, 1, 2.6f, 0.16f, 1.4f, Arcs: 0, Puffs: 1)),
        ["falling_frost_swords"] = Hit(new(T.Frost, 1.5f, StrikeMove.Rain, Motif.Sword, 60, 1.7f, 0.2f, 8, Arcs: 0, Fronts: 4, Puffs: 7, Plume: Motif.None)),
        ["bagua_gather"] = () => new BaguaPreset(new(new("c4e2ff"), new("1d3f66"), 1.7f, 5f)),
        ["bagua_field"] = () => new BaguaPreset(new(new("c4e2ff"), new("1d3f66"), 5.16f, 2.6f, Beat: 0.5f)),
        ["bagua_sword"] = () => new TaiChiSealFlightPreset(new("8fc4ff")),
        ["bagua_blast"] = () => new BaguaPreset(new(new("c4e2ff"), new("1d3f66"), 7.5f, 1.3f, BlastAt: 0.03f, From: 0.69f, Turn: 0.7f)),
        ["bagua_gold"] = () => new BaguaPreset(new(new("ffd76a"), new("5a3d0a"), 4.6875f, 3.4f, BlastAt: 1.13f)),
        ["bagua_gold_small"] = () => new BaguaPreset(new(new("ffd76a"), new("5a3d0a"), 3.125f, 1.9f, BlastAt: 1f)),
        ["three_purities_gather"] = Ward(new(T.Dharma, 1.7f, 2, Motif.Sword, 3, 1.9f, WardFlight.Guard, Ribbons: 6, Turn: 4)),
        ["three_purities_sword"] = Fly(new(T.Dharma, 1.3f, Motif.Sword, 1, 3f, Fans: 3, Tail: 5, Crescent: 1.0f, Puffs: 4)),
        ["phantom_sword_rain"] = Hit(new(T.Frost, 2.34f, StrikeMove.Rain, Motif.Sword, 20, 1.8f, 0.2f, 1.4f, Arcs: 0, Fronts: 5, Puffs: 6, Light: 6)),

        // Thiếu Lâm – Tục Gia (đao, côn)
        ["demon_cleaver"] = Hit(new(T.Dharma, 1.8f, StrikeMove.Cross, Arcs: 3, Puffs: 0, Seconds: 0.7f)),
        ["iron_bell_shirt"] = Ward(new(T.Dharma, 1.3f, 4, Ribbons: 2, Vans: 1, Bell: 0.24f, Puffs: 1, Calm: true, Turn: 1.2f)),
        ["sacrifice_dash"] = Ward(new(T.Dharma, 1.6f, 1.4f, Ribbons: 6, Vans: 4, Turn: 5)),
        ["sacrifice_impact"] = Hit(new(T.Dharma, 3.75f, StrikeMove.Burst, Arcs: 0, Fronts: 7, Vans: 5, Puffs: 8, Seconds: 1.4f, Hit: 0.04f, Light: 8)),
        ["burning_wood_gather"] = Ward(new(T.Ember, 1.6f, 1.2f, Ribbons: 5, Vans: 3, Turn: 5)),
        ["burning_wood_saber"] = Fly(new(T.Ember, 1.56f, Fans: 3, Tail: 5, Crescent: 1.15f, Puffs: 6, Light: 7)),
        ["burning_wood_burst"] = Hit(new(T.Ember, 2.6f, StrikeMove.Burst, Arcs: 3, Fronts: 5, Puffs: 6, Vans: 1, Hit: 0.03f, Seconds: 1.3f, Light: 8)),
        ["golden_impact"] = Hit(new(T.Dharma, 1.3f, StrikeMove.Cross, Arcs: 2, Puffs: 0, Seconds: 0.75f)),
        ["mad_demon_staff"] = Hit(new(T.Dharma, 3.9f, StrikeMove.Slam, Motif.GoldStaff, 5, 2.6f, 0.2f, 1.2f, Arcs: 4, Fronts: 6, Puffs: 8, Light: 7)),
        ["impermanence_staff"] = Hit(new(T.Dharma, 6.25f, StrikeMove.Sweep, Motif.GoldStaff, 3, 3.4f, 0.1f, 1.4f, Arcs: 6, Fronts: 8, Puffs: 11, Light: 8)),
        ["bodhidharma_scripture"] = Hit(new(T.Dharma, 3.75f, StrikeMove.Burst, Arcs: 5, Fronts: 6, Vans: 1, Puffs: 8, Hit: 0.06f, Seconds: 1.3f, Light: 9)),
        ["prajna_field"] = Ward(new(T.Dharma, 9.375f, 8, Ribbons: 12, Vans: 6, Beat: 1, Puffs: 9, Height: 3.2f, Light: 7)),
        ["prajna_pulse"] = Hit(new(T.Dharma, 3.4f, StrikeMove.Burst, Arcs: 0, Fronts: 6, Vans: 1, Hit: 0.05f, Seconds: 1.5f, Puffs: 6)),
        ["prajna_bind"] = Hit(new(T.Dharma, 1.1f, StrikeMove.Converge, Arcs: 0, Fronts: 3, Vans: 1, Puffs: 2, Seconds: 1)),
        // Thiếu Lâm – Thiền Tông (khí công, bùa chú)
        ["tiger_breath"] = Fly(new(T.Dharma, 1.1f, Motif.Palm, 1, 1.7f, 0.4f, Fans: 5, Tail: 4.6f, Crescent: 0.7f, Puffs: 5)),
        ["qi_palm_spark"] = Hit(new(T.Dharma, 0.6f, StrikeMove.Burst, Arcs: 0, Puffs: 0, Seconds: 0.45f, Lift: 0)),
        ["five_turn_finger"] = Hit(new(T.Dharma, 1.6f, StrikeMove.Converge, Motif.Needle, 5, 1.6f, 0.22f, 1.2f, Arcs: 0, Fronts: 5, Vans: 1, Puffs: 4)),
        ["vajra_seal_fall"] = Hit(new(T.Dharma, 1.9f, StrikeMove.Slam, Motif.Palm, 1, 2.0f, 0.12f, 1.2f, Arcs: 2, Fronts: 5, Puffs: 5, Light: 6)),
        ["vajra_thunder"] = () => new LightningImpactPreset(new(3, 1.3f, 1.5f, 0.09f, 0.6f, false, 8, 3f, 0.3f, -1, 0, 0.05f, 7, 0, 0, 0), NativePalette.Metal),
        ["demon_breaking_mantra"] = Hit(new(T.Dharma, 1.8f, StrikeMove.Slam, Arcs: 2, Fronts: 5, Vans: 4, Hit: 0.08f, Seconds: 1.6f, Puffs: 5, Light: 7)),
        ["cassock_wave"] = Fly(new(T.Dharma, 1.9f, Fans: 6, Tail: 5, Crescent: 1.05f, Puffs: 7, Light: 6)),
        ["formless_body"] = Ward(new(T.Dharma, 1.35f, 4, Ribbons: 3, Vans: 2, Bell: 0.14f, Puffs: 2, Calm: true)),
        ["lion_roar"] = Hit(new(T.Dharma, 9.375f, StrikeMove.Burst, Arcs: 0, Fronts: 12, Hit: 0.02f, Seconds: 1.1f, Puffs: 10, Light: 9)),
        ["vajra_finger"] = Hit(new(T.Dharma, 4.69f, StrikeMove.Slam, Motif.Palm, 1, 4.2f, 0.28f, 1.5f, Arcs: 0, Fronts: 8, Puffs: 10, Light: 9)),
        ["vajra_gather"] = Ward(new(T.Dharma, 1.7f, 2, Ribbons: 6, Vans: 4, Turn: 4)),
        ["vajra_release"] = Hit(new(T.Dharma, 1.5f, StrikeMove.Burst, Arcs: 0, Fronts: 3, Puffs: 3, Seconds: 0.8f)),
        ["bodhi_ward"] = Ward(new(T.Dharma, 1.45f, 4, Motif.Leaf, 9, 0.24f, Ribbons: 3, Vans: 2, Bell: 0.16f, Puffs: 2, Calm: true, Turn: 1.4f)),
        // Thiếu Lâm – Võ Tông (quyền cước)
        ["seven_treasure_qi"] = Ward(new(T.Dharma, 1.25f, 4, Ribbons: 4, Puffs: 2, Calm: true, Turn: 1.8f)),
        ["hidden_dragon_qi"] = Ward(new(T.Ember, 1.3f, 4, Ribbons: 5, Puffs: 2, Calm: true, Turn: 3)),
        ["arhat_fist"] = Hit(new(T.Dharma, 1.4f, StrikeMove.Converge, Motif.Palm, 1, 1.1f, 0.08f, 0.6f, Arcs: 1, Puffs: 0)),
        ["kasyapa_kick"] = Hit(new(T.Ember, 1.5f, StrikeMove.Cross, Arcs: 4, Puffs: 2, Seconds: 0.65f)),
        ["skanda_fist"] = Hit(new(T.Ember, 1.5f, StrikeMove.Converge, Motif.Palm, 2, 1.1f, 0.08f, 0.65f, Arcs: 2, Puffs: 0)),
        ["manjusri_kick"] = Hit(new(T.Gale, 1.7f, StrikeMove.Cross, Arcs: 5, Puffs: 4, Seconds: 0.7f)),
        ["shadowless_leap"] = Ward(new(T.Ember, 1.6f, 1.1f, Ribbons: 7, Turn: 7)),
        ["shadowless_kick"] = Hit(new(T.Ember, 5.94f, StrikeMove.Burst, Arcs: 4, Fronts: 5, Hit: 0.04f, Seconds: 0.85f, Puffs: 5)),
        ["sumeru_palm"] = Fly(new(T.Dharma, 1.7f, Motif.Palm, 1, 2.6f, 1.2f, Fans: 6, Tail: 4, Puffs: 6, Light: 7)),
        ["dragon_claw_aura"] = Ward(new(T.Dharma, 1.25f, 4, Ribbons: 5, Puffs: 2, Calm: true, Turn: 4)),
    };

    private static NativePreset? CreateSect(string name)
        => MartialArts.TryGetValue(name, out var make) || GraceArts.TryGetValue(name, out make) ? make() : null;
}

using System;
using System.Collections.Generic;
using T = VLKT.Presentation.Vfx.Native.SectTone;

namespace VLKT.Presentation.Vfx.Native;

public static partial class NativeVfxPresets
{
    /// <summary>Hình các chiêu thường của Nga My (Phật gia), Thúy Yên và Đường Môn.</summary>
    private static readonly Dictionary<string, Func<NativePreset>> GraceArts = new()
    {
        // Nga My – Phật Gia (sen lam)
        ["jade_maiden_sword"] = Fly(new(T.Lotus, 0.8f, Motif.Sword, 1, 1.6f, 0, Fans: 3, Tail: 3.6f, Plume: Motif.Petal, Plumes: 12, Puffs: 3)),
        ["jade_maiden_hit"] = Hit(new(T.Lotus, 1.3f, StrikeMove.Cross, Arcs: 2, Puffs: 0, Plume: Motif.Petal, Plumes: 8, Seconds: 0.8f)),
        ["salvation_heal"] = Ward(new(T.Lotus, 4.69f, 2.2f, Motif.Petal, 30, 0.34f, WardFlight.Fall, Ribbons: 8, Light: 6)),
        ["buddha_light_aura"] = Ward(new(T.Dharma, 1.4f, 4, Motif.Petal, 7, 0.26f, WardFlight.Orbit, Ribbons: 3, Puffs: 2, Calm: true, Turn: 1.4f)),
        // Bản giữ suốt thời gian buff (30-180 giây): thưa và dịu để không che nhân vật.
        ["lotus_heart_aura"] = Ward(new(T.Blossom, 1.25f, 4, Motif.Petal, 8, 0.28f, WardFlight.Orbit, Ribbons: 2, Puffs: 1, Calm: true, Turn: 1.2f)),
        ["flowing_water_aura"] = Ward(new(T.Lotus, 1.2f, 4, Ribbons: 4, Puffs: 2, Calm: true, Turn: 2.4f)),
        ["undying_heart_aura"] = Ward(new(T.Dharma, 1.25f, 4, Motif.Petal, 5, 0.26f, WardFlight.Orbit, Ribbons: 3, Vans: 1, Puffs: 1, Calm: true, Turn: 0.9f)),
        ["lotus_heart"] = Ward(new(T.Blossom, 1.7f, 2f, Motif.Petal, 26, 0.4f, Ribbons: 6)),
        ["flowing_water"] = Ward(new(T.Lotus, 6.25f, 2f, Motif.Petal, 26, 0.36f, WardFlight.Orbit, Ribbons: 11, Puffs: 8, Light: 6)),
        ["water_gather"] = Ward(new(T.Lotus, 1.5f, 2f, Motif.Petal, 10, 0.3f, Ribbons: 6, Turn: 3)),
        ["chanting_light"] = Hit(new(T.Lotus, 3.9f, StrikeMove.Burst, Motif.Petal, 14, 0.4f, 0.1f, 1.8f, Arcs: 0, Fronts: 7, Vans: 1, Puffs: 6, Light: 7)),
        ["undying_heart"] = Ward(new(T.Dharma, 4.69f, 2.2f, Motif.Petal, 20, 0.36f, Ribbons: 9, Bell: 0.5f, Light: 6)),
        ["buddha_war_song"] = Ward(new(T.Dharma, 1.8f, 2.2f, Motif.Petal, 14, 0.34f, Ribbons: 6, Vans: 4)),
        ["compassion_revival"] = Ward(new(T.Lotus, 3.125f, 4, Motif.Petal, 34, 0.4f, WardFlight.Fall, Ribbons: 9, Vans: 3, Height: 3.6f, Light: 8)),
        ["golden_summit"] = Hit(new(T.Dharma, 7.81f, StrikeMove.Burst, Motif.Petal, 18, 0.5f, 0.12f, 1.8f, Arcs: 0, Fronts: 12, Vans: 5, Puffs: 12, Light: 11)),

        // Thúy Yên – Linh Nữ (tiêu, hoa, bướm)
        ["peach_miasma"] = Hit(new(T.Blossom, 3.91f, StrikeMove.Burst, Arcs: 0, Fronts: 5, Plume: Motif.Petal, Plumes: 22, Puffs: 12, Hit: 0.05f, Seconds: 1.4f)),
        ["falling_blossom"] = Hit(new(T.Blossom, 1.6f, StrikeMove.Cross, Arcs: 3, Plume: Motif.Petal, Plumes: 12, Puffs: 2, Seconds: 0.9f)),
        ["blossom_touch"] = Hit(new(T.Blossom, 1.1f, StrikeMove.Burst, Arcs: 0, Plume: Motif.Petal, Plumes: 10, Puffs: 0, Hit: 0.02f, Seconds: 0.9f)),
        ["fairy_incense"] = Ward(new(T.Blossom, 1.6f, 4, Motif.Petal, 18, 0.32f, Ribbons: 5, Puffs: 7)),
        ["heart_lock"] = Hit(new(T.Orchid, 3.91f, StrikeMove.Rise, Motif.Ice, 16, 1.9f, 0.1f, 1.5f, Arcs: 0, Fronts: 6, Plume: Motif.Petal, Plumes: 18, Puffs: 7, Light: 7)),
        ["heart_lock_hit"] = Hit(new(T.Orchid, 1.2f, StrikeMove.Converge, Arcs: 0, Fronts: 2, Plume: Motif.Petal, Plumes: 8, Puffs: 0, Seconds: 0.9f)),
        ["spirit_return"] = Ward(new(T.Jade, 1.6f, 1.8f, Motif.Petal, 16, 0.32f, Ribbons: 6)),
        ["jade_dragon_flight"] = () => new JadeDragonPreset(),
        ["jade_dragon_hit"] = Hit(new(T.Frost, 1.4f, StrikeMove.Burst, Motif.Ice, 7, 0.8f, 0.03f, 0.9f, Arcs: 0, Fronts: 2, Puffs: 2)),
        ["hundred_butterflies"] = Hit(new(T.Honey, 3.28f, StrikeMove.Burst, Motif.Butterfly, 10, 0.5f, 0.02f, 1.1f, Arcs: 0, Fronts: 3, Plume: Motif.Petal, Plumes: 8, Puffs: 3)),
        ["wind_flower_aura"] = Ward(new(T.Blossom, 1.35f, 4, Motif.Petal, 9, 0.26f, WardFlight.Orbit, Ribbons: 3, Puffs: 2, Calm: true, Turn: 1.8f)),
        // Thúy Yên – Vũ Tiên (điệu múa)
        ["civet_dance"] = Ward(new(T.Blossom, 5, 5, Motif.Petal, 34, 0.36f, WardFlight.Orbit, Ribbons: 9, Beat: 1, Turn: 3)),
        ["charming_flower"] = Ward(new(T.Orchid, 5, 3, Motif.Petal, 36, 0.4f, WardFlight.Fall, Ribbons: 8, Beat: 1, Puffs: 8)),
        ["severed_cloud"] = Ward(new(T.Gale, 1.5f, 1.2f, Motif.Petal, 12, 0.3f, Ribbons: 7, Puffs: 8, Turn: 5)),
        ["autumn_moon"] = Ward(new(T.Moon, 7.81f, 6, Motif.Feather, 34, 0.55f, WardFlight.Orbit, Ribbons: 12, Beat: 1, Turn: 2.4f, Light: 5)),
        ["butterfly_lament"] = Ward(new(T.Orchid, 5.625f, 5, Motif.Butterfly, 20, 0.5f, WardFlight.Spiral, Ribbons: 9, Beat: 1)),
        ["dream_serpent"] = Ward(new(T.Gale, 6.25f, 5, Motif.Petal, 26, 0.36f, WardFlight.Spiral, Ribbons: 14, Beat: 1, Puffs: 9, Turn: 4.5f, Height: 3.4f)),
        ["sky_fire_gather"] = Ward(new(T.Honey, 1.8f, 2, Motif.Petal, 14, 0.34f, Ribbons: 6, Turn: 3)),
        ["sky_fire_incense"] = Hit(new(T.Honey, 9f, StrikeMove.Burst, Motif.Butterfly, 24, 0.6f, 0.08f, 2, Arcs: 0, Fronts: 12, Plume: Motif.Petal, Plumes: 24, Puffs: 9, Light: 8)),
        ["dance_touch"] = Hit(new(T.Blossom, 1.1f, StrikeMove.Cross, Arcs: 2, Plume: Motif.Petal, Plumes: 9, Puffs: 0, Seconds: 0.8f)),
        ["cloud_step"] = Hit(new(T.Gale, 1.9f, StrikeMove.Burst, Arcs: 3, Fronts: 4, Plume: Motif.Petal, Plumes: 14, Puffs: 9, Hit: 0.02f, Seconds: 1.1f)),
        ["drunken_dream"] = Hit(new(T.Orchid, 9.375f, StrikeMove.Burst, Motif.Butterfly, 14, 0.55f, 0.08f, 1.8f, Arcs: 0, Fronts: 12, Plume: Motif.Petal, Plumes: 34, Puffs: 12, Light: 8)),
        ["drunken_dream_hit"] = Hit(new(T.Orchid, 1.3f, StrikeMove.Converge, Arcs: 0, Fronts: 3, Plume: Motif.Petal, Plumes: 12, Puffs: 3, Seconds: 1)),

        // Đường Môn – Ám Khí
        ["trap_setting"] = Ward(new(T.Venom, 1.2f, 2, Motif.Needle, 7, 0.6f, WardFlight.Orbit, Ribbons: 4, Puffs: 3, Turn: 4)),
        ["trap_bone_thorn"] = () => new GroundTrapPreset(new(T.Venom, 3.125f, Motif.Ice, 9, 0.75f)),
        ["trap_soul_hook"] = () => new GroundTrapPreset(new(T.Moon, 3.125f, Motif.Needle, 8, 0.8f, -0.7f)),
        ["trap_heart_piercer"] = () => new GroundTrapPreset(new(T.Venom, 3.125f, Motif.Needle, 14, 0.9f, 0.25f)),
        ["trap_soul_banner"] = () => new GroundTrapPreset(new(T.Orchid, 3.906f, Motif.Needle, 7, 0.6f, 0.6f, Pole: true)),
        ["trap_life_lock"] = () => new GroundTrapPreset(new(T.Orchid, 4.6875f, Motif.Needle, 12, 1f, -0.35f)),
        ["dart_spark"] = Hit(new(T.Venom, 0.5f, StrikeMove.Burst, Arcs: 0, Puffs: 0, Seconds: 0.45f, Lift: 0)),
        ["heart_chasing_dart"] = Fly(new(T.Venom, 0.6f, Motif.Needle, 3, 1.2f, 0, Fans: 2, Tail: 3.6f, Spread: 0.55f, Puffs: 3)),
        ["dart_hit"] = Hit(new(T.Venom, 1.1f, StrikeMove.Converge, Motif.Needle, 3, 0.8f, 0.05f, 0.7f, Arcs: 0, Puffs: 2)),
        ["pear_blossom_needles"] = Fly(new(T.Pear, 0.9f, Motif.Needle, 6, 1.0f, Fans: 1, Tail: 3f, Spread: 0.95f, Plume: Motif.Petal, Plumes: 5, Puffs: 1)),
        ["flower_rain_mark"] = Hit(new(T.Venom, 5.47f, StrikeMove.Burst, Arcs: 0, Fronts: 6, Plume: Motif.Petal, Plumes: 16, Hit: 0.04f, Seconds: 1.2f, Puffs: 6)),
        ["flower_rain"] = Hit(new(T.Venom, 5.47f, StrikeMove.Rain, Motif.Needle, 34, 1.3f, 0.2f, 1.9f, Arcs: 0, Fronts: 4, Plume: Motif.Petal, Plumes: 34, Puffs: 6)),
        ["flower_rain_wave"] = Hit(new(T.Venom, 5.47f, StrikeMove.Rain, Motif.Needle, 7, 1.3f, 0.2f, 0.9f, Arcs: 0, Plume: Motif.Petal, Plumes: 8, Puffs: 2)),
        ["flower_rain_gather"] = Ward(new(T.Venom, 1.6f, 2, Motif.Needle, 12, 0.7f, WardFlight.Orbit, Ribbons: 5, Turn: 6)),
        ["heaven_net"] = () => new HeavenNetPreset(9.375f),
    };
}

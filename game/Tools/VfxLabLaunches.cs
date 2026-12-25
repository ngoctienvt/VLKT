using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.Tools;

public partial class VfxLab
{
    private readonly HashSet<int> _cancelledLaunches = new();

    // Use host simulation for the actual wave count, proc fans, angles and launch offsets.
    private void ScheduleLaunches(int id, SkillDefinition skill, Vector3 aim)
    {
        if (skill.Cast?.HoldFromPulses == true || !skill.Vfx.Steps.Any(t => t.Kind == "launch")) return;
        var actor = new CombatEntity
        {
            Id = "lab", IsPlayer = true, CurrentHp = 10000, CurrentMp = 10000, FreeCasting = true,
            BaseStats = new CombatStats { MaxHp = 10000, MaxMp = 10000, IsMounted = skill.Cast?.RequiresMount == true }
        };
        actor.SkillLevels[skill.Id] = 1;
        foreach (var opener in skill.RequiresComboFrom) actor.ComboWindows[opener] = (0, 1);
        var world = new CombatWorld(new Dictionary<string, SkillDefinition> { [skill.Id] = skill }, new Random(id))
            { EntitySource = () => new[] { actor } };
        world.Register(actor);
        bool compare = _mode?.Selected == 2;
        var shots = new List<(float At, MissileLaunchDto Shot)>();
        world.OnMissileLaunch += shot => shots.Add(((float)world.Time, shot with { CastId = id }));
        if (!world.TryCast(actor, skill, null, aim.X, aim.Z, out _, out var error))
        {
            GD.PushWarning($"[VFX-LAUNCH] {skill.Id} {error}");
            return;
        }
        const double tick = 1.0 / 32;
        double end = (skill.Cast?.HoldSeconds ?? 0) + skill.Effects.Max(e => e.Delay + (e.Waves - 1) * e.WaveInterval) + 1;
        while (world.Time < end) { actor.Tick(tick); world.Tick(tick); }
        GD.Print($"[VFX-LAUNCH] {skill.Id} shots={shots.Count}");
        foreach (var (at, shot) in shots)
        {
            var step = skill.Vfx.Steps.FirstOrDefault(t => t.Kind == "launch" && t.EffectIndex == shot.EffectIndex);
            if (step == null) continue;
            var effect = skill.Effects[shot.EffectIndex];
            var origin = new Vector3((float)shot.X, 0, (float)shot.Z);
            After(at, () =>
            {
                if (_cancelledLaunches.Contains(id)) return;
                _player?.LaunchFromHost(shot, step, origin, effect);
                if (compare) _playerOrig?.LaunchFromHost(shot, step, origin + new Vector3(0, 0, CompareZ), effect);
            });
        }
        After((float)end + 1, () => _cancelledLaunches.Remove(id));
    }
}

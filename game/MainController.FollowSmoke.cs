#if DEBUG
using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using VLKT.Core;
using VLKT.Net;

namespace VLKT;

public partial class MainController
{
    /// <summary>ui-capture after ngoaihinh species: xếp cả 23 loài đồng hành thành lưới quanh nhân vật để soát hình và cỡ.</summary>
    internal void ShowCompanionSpecies()
    {
        for (int i = 0; i < CompanionSpecies.All.Count; i++)
        {
            var s = CompanionSpecies.All[i];
            var node = CreateActorVisual("C_species_" + s.Type, "C", s.Name, "", 0, "look_" + s.Type, false, 270, 0);
            node.Position = _localPos + new Vector3((i % 8 - 3.5f) * 2.3f, 0, (i / 8 - 1) * 3f);
            _actorsRoot.AddChild(node);
            Presentation.ActorAnimator.FindAnimationPlayer(node);
            GD.Print($"[SPECIES] {s.Type} {s.Name}: {ActorModelPath("C", "", "look_" + s.Type)}");
        }
    }

    /// <summary>
    /// mob-attack-smoke follow=n002: người chơi chạy qua lại ở tốc độ cao, đo đồng hành và Cương Thi có bám kịp không,
    /// clip đi/đứng đang phát có khớp với chuyển động vẽ trên màn hình không và có nháy không.
    /// </summary>
    private async Task RunFollowSmoke(PlayerSession s, string unit, string dir)
    {
        s.Entity.BaseStats.TocChay = 500;
        var (friend, pet) = Net.PlaceFollowersForSmoke(s, unit);
        await ToSignal(GetTree().CreateTimer(2), SceneTreeTimer.SignalName.Timeout);
        double x0 = s.Entity.X, z0 = s.Entity.Z;
        var goals = new[] { (x0 + 12, z0), (x0 + 12, z0 + 12), (x0, z0) };
        bool all = true;
        foreach (var (name, e) in new[] { ("dong-hanh", friend), ("cuong-thi", pet) })
        {
            double far = 0, ownerPath = 0;
            int flips = 0, wrong = 0, frozen = 0, frames = 0, leg = 0;
            string lastClip = "";
            Vector3? last = null;
            double lx = s.Entity.X, lz = s.Entity.Z;
            for (double t = 0; t < 8; t += GetProcessDeltaTime())
            {
                if (!s.HasMoveOrder && leg < goals.Length) { Net.MoveForSmoke(s, goals[leg].Item1, goals[leg].Item2); leg++; }
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                double dt = GetProcessDeltaTime();
                ownerPath += double.Hypot(s.Entity.X - lx, s.Entity.Z - lz);
                (lx, lz) = (s.Entity.X, s.Entity.Z);
                far = Math.Max(far, double.Hypot(e.X - lx, e.Z - lz));
                if (!_actorNodes.TryGetValue("C_" + e.Id, out var node) || Presentation.ActorAnimator.FindAnimationPlayer(node) is not { } ap) continue;
                string clip = ap.CurrentAnimation.ToString().ToLowerInvariant();
                bool walking = clip.Contains("walk");
                if (last is { } p && dt > 0)
                {
                    double speed = (node.GlobalPosition - p).Length() / dt;
                    frames++;
                    if (walking && speed < 0.05) frozen++;
                    if (!walking && speed > 2) wrong++;
                }
                last = node.GlobalPosition;
                if (lastClip != "" && walking != lastClip.Contains("walk")) flips++;
                lastClip = clip;
                if (frames == 60) GetViewport().GetTexture().GetImage().SavePng($"{dir}/follow_{name}.png");
            }
            bool ok = ownerPath > 20 && far < 6 && flips is > 0 and <= 8 && wrong + frozen < frames * 0.05;
            all &= ok;
            GD.Print($"[FollowSmoke] {(ok ? "PASS" : "FAIL")} {name}: owner={ownerPath:F1}m maxGap={far:F2}m flips={flips} slide={wrong} frozen={frozen} frames={frames}");
        }
        GetTree().Quit(all ? 0 : 1);
    }
}
#endif

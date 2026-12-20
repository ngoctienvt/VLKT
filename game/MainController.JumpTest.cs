using System.Linq;
using Godot;

namespace VLKT;

/// <summary>
/// Chế độ thử dáng bay Khinh Công: jump-test [sect=thieu_lam] [dists=9,3] [shots=8] [camside=-1|1].
/// Nhân vật nhảy lần lượt từng cự li sang ngang, camera đặt bên hông; chụp ảnh đều trong lúc bay vào saves/jump-test.
/// </summary>
public partial class MainController
{
    private void RunJumpTest(string[] args)
    {
        string Arg(string k, string d) => args.FirstOrDefault(a => a.StartsWith(k + "="))?.Substring(k.Length + 1) ?? d;
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        string sect = Arg("sect", Content.Sects.Keys.OrderBy(k => k).First());
        var dists = Arg("dists", "9,3").Split(',').Select(x => float.Parse(x, inv)).ToArray();
        int shots = int.Parse(Arg("shots", "8"), inv);
        float camSide = float.Parse(Arg("camside", "-1"), inv), camH = float.Parse(Arg("camh", "6"), inv);
        StartHostGame("jumptest", "Tester", sect, Content.Sects[sect].Branches[0].Id);
        string dir = ProjectSettings.GlobalizePath("res://") + "../saves/jump-test";
        System.IO.Directory.CreateDirectory(dir);
        string skillId = $"{sect}_c";

        GetTree().CreateTimer(2.0).Timeout += async () =>
        {
            if (!Net.Sessions.TryGetValue(1, out var s) || !Content.Skills.ContainsKey(skillId))
            {
                GD.Print($"[JUMPTEST] no session or skill {skillId}"); GetTree().Quit(2); return;
            }
            s.Entity.SkillLevels[skillId] = 1;
            var cam = new Camera3D { Name = "JumpCam", Fov = 50 };
            AddChild(cam);
            cam.Current = true;
            for (int i = 0; i < dists.Length; i++)
            {
                float x0 = (float)s.Entity.X, z0 = (float)s.Entity.Z;
                var ground = new Vector3(x0 + dists[i] * 0.5f, World.SampleActorHeight(x0, z0), z0);
                cam.GlobalPosition = ground + new Vector3(0, camH, camSide * 9f);
                cam.LookAt(ground + new Vector3(0, 2.2f, 0));
                await ToSignal(GetTree().CreateTimer(0.6), SceneTreeTimer.SignalName.Timeout);
                Net.SendCastSkill(skillId, "", x0 + dists[i], z0);
                double air = VLKT.Presentation.KhinhCongJumpArc.VisualSeconds(dists[i] / 24.0) + 0.2;
                for (int k = 0; k < shots; k++)
                {
                    await ToSignal(GetTree().CreateTimer(air / shots), SceneTreeTimer.SignalName.Timeout);
                    GetViewport().GetTexture().GetImage().SavePng($"{dir}/d{dists[i]:0}_{k:00}.png");
                }
                GD.Print($"[JUMPTEST] dist={dists[i]} landed at ({s.Entity.X:0.0},{s.Entity.Z:0.0})");
                await ToSignal(GetTree().CreateTimer(1.0), SceneTreeTimer.SignalName.Timeout);
            }
            GetTree().Quit(0);
        };
    }
}

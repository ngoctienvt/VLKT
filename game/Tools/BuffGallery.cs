using System;
using System.Linq;
using Godot;
using VLKT.Core;
using VLKT.Presentation.Vfx.Mdx;
using VLKT.Presentation.Vfx.Native;

namespace VLKT.Tools;

/// <summary>
/// Phòng xem các kiểu hình buff / debuff (res://BuffGallery.tscn): mỗi hình nhân một kiểu, hào quang giữ liên tục,
/// loé "vừa nhận" lặp lại mỗi 3 giây. Tham số: shot=đường_dẫn.png at=giây (chụp rồi thoát), only=buff|debuff.
/// </summary>
public partial class BuffGallery : Node3D
{
    private static readonly (BuffMotif m, string name)[] Buffs =
    {
        (BuffMotif.Power, "Công"), (BuffMotif.Guard, "Phòng"), (BuffMotif.Swift, "Tốc"), (BuffMotif.Vital, "Hồi máu"),
        (BuffMotif.Spirit, "Nội lực"), (BuffMotif.Precision, "Bạo kích"), (BuffMotif.Immune, "Miễn khống"),
        (BuffMotif.Fortune, "May mắn"), (BuffMotif.Toxin, "Độc sát"), (BuffMotif.Blessing, "Khác"),
    };
    private static readonly (BuffMotif m, string name)[] Debuffs =
    {
        (BuffMotif.Stun, "Choáng"), (BuffMotif.Root, "Tê liệt"), (BuffMotif.Slow, "Làm chậm"), (BuffMotif.Seal, "Phong bế"),
        (BuffMotif.Confuse, "Hỗn loạn"), (BuffMotif.Wounded, "Thọ thương"), (BuffMotif.Poison, "Trúng độc"), (BuffMotif.Burn, "Thiêu đốt"),
        (BuffMotif.Sunder, "Giảm phòng"), (BuffMotif.Weaken, "Giảm công"), (BuffMotif.Curse, "Bất lợi khác"),
        (BuffMotif.Knock, "Đánh ngã"),
    };

    private string _shot = "";
    private double _at = 2.0, _t;
    private readonly System.Collections.Generic.List<(Node3D dummy, BuffLook look)> _all = new();
    private double _nextBurst = 0.4;

    public override void _Ready()
    {
        string only = "";
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            var kv = a.Split('=', 2);
            if (kv.Length < 2) continue;
            if (kv[0] == "shot") _shot = kv[1];
            else if (kv[0] == "at") _at = double.Parse(kv[1], System.Globalization.CultureInfo.InvariantCulture);
            else if (kv[0] == "only") only = kv[1];
        }
        var env = new WorldEnvironment { Environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.08f, 0.09f, 0.11f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.45f, 0.45f, 0.5f),
            GlowEnabled = true, GlowIntensity = 0.8f, TonemapMode = Godot.Environment.ToneMapper.Filmic,
        } };
        AddChild(env);
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-55, 30, 0), LightEnergy = 0.9f });
        var ground = new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(80, 80) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.22f, 0.26f, 0.2f) } };
        AddChild(ground);

        var list = new System.Collections.Generic.List<((BuffMotif m, string name) b, bool debuff)>();
        if (only != "debuff") list.AddRange(Buffs.Select(b => (b, false)));
        if (only != "buff") list.AddRange(Debuffs.Select(b => (b, true)));
        int cols = list.Count > 12 ? 7 : 6;
        int nrows = (list.Count + cols - 1) / cols;
        float sx = 3.2f, sz = 4.2f;
        for (int k = 0; k < list.Count; k++)
        {
            var ((motif, name), debuff) = list[k];
            int r = k / cols, c = k % cols;
            int inRow = Math.Min(cols, list.Count - r * cols);
            var pos = new Vector3((c - (inRow - 1) / 2f) * sx, 0, (r - (nrows - 1) / 2f) * sz);
            var dummy = new Node3D { Position = pos, RotationDegrees = new Vector3(0, -75, 0) };
            AddChild(dummy);
            dummy.AddChild(LoadHero(k) ?? new MeshInstance3D
            {
                Mesh = new CapsuleMesh { Radius = 0.35f, Height = 1.9f }, Position = new Vector3(0, 0.95f, 0),
                MaterialOverride = new StandardMaterial3D { AlbedoColor = debuff ? new Color(0.45f, 0.32f, 0.3f) : new Color(0.55f, 0.55f, 0.6f) },
            });
            var look = new BuffLook(motif, BuffLooks.Hash(name), debuff);
            if (motif == BuffMotif.Knock) AfflictionPreset.Attach(dummy, new KnockDustPreset(), 0);
            else if (debuff && AfflictionPreset.For(look) is { } affliction) AfflictionPreset.Attach(dummy, affliction);
            else
            {
                var aura = new BuffMotifPreset(look, 2.0f, burst: false);
                var holder = new Node3D(); holder.AddChild(aura.Root);
                dummy.AddChild(MdxEffect.Custom(holder, -1f, 1f, aura.Tick));
            }
            AddChild(new Label3D
            {
                Text = name, FontSize = 48, OutlineSize = 10, PixelSize = 0.01f, Position = pos + new Vector3(0, 0.05f, 1.35f),
                RotationDegrees = new Vector3(-90, 0, 0), Modulate = BuffMotifPreset.TintFor(look).Lerp(Colors.White, 0.3f),
            });
            _all.Add((dummy, look));
        }
        var cam = new Camera3D { Fov = 36, Current = true };
        AddChild(cam);
        float dist = 9.5f + nrows * 4.2f;
        cam.Position = new Vector3(0, dist * MathF.Sin(Mathf.DegToRad(56)), dist * MathF.Cos(Mathf.DegToRad(56)));
        cam.LookAt(new Vector3(0, 0.6f, 0));
    }

    /// <summary>Nhân vật thật của các phái, đứng yên; null khi thiếu dữ liệu model. Không dùng mẫu thứ 4 và 5 vì vệt vũ khí của chúng che cảnh.</summary>
    private static Node3D? LoadHero(int index)
    {
        if (HeroModels.ForB2(index is 3 or 4 ? 11 + index : 1 + index) is not { } glb) return null;
        string path = System.IO.Path.Combine(ProjectPaths.RawDataDir, "models", glb);
        var doc = new GltfDocument(); var state = new GltfState();
        if (!System.IO.File.Exists(path) || doc.AppendFromFile(path, state) != Error.Ok || doc.GenerateScene(state) is not Node3D hero) return null;
        if (hero.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>().FirstOrDefault() is { } player
            && player.GetAnimationList().FirstOrDefault(a => a.Contains("stand", StringComparison.OrdinalIgnoreCase)) is { } stand)
        {
            player.GetAnimation(stand).LoopMode = Animation.LoopModeEnum.Linear;
            player.Play(stand);
        }
        return hero;
    }

    public override void _Process(double delta)
    {
        _t += delta;
        if (_t >= _nextBurst)
        {
            _nextBurst += 3.0;
            foreach (var (dummy, look) in _all.Where(a => !a.look.IsDebuff))
            {
                var b = new BuffMotifPreset(look, 2.0f, burst: true);
                var holder = new Node3D(); holder.AddChild(b.Root);
                dummy.AddChild(MdxEffect.Custom(holder, BuffMotifPreset.BurstLife, BuffMotifPreset.BurstLife, b.Tick));
            }
        }
        if (_shot.Length > 0 && _t >= _at)
        {
            GetViewport().GetTexture().GetImage().SavePng(_shot);
            GD.Print($"[BUFF_GALLERY] shot {_shot}");
            _shot = "";
            GetTree().Quit();
        }
    }
}

using System;
using Godot;

namespace VLKT.Presentation;

/// <summary>
/// Lối đăng ký Tần Lăng: chỗ Tượng Binh Mã Thủ Lĩnh đứng chắn trước tầng 2. Tần Lăng không có NPC, bản gốc đi bộ vào qua cổng
/// phía Bắc Phượng Tường rồi tới đây đánh. Bước vào vòng thì gọi <see cref="Entered"/> một lần, ra khỏi vòng mới gọi lại.
/// </summary>
public partial class TombGate : Node3D
{
    private const float SightMeters = 45, ReachMeters = 4, RearmMeters = 7;
    private static readonly Color Tint = new(1f, .82f, .3f);

    public Func<float, float, float> Height = (_, _) => 0;
    /// <summary>Vị trí lối vào; null khi đang ở trong lượt Tần Lăng.</summary>
    public Func<(double X, double Z)?> Spot = () => null;
    public Action Entered = () => { };

    private Label3D? _label;
    private bool _armed = true;

    public void Tick(Vector3 hero)
    {
        if (Spot() is not { } p)
        {
            (Visible, _armed) = (false, true);
            return;
        }
        double meters = double.Hypot(p.X - hero.X, p.Z - hero.Z);
        Visible = meters <= SightMeters;
        if (meters > RearmMeters) _armed = true;
        if (!Visible) return;
        Build((float)p.X, (float)p.Z);
        if (!_armed || meters > ReachMeters) return;
        _armed = false;
        Entered();
    }

    private void Build(float x, float z)
    {
        if (_label != null) return;
        Position = new Vector3(x, Height(x, z) + .1f, z);
        AddChild(new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = ReachMeters - .2f, OuterRadius = ReachMeters, Rings = 48, RingSegments = 6 },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color(Tint, .8f), EmissionEnabled = true, Emission = Tint, EmissionEnergyMultiplier = 1.4f,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            },
        });
        _label = new Label3D
        {
            Text = "Lối vào Tần Lăng tầng 2\nBước vào vòng để đăng ký", Position = new Vector3(0, 3.5f, 0),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, FixedSize = true, PixelSize = FloatingTextPool.ScreenTextPixelSize,
            FontSize = 34, OutlineSize = 9, Modulate = Tint, OutlineModulate = new Color(0, 0, 0, .95f), RenderPriority = 12,
        };
        AddChild(_label);
    }
}

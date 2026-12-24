using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx;

// Các mảnh tường kiếm (UnitWallDef): dựng model gốc khi mảnh hiện ra, chạy pha Death khi mảnh vỡ hoặc hết giờ.
public partial class SkillVfxDirector
{
    /// <summary>map gốc CreateUnit(..., 270): mọi mảnh quay cùng một hướng.</summary>
    private const float WallFacingDeg = 270f;
    private readonly Dictionary<string, Mdx.MdxEffect> _wallPieces = new();

    private bool OnWallPiece(SummonEventDto s)
    {
        if (s.Phase == "expired")
        {
            if (!_wallPieces.Remove(s.EntityId, out var gone)) return false;
            if (IsInstanceValid(gone)) gone.DestroyAfter(0);
            return true;
        }
        if (s.Phase != "created" || !_skills.TryGetValue(s.SkillId, out var skill)
            || skill.Effects.Select(e => e.UnitWall).FirstOrDefault(w => w != null) is not { } wall) return false;
        if (_lib.SpawnEffect(wall.Model, -1) is not { } fx) return true;
        AddChild(fx);
        fx.GlobalPosition = Ground(s.X, s.Z);
        fx.RotationDegrees = new Vector3(0, WallFacingDeg, 0);
        fx.Scale = Vector3.One * (float)wall.ModelScale;
        _wallPieces[s.EntityId] = fx;
        SpawnedTotal++;
        return true;
    }
}

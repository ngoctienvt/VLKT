using System;
using Godot;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Bảng màu của một nhánh võ công: khí kình, vệt chém, tia, tàn sáng, khói, đèn, đất nứt và lửa.</summary>
public sealed record SectTone(QiLook Qi, SlashLook Slash, Color Mid, Color High, Color SparkA, Color SparkB, Color Mist, Color Glow, Color Body, Color Tip)
{
    private static SectTone Of(string shadow, string mid, string high, string mist, string tip, float solid = 0.2f) =>
        new(new(new(shadow), new(mid), new(high)), new(new(shadow), new(mid), new(high), solid), new(mid), new(high), new Color(mid).Lerp(new Color(high), 0.35f), new Color(mid).Lerp(new Color(shadow), 0.45f), new(mist), new(high), new(mid), new(tip));

    /// <summary>Cái Bang: vàng đất của trúc bổng.</summary>
    public static readonly SectTone Beggar = Of("a86a14", "f2bc4c", "fff4cc", "85714f", "a85a10");
    /// <summary>Bùn đất.</summary>
    public static readonly SectTone Mud = Of("4a3820", "967648", "e6d6ae", "6e5a3e", "3c2c18", 0.6f);
    /// <summary>Khí lành: lục ngọc.</summary>
    public static readonly SectTone Jade = Of("2c8a5c", "8ce0a8", "faffec", "93b8a0", "1e7a50");
    /// <summary>Sóng biển ngả lục lam.</summary>
    public static readonly SectTone Tide = Of("14727e", "66d0d0", "f4fffc", "7c989a", "10606c");
    /// <summary>Vàng mật ong ngả cam.</summary>
    public static readonly SectTone Honey = Of("d4680c", "ffbe4e", "fff8d6", "a88860", "b84a0a");
    /// <summary>Quyền chưởng cương mãnh: cam lửa.</summary>
    public static readonly SectTone Ember = Of("a83206", "ff8a2a", "fff0c4", "75503c", "9a2206");
    /// <summary>Rượu và kình khí say.</summary>
    public static readonly SectTone Wine = Of("a84a1c", "f4a84a", "fff2c6", "9a6c4c", "b0481a");
    /// <summary>Gió xám trắng.</summary>
    public static readonly SectTone Gale = Of("5f7d86", "b2d0d6", "ffffff", "93a0a2", "5c8892");
    /// <summary>Thương thép ánh lam.</summary>
    public static readonly SectTone Spear = Of("245f86", "7cc4e4", "f8ffff", "7c8c92", "1c5a8c");
    /// <summary>Phượng tiễn: lửa vàng.</summary>
    public static readonly SectTone Phoenix = Of("d04e0c", "ffa838", "fff4c4", "7c5a3e", "a62a06");
    /// <summary>Tím trắng của mây sấm.</summary>
    public static readonly SectTone Dusk = Of("4a4a9c", "a8b0f0", "ffffff", "82839c", "4c44a8");
    /// <summary>Kiếm khí Đạo gia: lam trắng.</summary>
    public static readonly SectTone Moon = Of("3d74ba", "9acbf4", "ffffff", "8ba0b8", "2c62b4");
    /// <summary>Mực Võ Đang.</summary>
    public static readonly SectTone Ink = Of("060709", "23272f", "a9b6c4", "15171c", "050507", 0.9f);
    /// <summary>Phật quang.</summary>
    public static readonly SectTone Dharma = Of("c4700e", "ffc654", "fffbe0", "9a7c4c", "b85e0a");
    /// <summary>Hoa anh đào của Thúy Yên.</summary>
    public static readonly SectTone Blossom = Of("d0607e", "f6b2c0", "fff6f4", "cfa0b0", "b03c70");
    public static readonly SectTone Pear = Of("c83a94", "ff86d4", "ffe2f6", "c890b4", "9a2470");
    /// <summary>Tím lan.</summary>
    public static readonly SectTone Orchid = Of("6a349c", "c48af0", "fdf4ff", "9c80b4", "5c2890");
    /// <summary>Sen lam Nga My.</summary>
    public static readonly SectTone Lotus = Of("2c78c0", "8accf4", "ffffff", "9cc0d8", "2468b4");
    /// <summary>Độc xanh Đường Môn.</summary>
    public static readonly SectTone Venom = Of("286a38", "7fdc80", "f6ffe8", "5c7058", "1c6a30");
    /// <summary>Băng.</summary>
    public static readonly SectTone Frost = Of("3f8cc0", "aee4fa", "ffffff", "a8c4d2", "2f7cc0");
}

/// <summary>Vật thật xuất hiện trong chiêu (kiếm, thương, gậy, chưởng, kim, cánh hoa, lông vũ, lá, băng).</summary>
public enum Motif { None, Sword, Spear, Staff, GoldStaff, Palm, Needle, Petal, Feather, Leaf, Ice, Rock, Butterfly, Arrow }

/// <summary>Một lô vật thật, đặt bằng vị trí mũi và hướng chĩa. <see cref="GuPreset"/> tự xoá và đẩy lô mỗi khung.</summary>
public sealed class MotifLot
{
    private readonly Motif _kind;
    private readonly SolidBatch? _main, _extra;

    internal MotifLot(Motif kind, SolidBatch? main, SolidBatch? extra = null) { _kind = kind; _main = main; _extra = extra; }

    /// <summary>Nhẹ, lộn vòng khi bay chứ không chĩa mũi.</summary>
    public bool Light => _kind is Motif.Petal or Motif.Feather or Motif.Leaf or Motif.Rock or Motif.Butterfly;

    /// <summary>tip = mũi vật, along = hướng mũi chĩa, size = chiều dài (mét); glow = độ rực, shown = phần đã hiện 0..1.</summary>
    public void Put(Vector3 tip, Vector3 along, float size, float seed, float glow, float shown, float roll = 0)
    {
        if (_main == null || shown < 0.01f || size < 0.01f) return;
        var d = along.Normalized();
        var x = d.Cross(Mathf.Abs(d.Y) > 0.95f ? Vector3.Right : Vector3.Up).Normalized().Rotated(d, roll);
        var z = x.Cross(d);
        var c = new Color(seed, glow, shown, 0);
        switch (_kind)
        {
            case Motif.Sword: _main.Emit(new Transform3D(new Basis(x * size, -d * size, -z * size), tip), c); break;
            case Motif.Spear: _main.Emit(new Transform3D(new Basis(x * size, d * size, z * size), tip - d * size), c); break;
            case Motif.Staff or Motif.GoldStaff:
                // Ống trụ của Godot không mang UV để mọc dần: thu mảnh thân gậy thay cho hiện dần.
                x *= shown; z *= shown; c.B = 1;
                _main.Emit(new Transform3D(new Basis(x * 1.7f, d * size, z * 1.7f), tip - d * size * 0.5f), c);
                for (int i = 0; i < 5; i++) _extra!.Emit(new Transform3D(new Basis(x * 1.7f, d * 1.7f, z * 1.7f), tip - d * size * (0.03f + 0.235f * i)), c);
                break;
            case Motif.Palm: _main.Emit(new Transform3D(new Basis(d * size, Upright(d) * size, d.Cross(Upright(d)) * size), tip - Upright(d) * size * 0.45f), c); break;
            case Motif.Needle: _main.Emit(new Transform3D(new Basis(x * 0.12f * MathF.Sqrt(size), d * size, z * 0.12f * MathF.Sqrt(size)), tip - d * size), c); break;
            case Motif.Ice: _main.Emit(new Transform3D(new Basis(x * size * 0.62f, d * size, z * size * 0.62f), tip - d * size), c); break;
            case Motif.Arrow:
                _main.Emit(new Transform3D(new Basis(x * 0.16f, d * size * 0.3f, z * 0.16f), tip - d * size * 0.3f), c);
                _main.Emit(new Transform3D(new Basis(x * 0.09f, d * size, z * 0.09f), tip - d * size * 1.05f), c);
                for (int i = 0; i < 3; i++)
                {
                    var o = x.Rotated(d, i * MathF.Tau / 3);
                    _extra!.Emit(new Transform3D(new Basis((-d * 0.97f + o * 0.22f) * size * 0.3f, d.Cross(o) * size * 0.3f, o * size * 0.36f), tip - d * size * 0.78f), new Color(seed + i * 0.3f, shown, 0.4f * glow, 0));
                }
                break;
            case Motif.Rock: _main.Emit(new Transform3D(new Basis(x, d, z).Scaled(Vector3.One * size), tip), c); break;
            default:
                if (_kind == Motif.Butterfly) size *= shown;
                _main.Emit(new Transform3D(new Basis(d * size, z * size, d.Cross(z) * size), tip), _kind == Motif.Butterfly ? new Color(seed, 0.22f, 0, 1) : new Color(seed, shown, 0.35f * glow, 0)); break;
        }
    }

    private static Vector3 Upright(Vector3 d)
    {
        var up = Vector3.Up - d * d.Y;
        return up.LengthSquared() > 1e-4f ? up.Normalized() : Vector3.Right;
    }
}

public abstract partial class GuPreset
{
    private static readonly CylinderMesh Bamboo = new() { TopRadius = 0.036f, BottomRadius = 0.042f, Height = 1, RadialSegments = 10, Rings = 1 };
    private static readonly CylinderMesh BambooNode = new() { TopRadius = 0.05f, BottomRadius = 0.05f, Height = 0.022f, RadialSegments = 10, Rings = 1 };

    /// <summary>Lô vật thật theo bảng màu của nhánh.</summary>
    protected MotifLot Motifs(Motif kind, SectTone tone, int capacity) => kind switch
    {
        Motif.Sword => new(kind, Solids(capacity, ElementMeshes.Sword, new(tone.High.Lerp(tone.Mid, 0.35f), tone.Mid, tone.Mid, 0.6f, 0.22f, 4f), "Swords")),
        Motif.Spear => new(kind, Relics(capacity, Relic.Spear, tone.High, 1.05f, 0.05f, 0.55f)),
        Motif.Staff => new(kind, Solids(capacity, Bamboo, new(new("3f8f4a"), new("7fc46a"), new("d8ff9a"), 0.15f, 0.3f, 5f), "Staves"),
            Solids(capacity * 5, BambooNode, new(new("c79a3a"), new("8a6420"), new("ffe08a"), 0.7f, 0.3f, 4f), "Nodes")),
        Motif.GoldStaff => new(kind, Solids(capacity, Bamboo, new(new("c98a26"), new("8a4a14"), new("ffd873"), 0.75f, 0.25f, 5f), "Staves"),
            Solids(capacity * 5, BambooNode, new(new("ffe39a"), new("b06a18"), new("fff0b0"), 0.85f, 0.2f, 4f), "Nodes")),
        Motif.Palm => new(kind, Relics(capacity, Relic.BuddhaPalm, tone.Mid, 1.2f, 0.45f, 0.4f, wash: new Color(tone.Mid.Lerp(tone.High, 0.25f), 0.8f))),
        Motif.Needle => new(kind, Solids(capacity, ElementMeshes.Spike, new(new("b8c6cc"), tone.Mid.Darkened(0.4f), tone.High, 0.85f, 0.22f, 4f), "Needles")),
        Motif.Ice => new(kind, Solids(capacity, ElementMeshes.Spike, new(tone.High.Lerp(tone.Mid, 0.4f), tone.Mid, tone.High, 0.35f, 0.12f, 3f, 0.2f), "Ice")),
        Motif.Arrow => new(kind, Solids(capacity * 2, ElementMeshes.Spike, new(new("d8c49a"), tone.Mid.Darkened(0.3f), tone.High, 0.5f, 0.3f, 4f), "Shafts"),
            Plumes(capacity * 3, SongMeshes.Feather, new(tone.Mid, tone.Mid.Lerp(tone.High, 0.4f), tone.High, tone.High, 0.8f), "Fletching")),
        Motif.Petal => new(kind, Plumes(capacity, SongMeshes.Petal, new(tone.Mid.Darkened(0.06f), tone.Mid.Lerp(tone.High, 0.35f), tone.High, tone.High), "Petals")),
        Motif.Feather => new(kind, Plumes(capacity, SongMeshes.Feather, new(tone.Mid, tone.Mid.Lerp(tone.High, 0.4f), tone.High, tone.High, 0.8f), "Feathers")),
        Motif.Leaf => new(kind, Plumes(capacity, SongMeshes.Petal, new(new("4c8a44"), new("7cae54"), new("c8dc8a"), new("eef8cc"), 0.5f), "Leaves")),
        Motif.Rock => new(kind, Solids(capacity, ElementMeshes.Rock, SolidLook.Stone, "Boulders")),
        Motif.Butterfly => new(kind, Insects(capacity, GuMeshes.Butterfly, new(tone.Mid.Darkened(0.6f), tone.Tip, tone.High, tone.Mid.Lerp(tone.Tip, 0.25f), 0.5f, 17f), "Butterflies")),
        _ => new(kind, null),
    };
}

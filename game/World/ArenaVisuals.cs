using System.Collections.Generic;
using Godot;
using VLKT.Core;

namespace VLKT.World;

/// <summary>Dựng hình các đấu trường riêng (Content/arenas.json): sàn đá tròn, vành tường, cột chắn, và đăng ký độ cao sàn với WorldManager.</summary>
public static class ArenaVisuals
{
    public static Node3D Build(IEnumerable<ArenaDef> arenas, WorldManager world)
    {
        var root = new Node3D { Name = "Arenas" };
        var floorMat = StoneMaterial(new Color(0.40f, 0.39f, 0.37f), new Color(0.62f, 0.60f, 0.56f), 0.09f, 11);
        var wallMat = StoneMaterial(new Color(0.20f, 0.19f, 0.19f), new Color(0.38f, 0.36f, 0.35f), 0.14f, 23);
        var trimMat = new StandardMaterial3D { AlbedoColor = new Color(0.34f, 0.12f, 0.10f), Roughness = 0.85f };

        foreach (var a in arenas)
        {
            float cx = (float)a.CenterX, cz = (float)a.CenterZ, r = (float)a.Radius;
            float outer = r + (float)ArenaCatalog.WallThickness;

            // Sàn cao hơn mọi điểm địa hình bên dưới để núi/vách của map gốc không đâm xuyên lên.
            float deckY = float.MinValue;
            if (world.Terrain != null)
                for (float x = cx - outer; x <= cx + outer; x += 2f)
                for (float z = cz - outer; z <= cz + outer; z += 2f)
                    deckY = Mathf.Max(deckY, world.Terrain.SampleHeightAtWorld(x, z));
            if (deckY == float.MinValue) deckY = 0f;
            deckY += 1.0f;
            world.ArenaDecks.Add((cx, cz, outer, deckY));

            var node = new Node3D { Name = a.Id, Position = new Vector3(cx, deckY, cz) };
            root.AddChild(node);

            const float slab = 40f; // khối đế dày che phần địa hình cũ quanh mép
            node.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = outer + 1.5f, BottomRadius = outer + 6f, Height = slab, RadialSegments = 64 },
                Position = new Vector3(0, -slab / 2f, 0), MaterialOverride = floorMat
            });
            // Vòng trang trí giữa sân
            node.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = r * 0.36f, BottomRadius = r * 0.36f, Height = 0.06f, RadialSegments = 64 },
                Position = new Vector3(0, 0.03f, 0), MaterialOverride = trimMat
            });
            node.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = r * 0.345f, BottomRadius = r * 0.345f, Height = 0.08f, RadialSegments = 64 },
                Position = new Vector3(0, 0.04f, 0), MaterialOverride = floorMat
            });

            // Vành tường: các khối xếp vòng quanh mép sân
            const int segs = 56;
            float wallH = 3.2f, wallT = 2.0f, wallR = r + wallT / 2f + 0.2f;
            float segLen = 2f * Mathf.Pi * wallR / segs * 1.04f;
            for (int i = 0; i < segs; i++)
            {
                float ang = i * Mathf.Tau / segs;
                node.AddChild(new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(segLen, i % 4 == 0 ? wallH + 1.2f : wallH, wallT) },
                    Position = new Vector3(Mathf.Sin(ang) * wallR, (i % 4 == 0 ? wallH + 1.2f : wallH) / 2f, Mathf.Cos(ang) * wallR),
                    Rotation = new Vector3(0, ang, 0),
                    MaterialOverride = wallMat
                });
            }

            foreach (var p in a.Pillars)
            {
                float pr = (float)p.Radius;
                node.AddChild(new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = pr * 0.82f, BottomRadius = pr, Height = 7f, RadialSegments = 20 },
                    Position = new Vector3((float)p.X, 3.5f, (float)p.Z), MaterialOverride = wallMat
                });
                node.AddChild(new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = pr * 1.15f, BottomRadius = pr * 1.15f, Height = 0.5f, RadialSegments = 20 },
                    Position = new Vector3((float)p.X, 7.2f, (float)p.Z), MaterialOverride = trimMat
                });
            }

            // Bốn đuốc đặt trên tường cho sân có ánh sáng riêng
            for (int i = 0; i < 4; i++)
            {
                float ang = i * Mathf.Tau / 4f + Mathf.Pi / 4f;
                node.AddChild(new OmniLight3D
                {
                    Position = new Vector3(Mathf.Sin(ang) * (r - 1.5f), 5.5f, Mathf.Cos(ang) * (r - 1.5f)),
                    LightColor = new Color(1.0f, 0.72f, 0.42f), LightEnergy = 3.2f, OmniRange = 26f, ShadowEnabled = false
                });
            }
        }
        return root;
    }

    /// <summary>Vật liệu đá vân tự sinh (không dùng ảnh ghép ô đất của WC3 vì chiếu ba mặt sẽ loang nhiều loại đất).</summary>
    private static StandardMaterial3D StoneMaterial(Color dark, Color light, float uvScale, int seed)
    {
        var grad = new Gradient();
        grad.SetColor(0, dark);
        grad.SetColor(1, light);
        var noise = new FastNoiseLite
        {
            NoiseType = FastNoiseLite.NoiseTypeEnum.Cellular, Seed = seed, Frequency = 0.035f,
            FractalType = FastNoiseLite.FractalTypeEnum.Fbm, FractalOctaves = 3
        };
        var tex = new NoiseTexture2D { Width = 512, Height = 512, Seamless = true, Noise = noise, ColorRamp = grad, GenerateMipmaps = true };
        return new StandardMaterial3D
        {
            AlbedoTexture = tex, Roughness = 0.93f, Uv1Triplanar = true, Uv1Scale = new Vector3(uvScale, uvScale, uvScale),
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic
        };
    }
}

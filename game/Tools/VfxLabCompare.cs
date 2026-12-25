using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;
using VLKT.Core;
using VLKT.Presentation.Vfx;

namespace VLKT.Tools;

/// <summary>
/// <c>-- compare=&lt;tệp&gt; out=&lt;thư mục&gt;</c>: đặt hình gốc (trái) cạnh hình thay thế (phải), chụp bốn thời điểm mỗi cặp.
/// Mỗi dòng: tên|model gốc|scale gốc|độ cao gốc|bay (0/1)|preset|scale preset. Dùng để soát xem bản làm lại có mất dáng của bản gốc không.
/// </summary>
public partial class VfxLab
{
    private static readonly float[] CompareTimes = { 0.12f, 0.4f, 0.8f, 1.4f };

    private async void RunCompare(string list, string outDir)
    {
        Directory.CreateDirectory(outDir);
        foreach (var c in _uiLayer.GetChildren()) if (c is CanvasItem ci) ci.Visible = false;
        if (_dummy != null) _dummy.Visible = false;
        if (_targetActor != null) _targetActor.Visible = false;
        if (_caster != null) _caster.Visible = false;
        _target = new Vector3(0, 1.4f, 0);
        _dist = Number("cam-dist", 19);
        _yaw = 0;
        _pitch = Number("cam-pitch", 0.72f);
        UpdateCam();
        foreach (var line in File.ReadAllLines(list).Where(l => l.Contains('|')))
        {
            var f = line.Split('|');
            float F(int i) => float.Parse(f[i], CultureInfo.InvariantCulture);
            bool flies = f[4] == "1";
            float hold = flies || Number("cancel-at", 0) > 0 ? -1 : 0, stop = Number("cancel-at", 0);
            _lib.UseOverrides = false;
            var old = _lib.SpawnEffect(f[1], hold);
            _lib.UseOverrides = true;
            var made = CustomVfxFactory.Create(new VfxOverrideEntry { Kind = "preset", Preset = f[5], Scale = F(6) }, _lib.OverridesDir, hold);
            var pair = new (Node3D? Node, Vector3 From)[] { (old, new(-4.6f, F(3), 0)), (made, new(4.6f, flies ? 1 : 0, 0)) };
            foreach (var (node, from) in pair)
            {
                if (node == null) continue;
                _stage.AddChild(node);
                node.Position = from;
                if (node == old) node.Scale = Vector3.One * F(2);
            }
            var shots = new List<Image>();
            float t = 0;
            foreach (float at in CompareTimes)
            {
                while (t < at)
                {
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    t += (float)GetProcessDeltaTime();
                    // cancel-at=giây: cho cả hai kết thúc sớm ở giây đó (bẫy sập, trận bị phá).
                    if (stop > 0 && t >= stop) { stop = 0; old?.Cancel(); made?.Cancel(); }
                    if (!flies) continue;
                    foreach (var (node, from) in pair)
                        if (node != null && IsInstanceValid(node)) node.Position = from + Vector3.Right * (Mathf.PosMod(t * 5, 5) - 2.5f);
                }
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                var img = GetViewport().GetTexture().GetImage();
                img.Convert(Image.Format.Rgb8);
                img.Resize(480, 270);
                shots.Add(img);
            }
            var sheet = Image.CreateEmpty(480 * shots.Count, 270, false, Image.Format.Rgb8);
            for (int i = 0; i < shots.Count; i++) sheet.BlitRect(shots[i], new Rect2I(0, 0, 480, 270), new Vector2I(480 * i, 0));
            sheet.SavePng(Path.Combine(outDir, f[0] + ".png"));
            foreach (var (node, _) in pair) if (node != null && IsInstanceValid(node)) node.QueueFree();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        GetTree().Quit();
    }
}

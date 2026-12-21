using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using VLKT.Core;
using VLKT.Presentation.Vfx;

namespace VLKT.Tools;

/// <summary>
/// Thay VFX trong phòng thử: chọn file ngoài (glb, flipbook PNG, kèm .json lưới hoặc shader .gdshader) cho từng bước của chiêu
/// hoặc cho mọi chiêu dùng một model; so với bản gốc (xem riêng hoặc hai nhân vật song song) rồi lưu vfx-custom/overrides.json
/// để game thật dùng luôn.
/// </summary>
public partial class VfxLab
{
    private const float CompareZ = -7f;
    private VfxModelLibrary _libOrig = null!;
    private SkillVfxPlayer? _playerOrig;
    private VfxOverrideSet _ovr = new();
    private Window _ovrWin = null!;
    private OptionButton _mode = null!, _scope = null!, _billboard = null!;
    private ItemList _slots = null!;
    private Label _ovrTitle = null!, _ovrInfo = null!;
    private Button _saveBtn = null!;
    private FileDialog _fileDlg = null!;
    private SkillDefinition? _editSkill;
    private readonly List<Slot> _slotList = new();
    private bool _dirty, _syncing;
    private Node3D? _caster2, _target2;
    private Label3D? _tagNew, _tagOld;
    private readonly Dictionary<string, Godot.Range> _num = new();
    private CheckBox _loopBox = null!, _addBox = null!;
    private LineEdit _tint = null!;

    /// <summary>Một chỗ đặt model của chiêu: bước i (model / centre / end), model gồng, hoặc model cũ cast/missile/impact/buff (chỉ thay theo model).</summary>
    private sealed record Slot(string Label, string Model, string? StepKey, bool IsAdd = false);
    private OptionButton _addKind = null!;
    private bool _pendingAdd;
    private static readonly (string Label, string Kind, string Anchor)[] AddKinds =
    {
        ("Trúng mục tiêu", "hit", "target"), ("Gắn người thi triển", "attach", "origin"), ("Dưới chân người thi triển", "point", "caster"), ("Tại điểm đích", "point", "target"),
    };

    private void SetupOverrides(string raw)
    {
        int n = _lib.LoadOverrides(_content.Skills.Values);
        _ovr = _lib.Overrides ?? new VfxOverrideSet();
        _lib.Overrides = _ovr;
        _libOrig = new VfxModelLibrary(raw) { Overrides = _ovr, OverridesDir = _lib.OverridesDir, UseOverrides = false };
        if (n > 0) GD.Print($"[VfxLab] {n} VFX thay thế từ {_lib.OverridesDir}");
    }

    private void SetupOverrideUi(CanvasLayer layer, Container left)
    {
        Btn(left, "Thay VFX chiêu (file ngoài)…", () => ShowEditor(!_ovrWin.Visible));

        // Cửa sổ nằm chỗ bảng mô tả (bên phải) để không che sân thử; mở cửa sổ thì ẩn bảng mô tả.
        var vp = GetViewport().GetVisibleRect().Size;
        _ovrWin = new Window { Title = "Thay VFX chiêu", Size = new Vector2I(480, Math.Min(700, (int)vp.Y - 110)), Position = new Vector2I((int)vp.X - 488, 30), Visible = false, Unresizable = false, WrapControls = false };
        _ovrWin.CloseRequested += () => ShowEditor(false);
        layer.AddChild(_ovrWin);
        var scroll = new ScrollContainer { AnchorRight = 1, AnchorBottom = 1, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _ovrWin.AddChild(scroll);
        var v = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        scroll.AddChild(v);

        v.AddChild(new Label { Text = "Xem:" });
        _mode = new OptionButton();
        foreach (var m in new[] { "Bản mới (đã thay)", "Bản gốc của map", "So sánh song song (gốc ở hàng sau)" }) _mode.AddItem(m);
        _mode.ItemSelected += _ => { _lib.UseOverrides = _mode.Selected != 1; RefreshCompareActors(); };
        v.AddChild(_mode);

        _ovrTitle = new Label { Text = "Thi triển một chiêu để chọn chiêu cần thay.", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        v.AddChild(_ovrTitle);
        _slots = new ItemList { CustomMinimumSize = new Vector2(0, 170) };
        _slots.ItemSelected += _ => LoadSlotEditor();
        v.AddChild(_slots);

        v.AddChild(new Label { Text = "Phạm vi thay:" });
        _scope = new OptionButton();
        _scope.AddItem("Chỉ bước này của chiêu này");
        _scope.AddItem("Mọi chiêu dùng model này");
        _scope.ItemSelected += _ => LoadSlotEditor();
        v.AddChild(_scope);

        var row = new HBoxContainer();
        v.AddChild(row);
        Btn(row, "Chọn file…", () => { if (CurrentSlot() != null) { _pendingAdd = false; _fileDlg.PopupCentered(new Vector2I(900, 600)); } });
        Btn(row, "Bỏ thay", RemoveCurrent);
        Btn(row, "Thi triển lại", () => { if (_editSkill != null) Cast(_editSkill); });

        // Chiêu chưa có model gốc (buff, khinh công…) hoặc muốn thêm hiệu ứng trúng địch: thêm hẳn một bước VFX mới.
        var addRow = new HBoxContainer();
        v.AddChild(addRow);
        _addKind = new OptionButton();
        foreach (var k in AddKinds) _addKind.AddItem(k.Label);
        addRow.AddChild(_addKind);
        Btn(addRow, "Thêm bước mới…", () => { if (_editSkill != null) { _pendingAdd = true; _fileDlg.PopupCentered(new Vector2I(900, 600)); } });

        _fileDlg = new FileDialog
        {
            FileMode = FileDialog.FileModeEnum.OpenFiles, Access = FileDialog.AccessEnum.Filesystem, UseNativeDialog = true,
            Title = "Chọn glb, hoặc flipbook PNG (+ .json lưới, + .gdshader)",
            Filters = new[] { "*.glb, *.png, *.webp, *.jpg, *.json, *.gdshader ; VFX", "*.glb ; Model glb", "*.png, *.webp, *.jpg ; Flipbook atlas", "*.gdshader ; Shader Godot" },
        };
        _fileDlg.FilesSelected += files => ImportFiles(files);
        layer.AddChild(_fileDlg);

        v.AddChild(new Label { Text = "Thông số (đổi xong bấm Thi triển lại):" });
        var grid = new GridContainer { Columns = 4 };
        v.AddChild(grid);
        NumField(grid, "scale", "Tỉ lệ", 0.01, 50, 0.05);
        NumField(grid, "offsetY", "Nâng (m)", -10, 20, 0.05);
        NumField(grid, "life", "Sống (s, 0=tự)", 0, 60, 0.05);
        NumField(grid, "size", "Cỡ quad (m)", 0.05, 50, 0.1);
        NumField(grid, "cols", "Cột", 1, 64, 1);
        NumField(grid, "rows", "Hàng", 1, 64, 1);
        NumField(grid, "frames", "Số khung (0=đủ)", 0, 4096, 1);
        NumField(grid, "fps", "FPS", 1, 240, 1);
        NumField(grid, "at", "Bước mới: sau (s)", 0, 30, 0.05);
        _loopBox = new CheckBox { Text = "Lặp" };
        _loopBox.Toggled += _ => FromEditor();
        _addBox = new CheckBox { Text = "Cộng sáng (additive)" };
        _addBox.Toggled += _ => FromEditor();
        var row2 = new HBoxContainer();
        row2.AddChild(_loopBox); row2.AddChild(_addBox);
        v.AddChild(row2);
        var row3 = new HBoxContainer();
        v.AddChild(row3);
        row3.AddChild(new Label { Text = "Hướng quad:" });
        _billboard = new OptionButton();
        foreach (var b in new[] { "camera", "y", "ground", "none" }) _billboard.AddItem(b);
        _billboard.ItemSelected += _ => FromEditor();
        row3.AddChild(_billboard);
        row3.AddChild(new Label { Text = "Màu:" });
        _tint = new LineEdit { PlaceholderText = "#ffffff", CustomMinimumSize = new Vector2(90, 0) };
        _tint.TextSubmitted += _ => FromEditor();
        _tint.FocusExited += FromEditor;
        row3.AddChild(_tint);

        _ovrInfo = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(430, 0) };
        v.AddChild(_ovrInfo);
        var row4 = new HBoxContainer();
        v.AddChild(row4);
        _saveBtn = new Button { Text = "Lưu vào game" };
        _saveBtn.Pressed += SaveOverrides;
        row4.AddChild(_saveBtn);
        Btn(row4, "Mở thư mục", () => { Directory.CreateDirectory(_lib.OverridesDir); OS.ShellOpen(_lib.OverridesDir); });
        v.AddChild(new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(430, 0),
            Text = "File được chép vào vfx-custom/ trong repo. \"Lưu vào game\" ghi vfx-custom/overrides.json; game thật nạp file này khi vào trận. " +
                   "Flipbook: chọn PNG atlas, kèm .json cùng tên (cols, rows, fps, frames) hoặc tên có dạng 8x8; chọn thêm .gdshader nếu bộ xuất có shader riêng."
        });

        var args = OS.GetCmdlineUserArgs();
        if (args.Contains("vfx-compare")) { _mode.Select(2); _lib.UseOverrides = true; }
        if (args.Contains("vfx-orig")) { _mode.Select(1); _lib.UseOverrides = false; }
        if (args.Contains("vfx-edit")) ShowEditor(true);
        UpdateSaveButton();
    }

    private void ShowEditor(bool on)
    {
        _ovrWin.Visible = on;
        _descBox.Visible = !on;
        if (on) RefreshSlots();
    }

    private void NumField(GridContainer g, string key, string label, double min, double max, double step)
    {
        g.AddChild(new Label { Text = label });
        var sb = new SpinBox { MinValue = min, MaxValue = max, Step = step, CustomMinimumSize = new Vector2(90, 0) };
        sb.ValueChanged += _ => FromEditor();
        g.AddChild(sb);
        _num[key] = sb;
    }

    /// <summary>Chiêu vừa thi triển thành chiêu đang chỉnh.</summary>
    private void EditSkill(SkillDefinition s)
    {
        if (_editSkill == s) return;
        _editSkill = s;
        RefreshSlots();
    }

    private void RefreshSlots()
    {
        if (_slots == null) return;
        int keep = _slots.GetSelectedItems().FirstOrDefault(-1);
        _slots.Clear(); _slotList.Clear();
        var s = _editSkill;
        if (s == null) { _ovrTitle.Text = "Thi triển một chiêu để chọn chiêu cần thay."; return; }
        _ovrTitle.Text = $"{s.Name} ({s.Id}) · {_ovr.Steps.Count} bước thay + {_ovr.Adds.Count} bước thêm + {_ovr.Models.Count} model trong cả game";
        for (int i = 0; i < s.Vfx.Steps.Count; i++)
        {
            var st = s.Vfx.Steps[i];
            if (st.Model.StartsWith("@" + s.Id + "#+", StringComparison.Ordinal) && _ovr.Adds.TryGetValue(st.Model[1..], out var added))
            {
                _slotList.Add(new Slot($"bước mới {st.Model[(s.Id.Length + 2)..]}", "", st.Model[1..], true));
                _slots.AddItem($"＋ {added.StepKind}/{added.Anchor} sau {added.At:0.##}s  ⇒ {added.File}");
                continue;
            }
            Add($"#{i} {st.Kind} sau {st.At:0.##}s", st.Model, VfxOverrideSet.StepKey(s.Id, i));
            Add($"#{i} {st.Kind} tâm", st.CentreModel, VfxOverrideSet.StepKey(s.Id, i, "centre"));
            Add($"#{i} {st.Kind} cuối", st.EndModel, VfxOverrideSet.StepKey(s.Id, i, "end"));
        }
        if (s.Vfx.Channel is { } ch) Add("gồng", ch.Model, VfxOverrideSet.ChannelKey(s.Id));
        Add("cast (cũ)", s.Vfx.CastModel, null);
        Add("missile (cũ)", s.Vfx.MissileModel, null);
        Add("impact (cũ)", s.Vfx.ImpactModel, null);
        Add("buff (cũ)", s.Vfx.BuffModel, null);
        if (_slotList.Count == 0) _ovrTitle.Text += "\nChiêu này không có model VFX nào để thay.";
        if (keep >= 0 && keep < _slots.ItemCount) _slots.Select(keep);
        else if (_slots.ItemCount > 0) _slots.Select(0);
        LoadSlotEditor();

        void Add(string label, string model, string? key)
        {
            if (string.IsNullOrEmpty(model)) return;
            string orig = _ovr.OriginalOf(model);
            if (string.IsNullOrEmpty(orig) && key != null && !_ovr.Steps.ContainsKey(key)) return;
            var stepE = key != null && _ovr.Steps.TryGetValue(key, out var a) ? a : null;
            var modelE = _ovr.Models.TryGetValue(VfxOverrideSet.ModelKey(orig), out var b) ? b : null;
            string mark = stepE != null ? $"  ⇒ {stepE.File} (bước)" : modelE != null ? $"  ⇒ {modelE.File} (model)" : "";
            _slotList.Add(new Slot(label, orig, key));
            _slots.AddItem($"{label}: {Or(orig)}{mark}");
        }
    }

    private Slot? CurrentSlot()
    {
        int i = _slots.GetSelectedItems().FirstOrDefault(-1);
        return i >= 0 && i < _slotList.Count ? _slotList[i] : null;
    }

    /// <summary>Mục thay thế theo phạm vi đang chọn (null nếu chưa thay).</summary>
    private VfxOverrideEntry? CurrentEntry(out string key, out bool byStep)
    {
        key = ""; byStep = false;
        var slot = CurrentSlot();
        if (slot == null) return null;
        if (slot.IsAdd) { byStep = true; key = slot.StepKey!; return _ovr.Adds.TryGetValue(key, out var a) ? a : null; }
        byStep = _scope.Selected == 0 && slot.StepKey != null;
        if (byStep) { key = slot.StepKey!; return _ovr.Steps.TryGetValue(key, out var e) ? e : null; }
        key = VfxOverrideSet.ModelKey(slot.Model);
        return _ovr.Models.TryGetValue(key, out var m) ? m : null;
    }

    private void LoadSlotEditor()
    {
        var slot = CurrentSlot();
        if (slot != null && slot.StepKey == null && _scope.Selected == 0) _scope.Select(1);
        _scope.Disabled = slot?.IsAdd == true;
        var e = CurrentEntry(out string key, out bool byStep);
        _syncing = true;
        var d = e ?? new VfxOverrideEntry();
        _num["scale"].Value = d.Scale; _num["offsetY"].Value = d.OffsetY; _num["life"].Value = d.Life; _num["size"].Value = d.Size;
        _num["cols"].Value = d.Cols; _num["rows"].Value = d.Rows; _num["frames"].Value = d.Frames; _num["fps"].Value = d.Fps;
        _num["at"].Value = d.At; ((SpinBox)_num["at"]).Editable = slot?.IsAdd == true;
        _loopBox.ButtonPressed = d.Loop; _addBox.ButtonPressed = d.Additive; _tint.Text = d.Tint;
        _billboard.Select(Math.Max(0, Array.IndexOf(new[] { "camera", "y", "ground", "none" }, d.Billboard)));
        _syncing = false;
        _ovrInfo.Text = slot == null ? "" : e == null
            ? $"{slot.Label}: đang dùng model gốc {Or(slot.Model)}. Bấm \"Chọn file…\" để thay {(byStep ? "riêng bước này" : "mọi chỗ dùng model này")}."
            : $"{(byStep ? "Bước" : "Model")} {key} ⇒ {e.Kind} {e.File}{(e.Shader != "" ? " + " + e.Shader : "")}" +
              (e.Kind == "flipbook" ? $" · lưới {e.Cols}×{e.Rows}, {e.FrameCount} khung, {e.Fps:0.#} fps = {e.CycleSeconds:0.##}s/vòng" : "");
    }

    private void FromEditor()
    {
        if (_syncing) return;
        var e = CurrentEntry(out _, out _);
        if (e == null) return;
        e.Scale = _num["scale"].Value; e.OffsetY = _num["offsetY"].Value; e.Life = _num["life"].Value; e.Size = _num["size"].Value;
        e.Cols = (int)_num["cols"].Value; e.Rows = (int)_num["rows"].Value; e.Frames = (int)_num["frames"].Value; e.Fps = _num["fps"].Value;
        e.Loop = _loopBox.ButtonPressed; e.Additive = _addBox.ButtonPressed; e.Tint = _tint.Text.Trim();
        e.Billboard = _billboard.GetItemText(_billboard.Selected);
        if (CurrentSlot()?.IsAdd == true) { e.At = _num["at"].Value; _ovr.ApplyTo(_content.Skills.Values); }
        MarkDirty();
        LoadSlotEditor();
    }

    /// <summary>Chép file đã chọn vào vfx-custom/&lt;chiêu hoặc models&gt;/ rồi tạo mục thay thế cho chỗ đang chọn.</summary>
    private void ImportFiles(string[] files)
    {
        var slot = CurrentSlot();
        bool adding = _pendingAdd && _editSkill != null;
        if ((slot == null && !adding) || files.Length == 0) return;
        string key = ""; bool byStep = true; VfxOverrideEntry? old = null;
        if (!adding) old = CurrentEntry(out key, out byStep);
        string sub = byStep ? Safe(_editSkill?.Id ?? "skill") : "models";
        string dir = Path.Combine(_lib.OverridesDir, sub);
        Directory.CreateDirectory(dir);
        string Copy(string f)
        {
            string dest = Path.Combine(dir, Path.GetFileName(f));
            if (!string.Equals(Path.GetFullPath(f), Path.GetFullPath(dest), StringComparison.OrdinalIgnoreCase)) File.Copy(f, dest, true);
            return Path.GetRelativePath(_lib.OverridesDir, dest).Replace('\\', '/');
        }
        string? glb = files.FirstOrDefault(f => f.EndsWith(".glb", StringComparison.OrdinalIgnoreCase));
        string? img = files.FirstOrDefault(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".webp", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase));
        string? shader = files.FirstOrDefault(f => f.EndsWith(".gdshader", StringComparison.OrdinalIgnoreCase));
        string? json = files.FirstOrDefault(f => f.EndsWith(".json", StringComparison.OrdinalIgnoreCase));
        VfxOverrideEntry e;
        if (glb != null) e = new VfxOverrideEntry { Kind = "glb", File = Copy(glb) };
        else if (img != null)
        {
            // Gói "Engine shaders" của Eteru: atlas.png + effect.json cùng thư mục.
            json ??= new[] { Path.ChangeExtension(img, ".json"), img + ".json", Path.Combine(Path.GetDirectoryName(img) ?? "", "effect.json") }.FirstOrDefault(File.Exists);
            e = VfxOverrideSet.GuessFlipbook(Path.GetFileName(img), json != null ? File.ReadAllText(json) : null);
            // atlas.png của mọi gói Eteru trùng tên: đặt theo tên thư mục gói để không đè nhau.
            if (Path.GetFileName(img).Equals("atlas.png", StringComparison.OrdinalIgnoreCase))
            {
                string pack = Safe(Path.GetFileName(Path.GetDirectoryName(img) ?? "") ?? "eteru");
                string dest = Path.Combine(dir, pack + "_atlas.png");
                File.Copy(img, dest, true);
                e.File = Path.GetRelativePath(_lib.OverridesDir, dest).Replace('\\', '/');
                if (json != null) File.Copy(json, Path.Combine(dir, pack + "_effect.json"), true);
            }
            else
            {
                e.File = Copy(img);
                if (json != null) Copy(json);
            }
            if (shader != null) e.Shader = Copy(shader);
        }
        else if (shader != null && old is { Kind: "flipbook" }) { old.Shader = Copy(shader); MarkDirty(); RefreshSlots(); return; }
        else { _ovrInfo.Text = "Cần chọn một file .glb hoặc một ảnh atlas (.png/.webp/.jpg)."; return; }
        if (old != null) { e.Scale = old.Scale; e.OffsetY = old.OffsetY; e.StepKind = old.StepKind; e.Anchor = old.Anchor; e.At = old.At; e.Hold = old.Hold; }
        if (adding)
        {
            var k = AddKinds[Math.Max(0, _addKind.Selected)];
            e.StepKind = k.Kind; e.Anchor = k.Anchor; e.At = _num["at"].Value;
            // Hiệu ứng bám người hoặc vùng dưới chân: mặc định nằm phẳng / lặp suốt thời gian buff.
            if (k.Kind != "hit" && e.Kind == "flipbook") e.Billboard = "camera";
            _ovr.Adds[_ovr.NextAddKey(_editSkill!.Id)] = e;
            _pendingAdd = false;
        }
        else if (slot!.IsAdd) _ovr.Adds[key] = e;
        else if (byStep) { e.Original = slot.Model; _ovr.Steps[key] = e; }
        else _ovr.Models[key] = e;
        _ovr.ApplyTo(_content.Skills.Values);
        CustomVfxFactory.ClearCache();
        MarkDirty();
        RefreshSlots();
        if (_editSkill != null) Cast(_editSkill);
    }

    private void RemoveCurrent()
    {
        var e = CurrentEntry(out string key, out bool byStep);
        if (e == null) return;
        if (CurrentSlot()?.IsAdd == true) _ovr.Adds.Remove(key);
        else if (byStep) _ovr.RemoveStep(key); else _ovr.Models.Remove(key);
        _ovr.ApplyTo(_content.Skills.Values);
        MarkDirty();
        RefreshSlots();
    }

    private void SaveOverrides()
    {
        try
        {
            _ovr.Save(_lib.OverridesDir);
            // Godot không nhập (import) thư mục có .gdignore, nếu sau này thư mục được dời vào game/.
            _dirty = false;
            _ovrInfo.Text = $"Đã lưu {_ovr.Steps.Count} bước + {_ovr.Models.Count} model vào {Path.Combine(_lib.OverridesDir, VfxOverrideSet.FileName)}. Game thật dùng từ trận sau.";
        }
        catch (Exception ex) { _ovrInfo.Text = "Lưu lỗi: " + ex.Message; }
        UpdateSaveButton();
    }

    private void MarkDirty() { _dirty = true; UpdateSaveButton(); }
    private void UpdateSaveButton() { if (_saveBtn != null) _saveBtn.Text = _dirty ? "Lưu vào game *" : "Lưu vào game"; }

    private static string Safe(string s) => string.Concat(s.Select(c => char.IsLetterOrDigit(c) || c is '_' or '-' ? c : '_'));

    /// <summary>Chế độ song song: nhân vật thứ hai (và mục tiêu thứ hai) ở hàng sau chạy VFX gốc để so với bản mới ở hàng trước.</summary>
    private void RefreshCompareActors()
    {
        _caster2?.QueueFree(); _caster2 = null;
        _target2?.QueueFree(); _target2 = null;
        _tagNew?.QueueFree(); _tagNew = null;
        _tagOld?.QueueFree(); _tagOld = null;
        if (_mode == null || _mode.Selected != 2) return;
        if (_casterEntry != null)
        {
            _caster2 = LoadActor(_casterEntry, new Vector3(0, 0, CompareZ), out _);
            if (_caster2 != null) { _caster2.RotationDegrees = new Vector3(0, 90, 0); PlayClip(_caster2, _anim, "stand"); }
        }
        if (_targetEntry != null)
        {
            _target2 = LoadActor(_targetEntry, TargetPos + new Vector3(0, 0, CompareZ), out _);
            if (_target2 != null) _target2.RotationDegrees = new Vector3(0, -90, 0);
        }
        _tagNew = new Label3D { Text = "MỚI", Position = new Vector3(-2, 3, 0), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 64, Modulate = new Color(0.5f, 1f, 0.6f) };
        _tagOld = new Label3D { Text = "GỐC", Position = new Vector3(-2, 3, CompareZ), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 64, Modulate = new Color(1f, 0.8f, 0.5f) };
        _stage.AddChild(_tagNew); _stage.AddChild(_tagOld);
    }

    /// <summary>Chạy cùng chiêu bằng thư viện VFX gốc ở hàng sau (cùng hướng, cùng khoảng cách tới mục tiêu).</summary>
    private void BeginCompare(int id, SkillDefinition s, Vector3 aim)
    {
        if (_mode == null || _mode.Selected != 2) return;
        _playerOrig ??= new SkillVfxPlayer(_stage, _libOrig);
        var off = new Vector3(0, 0, CompareZ);
        if (_caster2 != null && _caster != null) _caster2.Rotation = _caster.Rotation;
        var ctx = new VfxCastContext(_caster2, off, _casterScale, aim + off, () => new[] { TargetPos + off });
        _playerOrig.Begin(id, s, ctx, driveAnimation: true);
    }
}

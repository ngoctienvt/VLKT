using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.AutoPlay;

namespace VLKT.UI;

/// <summary>Ô chọn việc khi treo máy: luyện tại chỗ, Sư Môn, Dã Tẩu hoặc theo từng đồng đội theo tên. Dùng chung cho bảng trạng thái và bảng thiết lập.</summary>
public partial class AutoModePicker : OptionButton
{
    private IReadOnlyList<AutoMode> _modes = Array.Empty<AutoMode>();
    private AutoPlayDriver? _auto;

    public AutoModePicker()
    {
        FitToLongestItem = false;
        ClipText = true;
        ItemSelected += i => { if (_auto != null && i < _modes.Count) _auto.SelectMode(_modes[(int)i]); };
    }

    /// <summary>Theo đúng việc đang chạy và đồng đội đang có; danh sách đang mở thì để yên cho người chơi chọn.</summary>
    public void Refresh(AutoPlayDriver auto)
    {
        _auto = auto;
        if (GetPopup().Visible) return;
        var modes = auto.Modes();
        if (!modes.SequenceEqual(_modes))
        {
            _modes = modes;
            Clear();
            foreach (var m in modes) AddItem(m.Label);
        }
        int now = auto.CurrentModeIndex(modes);
        if (Selected != now) Selected = now;
    }
}

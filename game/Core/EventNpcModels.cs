namespace VLKT.Core;

/// <summary>Model gốc của NPC và vật thể do host dựng tạm mà bảng quái (Sandbox.Units) không có.</summary>
public static class EventNpcModels
{
    public static string? Of(string unitId) => unitId switch
    {
        TuLinhRules.TreeUnit => TuLinhRules.TreeModel,
        YenTiecRules.ChefUnit => YenTiecRules.ChefModel,
        YenTiecRules.TableUnit => YenTiecRules.TableModel,
        _ => null
    };
}

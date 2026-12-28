namespace VLKT.Core.AutoPlay;

public enum AutoIntentKind
{
    None = 0,
    UsePotion = 1,
    CastSkill = 2,
    PressTomeV = 3,
    Move = 4,
    AttackTarget = 5,
    PickupLoot = 6,
    ToggleAutoAttack = 7,
    /// <summary>Bấm một nút giao diện: đi Sư Môn, nói chuyện, nhận, trả, hủy, về thành.</summary>
    UiAction = 8,
    /// <summary>Tắt Auto và báo lý do.</summary>
    Stop = 9
}

public sealed record AutoIntent(
    AutoIntentKind Kind,
    string SkillId = "",
    string ItemInstanceId = "",
    string ItemId = "",
    string TargetId = "",
    double TargetX = 0,
    double TargetZ = 0,
    string Reason = "",
    string WarningKey = "",
    string WarningMessage = "")
{
    public static AutoIntent None(string reason = "", string warningKey = "", string warningMessage = "") =>
        new(AutoIntentKind.None, Reason: reason, WarningKey: warningKey, WarningMessage: warningMessage);

    /// <summary>Tên thao tác, tham số chữ và số của <see cref="AutoIntentKind.UiAction"/>.</summary>
    public string UiKind { get; init; } = "";
    public string UiArg { get; init; } = "";
    public string UiArg2 { get; init; } = "";
    public int UiNumber { get; init; }

    public static AutoIntent UiAction(string kind, string arg, int number, string reason) =>
        new(AutoIntentKind.UiAction, Reason: reason) { UiKind = kind, UiArg = arg, UiNumber = number };

    public static AutoIntent Stop(string message) => new(AutoIntentKind.Stop, Reason: message);

    public static AutoIntent UsePotion(string instanceId, string itemId, string reason) =>
        new(AutoIntentKind.UsePotion, ItemInstanceId: instanceId, ItemId: itemId, Reason: reason);

    public static AutoIntent CastSkill(string skillId, string targetId, double x, double z, string reason) =>
        new(AutoIntentKind.CastSkill, SkillId: skillId, TargetId: targetId, TargetX: x, TargetZ: z, Reason: reason);

    public static AutoIntent PressTomeV(string reason) =>
        new(AutoIntentKind.PressTomeV, SkillId: "jianghu_tome", Reason: reason);

    public static AutoIntent Move(double x, double z, string reason) =>
        new(AutoIntentKind.Move, TargetX: x, TargetZ: z, Reason: reason);

    public static AutoIntent AttackTarget(string targetId, double x, double z, string reason) =>
        new(AutoIntentKind.AttackTarget, TargetId: targetId, TargetX: x, TargetZ: z, Reason: reason);

    public static AutoIntent PickupLoot(string lootId, double x, double z, string reason) =>
        new(AutoIntentKind.PickupLoot, TargetId: lootId, TargetX: x, TargetZ: z, Reason: reason);

    public static AutoIntent ToggleAutoAttack(string skillId, string reason) =>
        new(AutoIntentKind.ToggleAutoAttack, SkillId: skillId, Reason: reason);
}

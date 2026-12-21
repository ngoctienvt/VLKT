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
    ToggleAutoAttack = 7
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

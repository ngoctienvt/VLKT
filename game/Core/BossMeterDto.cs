using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VLKT.Core;

/// <summary>Một dòng nguồn sát thương của một người: kỹ năng, đánh thường, thú… tách theo hệ số ngũ hành.</summary>
public sealed record BossMeterSourceDto(DamageTag Tag, double Damage);

/// <summary>Một người tham gia. PlayerId rỗng: máu mất do cơ chế phụ bản, không thuộc về ai.</summary>
public sealed record BossMeterPlayerDto(string PlayerId, string Name, double Damage, List<BossMeterSourceDto> Sources)
{
    /// <summary>Sát thương theo quan hệ ngũ hành; trung tính gồm cả đòn không xét hệ.</summary>
    [JsonIgnore] public double AdvantageDamage => Sum(ElementRelation.Advantage);
    [JsonIgnore] public double DisadvantageDamage => Sum(ElementRelation.Disadvantage);
    [JsonIgnore] public double NeutralDamage => Damage - AdvantageDamage - DisadvantageDamage;

    private double Sum(ElementRelation relation)
    {
        double sum = 0;
        foreach (var s in Sources) if (DamageTag.RelationOf(s.Tag.ElementMult) == relation) sum += s.Damage;
        return sum;
    }
}

/// <summary>Bảng đo của một boss. Ended: đã ngừng đo; Killed: ngừng vì boss bị hạ.</summary>
public sealed record BossMeterDto(int Serial, string BossName, ElementType BossElement, double Seconds, bool Ended, bool Killed,
    double TotalDamage, List<BossMeterPlayerDto> Players)
{
    private static readonly JsonSerializerOptions Options = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault };

    /// <summary>Mọi người dùng chung thời gian trận nên DPS so được với nhau.</summary>
    public double DpsOf(BossMeterPlayerDto player) => player.Damage / Seconds;
    public double ShareOf(BossMeterPlayerDto player) => TotalDamage > 0 ? player.Damage / TotalDamage : 0;

    public static string Serialize(IReadOnlyList<BossMeterDto> meters) => JsonSerializer.Serialize(meters, Options);
    public static List<BossMeterDto> Deserialize(string json) => JsonSerializer.Deserialize<List<BossMeterDto>>(json, Options) ?? new();
}

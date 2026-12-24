using System;

namespace VLKT.Core.AutoPlay;

/// <summary>Kết quả một lượt treo máy: cộng dồn kinh nghiệm qua các lần lên cấp, tính theo giờ, và câu tổng kết khi dừng.</summary>
public sealed class AutoRunStats
{
    /// <summary>Chạy chưa đủ lâu thì chưa hiện tốc độ, và dừng cũng không cần tổng kết.</summary>
    public const double MinSeconds = 30.0;

    private int _level = -1;
    private long _exp;
    private int _contributionAtStart;

    public double StartedAt { get; private set; } = -1;
    public long ExpGained { get; private set; }
    public int ContributionGained { get; private set; }
    public int Deaths { get; private set; }
    public bool Running => StartedAt >= 0;
    private bool _dead;

    public void Start(double now, int level, long exp, int contribution)
    {
        (StartedAt, _level, _exp, _contributionAtStart) = (now, level, exp, contribution);
        (ExpGained, ContributionGained, Deaths, _dead) = (0, 0, 0, false);
    }

    public void Track(int level, long exp, int contribution, bool dead, Func<int, long> expForLevel)
    {
        if (!Running) return;
        long gained = exp - _exp;
        for (int lv = _level; lv < level; lv++) gained += expForLevel(lv);
        // Mất kinh nghiệm khi chết hoặc đổi cấp do chuyển sinh không phải là "kiếm được".
        if (level >= _level && gained > 0) ExpGained += gained;
        (_level, _exp) = (level, exp);
        ContributionGained = Math.Max(ContributionGained, contribution - _contributionAtStart);
        if (dead && !_dead) Deaths++;
        _dead = dead;
    }

    public void Stop() => StartedAt = -1;

    public double Seconds(double now) => Running ? now - StartedAt : 0;
    public long ExpPerHour(double now) => Seconds(now) < MinSeconds ? 0 : (long)(ExpGained * 3600.0 / Seconds(now));

    /// <summary>Rỗng nếu chạy quá ngắn.</summary>
    public string Summary(double now, int quests)
    {
        double t = Seconds(now);
        if (t < MinSeconds) return "";
        int minutes = (int)(t / 60);
        string time = minutes >= 60 ? $"{minutes / 60} giờ {minutes % 60} phút" : minutes > 0 ? $"{minutes} phút" : $"{(int)t} giây";
        string text = $"Auto đã chạy {time}: {ExpGained:N0} kinh nghiệm";
        if (quests > 0) text += $", {quests} nhiệm vụ Sư Môn";
        if (ContributionGained > 0) text += $", {ContributionGained:N0} cống hiến";
        if (Deaths > 0) text += $", trọng thương {Deaths} lần";
        return text + ".";
    }
}

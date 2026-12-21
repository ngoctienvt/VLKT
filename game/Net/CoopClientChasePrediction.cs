using System;
using VLKT.Core;

namespace VLKT.Net;

/// <summary>
/// Máy khách: bấm đánh quái thì nhân vật mình chạy tới tầm đánh ngay, không đứng chờ host trả snapshot.
/// Host vẫn quyết định đòn đánh; nếu vị trí host lệch khỏi vết dự đoán thì <see cref="LocalMovePredictor.Reconcile"/> chịu theo host.
/// </summary>
public partial class CoopNetworkManager
{
    /// <summary>Đặt lại đích đuổi theo vị trí quái mới nhất sau mỗi khoảng này.</summary>
    public const double ChaseRepathSeconds = 0.2;

    /// <summary>Dừng sớm hơn tầm thật một chút để host (trễ hơn) chắc chắn cũng đã vào tầm khi tới chỗ đó.</summary>
    public const double ChaseRangeMargin = 0.15;

    private string _chaseMobId = "";
    private double _chaseRepathTimer;

    /// <summary>Quái máy khách đang tự đuổi theo (rỗng nếu không).</summary>
    public string ClientChaseMobId => _chaseMobId;

    private void StartClientChase(string mobId)
    {
        if (IsHost || _mirrorSession == null) return;
        _chaseMobId = mobId;
        _chaseRepathTimer = 0;
    }

    private void StopClientChase() => _chaseMobId = "";

    /// <summary>
    /// Gọi mỗi khung trên máy khách. <paramref name="mobPos"/> trả vị trí và bán kính va chạm của quái theo snapshot,
    /// hoặc null nếu quái đã chết / không còn thấy.
    /// </summary>
    public void TickClientChase(double delta, Func<string, (double X, double Z, double Radius)?> mobPos)
    {
        if (IsHost || _chaseMobId.Length == 0 || _mirrorSession is not { } ms) return;
        if (mobPos(_chaseMobId) is not { } mob || !(_lastLiveSelf?.CanMove ?? true) || ms.Entity.IsDancing)
        {
            StopClientChase();
            return;
        }
        _chaseRepathTimer -= delta;
        if (_chaseRepathTimer > 0) return;
        _chaseRepathTimer = ChaseRepathSeconds;

        var hero = ms.Entity;
        double reach = HeroBasicAttackRules.WeaponRangeMeters(hero.SectId, hero.Branch) + hero.CollisionRadius + mob.Radius;
        LocalMove.Order(Pathing, mob.X, mob.Z, Math.Max(0.1, reach - ChaseRangeMargin));
    }
}

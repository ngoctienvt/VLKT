using VLKT.Core;

namespace VLKT.Net;

/// <summary>
/// Hỗn loạn của anh hùng (JASS zze/qOjw8): lúc dính ra lệnh "stop", rồi mỗi 0,3s ra lệnh "move" tới điểm ngẫu nhiên.
/// Như bản gốc, người chơi vẫn ra lệnh được (đi, đánh, ra chiêu) nhưng mỗi nhịp lệnh "move" ép buộc đè lên lệnh đang chạy.
/// </summary>
public partial class CoopNetworkManager
{
    private void TickPlayerConfuse(PlayerSession s, double delta)
    {
        var step = ConfuseWander.Tick(s.Entity, delta, _rng, out double x, out double z);
        if (step is not (ConfuseWanderStep.Started or ConfuseWanderStep.NewPoint)) return;

        // "stop" lúc dính và lệnh "move" mỗi nhịp đều cắt đòn đánh / vận công đang làm.
        Combat?.InterruptChannel(s.Entity);
        s.AutoAttackTargetMobId = "";
        s.AttackSwing.Cancel();
        s.MoveWaypoints.Clear();
        s.HasMoveOrder = false;
        if (step == ConfuseWanderStep.NewPoint && !s.Entity.IsDisplaced)
            IssueMoveOrder(s, x, z, forceRecompute: true);
    }
}

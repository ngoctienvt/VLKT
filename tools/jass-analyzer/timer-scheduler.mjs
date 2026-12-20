/**
 * Deterministic game clock for the JASS sandbox: TimerStart schedules callbacks,
 * `advanceTo(t)` fires them in time order (periodic timers re-arm).
 */
export function createTimerScheduler() {
  let clock = 0;
  let seq = 0;
  let current = null;
  const queue = []; // { at, seq, timer }

  function remove(timer) {
    const i = queue.findIndex(e => e.timer === timer);
    if (i >= 0) queue.splice(i, 1);
  }
  function schedule(timer) {
    remove(timer);
    queue.push({ at: clock + Math.max(timer.timeout, 0), seq: seq++, timer });
  }

  /** Natives that replace the sandbox's static timer stubs. */
  const natives = {
    TimerStart: (tm, timeout, periodic, cb) => {
      if (!tm) return;
      tm.timeout = Number(timeout) || 0;
      tm.periodic = Boolean(periodic);
      tm.callback = typeof cb === 'function' ? cb : null;
      tm.callbackName = tm.callback?.name || null;
      tm.started = true;
      tm.startedAt = clock;
      schedule(tm);
    },
    PauseTimer: tm => { if (tm) { tm.started = false; remove(tm); } },
    ResumeTimer: tm => { if (tm && !tm.started) { tm.started = true; schedule(tm); } },
    DestroyTimer: tm => { if (tm) { tm.started = false; tm.destroyed = true; remove(tm); } },
    GetExpiredTimer: () => current,
    TimerGetTimeout: tm => tm?.timeout || 0,
    TimerGetElapsed: tm => (tm?.started ? clock - (tm.startedAt ?? clock) : 0),
    TimerGetRemaining: tm => {
      const e = queue.find(q => q.timer === tm);
      return e ? Math.max(e.at - clock, 0) : 0;
    },
  };

  /**
   * Fire every timer due up to `t`.
   * @param {number} t absolute time
   * @param {(timer, fn) => void} invoke runs one callback (error handling, op reset, context)
   * @param {number} [maxFires] safety cap
   */
  function advanceTo(t, invoke, maxFires = 200000) {
    let fires = 0;
    while (queue.length && fires < maxFires) {
      queue.sort((a, b) => a.at - b.at || a.seq - b.seq);
      if (queue[0].at > t) break;
      const { at, timer } = queue.shift();
      clock = at;
      if (timer.periodic) {
        queue.push({ at: clock + Math.max(timer.timeout, 0.001), seq: seq++, timer });
        timer.startedAt = clock;
      } else {
        timer.started = false;
      }
      if (!timer.callback) continue;
      const prev = current;
      current = timer;
      try { invoke(timer, timer.callback); } finally { current = prev; }
      fires++;
    }
    clock = Math.max(clock, t);
    return fires;
  }

  return { natives, advanceTo, now: () => clock, pending: () => queue.length };
}

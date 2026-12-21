/**
 * WC3 JASS Runtime Sandbox & Dynamic Data Dumper
 *
 * Executes transpiled war3map.j (`main()` + optional startup timers) in a mocked WC3 runtime
 * and dumps all populated hashtables, global arrays, triggers, regions, units, and timers
 * with 4-char rawcodes & StringHash keys automatically decoded.
 */
import fs from 'fs';
import path from 'path';
import { pathToFileURL } from 'url';
import { transpileJass } from './jass-transpile.mjs';
import { loadTips } from './tips.mjs';

const MAP_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/_spike/map';
const RAW_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw';
const TRANSPILED_FILE = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/_spike/war3map.transpiled.mjs';
const OUT_DIR = (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/raw/sandbox-dump';

// ---- Exact WC3 StringHash (Jenkins lookup3 hashlittle on uppercase, '/' -> '\') ----
function wc3StringHash(str) {
  if (typeof str !== 'string') return 0;
  // Convert to UTF-8 bytes after WC3 normalization (a-z -> A-Z, '/' -> '\')
  let norm = '';
  for (let i = 0; i < str.length; i++) {
    let c = str.charCodeAt(i);
    if (c === 47) c = 92; // '/' -> '\'
    else if (c >= 97 && c <= 122) c -= 32; // a-z -> A-Z
    norm += String.fromCharCode(c);
  }
  const bytes = Buffer.from(norm, 'utf8');
  let len = bytes.length;
  let a = (0xdeadbeef + len) >>> 0;
  let b = a;
  let c = a;

  const rot = (x, k) => ((x << k) | (x >>> (32 - k))) >>> 0;
  let off = 0;
  while (len > 12) {
    a = (a + (bytes[off] | (bytes[off + 1] << 8) | (bytes[off + 2] << 16) | (bytes[off + 3] << 24))) >>> 0;
    b = (b + (bytes[off + 4] | (bytes[off + 5] << 8) | (bytes[off + 6] << 16) | (bytes[off + 7] << 24))) >>> 0;
    c = (c + (bytes[off + 8] | (bytes[off + 9] << 8) | (bytes[off + 10] << 16) | (bytes[off + 11] << 24))) >>> 0;

    a = (a - c) >>> 0; a = (a ^ rot(c, 4)) >>> 0; c = (c + b) >>> 0;
    b = (b - a) >>> 0; b = (b ^ rot(a, 6)) >>> 0; a = (a + c) >>> 0;
    c = (c - b) >>> 0; c = (c ^ rot(b, 8)) >>> 0; b = (b + a) >>> 0;
    a = (a - c) >>> 0; a = (a ^ rot(c, 16)) >>> 0; c = (c + b) >>> 0;
    b = (b - a) >>> 0; b = (b ^ rot(a, 19)) >>> 0; a = (a + c) >>> 0;
    c = (c - b) >>> 0; c = (c ^ rot(b, 4)) >>> 0; b = (b + a) >>> 0;

    len -= 12;
    off += 12;
  }

  switch (len) {
    case 12: c = (c + (bytes[off + 11] << 24)) >>> 0;
    case 11: c = (c + (bytes[off + 10] << 16)) >>> 0;
    case 10: c = (c + (bytes[off + 9] << 8)) >>> 0;
    case 9:  c = (c + bytes[off + 8]) >>> 0;
    case 8:  b = (b + (bytes[off + 7] << 24)) >>> 0;
    case 7:  b = (b + (bytes[off + 6] << 16)) >>> 0;
    case 6:  b = (b + (bytes[off + 5] << 8)) >>> 0;
    case 5:  b = (b + bytes[off + 4]) >>> 0;
    case 4:  a = (a + (bytes[off + 3] << 24)) >>> 0;
    case 3:  a = (a + (bytes[off + 2] << 16)) >>> 0;
    case 2:  a = (a + (bytes[off + 1] << 8)) >>> 0;
    case 1:  a = (a + bytes[off]) >>> 0; break;
    case 0:  return c | 0;
  }

  c = (c ^ b) >>> 0; c = (c - rot(b, 14)) >>> 0;
  a = (a ^ c) >>> 0; a = (a - rot(c, 11)) >>> 0;
  b = (b ^ a) >>> 0; b = (b - rot(a, 25)) >>> 0;
  c = (c ^ b) >>> 0; c = (c - rot(b, 16)) >>> 0;
  a = (a ^ c) >>> 0; a = (a - rot(c, 4)) >>> 0;
  b = (b ^ a) >>> 0; b = (b - rot(a, 14)) >>> 0;
  c = (c ^ b) >>> 0; c = (c - rot(b, 24)) >>> 0;

  return c | 0;
}

function intToFourCC(n) {
  if (typeof n !== 'number' || !Number.isInteger(n)) return null;
  const u = n >>> 0;
  const b0 = (u >>> 24) & 0xff;
  const b1 = (u >>> 16) & 0xff;
  const b2 = (u >>> 8) & 0xff;
  const b3 = u & 0xff;
  const ok = b => (b >= 48 && b <= 57) || (b >= 65 && b <= 90) || (b >= 97 && b <= 122);
  if (ok(b0) && ok(b1) && ok(b2) && ok(b3)) {
    return String.fromCharCode(b0, b1, b2, b3);
  }
  return null;
}

function stripColor(s) {
  if (typeof s !== 'string') return s;
  return s.replace(/\|c[0-9a-fA-F]{8}/g, '').replace(/\|r/g, '');
}

function loadObjectNames() {
  const names = new Map();
  const loadJson = (p) => {
    try { return JSON.parse(fs.readFileSync(p, 'utf8')); } catch { return {}; }
  };
  for (const [file, key] of [
    ['unit-types.json', 'name'],
    ['abilities.json', 'name'],
    ['items.json', 'name']
  ]) {
    const obj = loadJson(path.join(RAW_DIR, file));
    for (const [id, data] of Object.entries(obj)) {
      const nm = data?.name || data?.Name || data?.tip || data?.Tip;
      if (nm && !names.has(id)) names.set(id, stripColor(String(nm)).trim());
    }
  }
  // Fallback from Campaign*.txt
  for (const rel of ['Units/CampaignUnitStrings.txt', 'Units/CampaignAbilityStrings.txt', 'Units/ItemStrings.txt', 'Units/CommonAbilityStrings.txt']) {
    const p = path.join(MAP_DIR, rel);
    if (!fs.existsSync(p)) continue;
    let id = null;
    for (const line of fs.readFileSync(p, 'utf8').split(/\r?\n/)) {
      const m = line.match(/^\[(\w{4})\]/);
      if (m) { id = m[1]; continue; }
      if (id && !names.has(id)) {
        const n = line.match(/^(?:Name|Tip)=(.*)/);
        if (n && n[1].trim()) names.set(id, stripColor(n[1]).trim());
      }
    }
  }
  return names;
}

/**
 * @param {object} [options]
 * @param {(api: object) => object} [options.extend] returns extra/overriding natives (used by tools/jass-analyzer cast tracing)
 * @param {(name: string, args: any[], result: any) => void} [options.onNativeCall] observer for every native call
 */
export function createWC3Runtime(options = {}) {
  const objNames = loadObjectNames();
  const tips = loadTips(path.join(MAP_DIR, 'Units/CampaignAbilityStrings.txt'));

  let nextHandleId = 0x100000;
  const handles = new Map();
  const hashtables = [];
  const globalArrays = new Map(); // name -> { type, defaultVal, data: Map }
  const triggers = [];
  const timers = [];
  const units = [];
  const items = [];
  const rects = [];
  const hashToString = new Map();
  const missingNatives = new Map();
  const missingGlobals = new Map();
  const execLog = [];
  const errors = [];

  function allocHandle(kind, props = {}) {
    const h = { _id: nextHandleId++, _kind: kind, ...props };
    handles.set(h._id, h);
    return h;
  }

  // Players 0..27
  const players = [];
  for (let i = 0; i < 28; i++) {
    players.push(allocHandle('player', {
      index: i,
      name: i === 0 ? 'Player 1' : `Player ${i + 1}`,
      slotState: i === 0 ? 1 : 0, // PLAYER_SLOT_STATE_PLAYING = 1 for Player 0
      controller: i === 0 ? 0 : 1, // MAP_CONTROL_USER = 0
      gold: 0,
      lumber: 0,
      alliances: new Map()
    }));
  }

  const worldBounds = allocHandle('rect', { minX: -32768, minY: -32768, maxX: 32768, maxY: 32768 });
  const playableArea = allocHandle('rect', { minX: -29952, minY: -30208, maxX: 29952, maxY: 29696 });

  let runnerRef = null;
  let currentTrigger = null;
  let currentTimer = null;
  let currentEnumUnit = null;
  let currentEnumPlayer = null;
  let rngSeed = 123456789;
  function rand() {
    rngSeed = (rngSeed * 1664525 + 1013904223) >>> 0;
    return rngSeed / 0x100000000;
  }

  // Known BJ / WC3 constants
  const extGlobals = new Map(Object.entries({
    bj_PI: Math.PI,
    bj_E: Math.E,
    bj_DEGTORAD: Math.PI / 180,
    bj_RADTODEG: 180 / Math.PI,
    bj_MAX_PLAYERS: 12,
    bj_MAX_PLAYER_SLOTS: 16,
    bj_PLAYER_NEUTRAL_VICTIM: 13,
    bj_PLAYER_NEUTRAL_EXTRA: 14,
    bj_mapInitialPlayableArea: playableArea,
    bj_mapInitialCameraBounds: playableArea,
    bj_lastCreatedUnit: null,
    bj_lastCreatedItem: null,
    bj_lastCreatedGroup: null,
    bj_lastCreatedEffect: null,
    bj_lastCreatedTimerDialog: null,
    bj_lastCreatedQuest: null,
    bj_lastCreatedQuestItem: null,
    bj_lastCreatedMultiboard: null,
    bj_lastCreatedLeaderboard: null,
    bj_forLoopAIndex: 0,
    bj_forLoopAIndexEnd: 0,
    bj_forLoopBIndex: 0,
    bj_forLoopBIndexEnd: 0,
    bj_wantDestroyGroup: false,
    CAMERA_MARGIN_LEFT: 0,
    CAMERA_MARGIN_RIGHT: 1,
    CAMERA_MARGIN_TOP: 2,
    CAMERA_MARGIN_BOTTOM: 3,
    PLAYER_SLOT_STATE_EMPTY: 0,
    PLAYER_SLOT_STATE_PLAYING: 1,
    PLAYER_SLOT_STATE_LEFT: 2,
    MAP_CONTROL_USER: 0,
    MAP_CONTROL_COMPUTER: 1,
    MAP_CONTROL_RESCUABLE: 2,
    MAP_CONTROL_NEUTRAL: 3,
    MAP_CONTROL_CREEP: 4,
    MAP_CONTROL_NONE: 5,
    PLAYER_NEUTRAL_AGGRESSIVE: 12,
    PLAYER_NEUTRAL_PASSIVE: 15,
    PLAYER_STATE_RESOURCE_GOLD: 1,
    PLAYER_STATE_RESOURCE_LUMBER: 2,
    UNIT_STATE_LIFE: 0,
    UNIT_STATE_MAX_LIFE: 1,
    UNIT_STATE_MANA: 2,
    UNIT_STATE_MAX_MANA: 3,
  }));

  function htSave(ht, pk, ck, type, val) {
    if (!ht || !ht.data) return false;
    let parent = ht.data.get(pk);
    if (!parent) { parent = new Map(); ht.data.set(pk, parent); }
    parent.set(ck, { type, val });
    return true;
  }

  function htLoad(ht, pk, ck, defVal) {
    if (!ht || !ht.data) return defVal;
    const parent = ht.data.get(pk);
    if (!parent) return defVal;
    const entry = parent.get(ck);
    return entry ? entry.val : defVal;
  }

  function htHave(ht, pk, ck) {
    if (!ht || !ht.data) return false;
    const parent = ht.data.get(pk);
    return Boolean(parent && parent.has(ck));
  }

  const natives = {
    // ---- Core & Handles ----
    GetBJMaxPlayerSlots: () => 16,
    GetBJMaxPlayers: () => 12,
    ConvertPlayerUnitEvent: (i) => i | 0,
    ConvertPlayerEvent: (i) => i | 0,
    ConvertOsKeyType: (i) => i | 0,
    ConvertPlayerColor: (i) => i | 0,
    TriggerRegisterEnterRectSimple: (tr, r) => {
      if (tr) tr.events.push({ type: 'EnterRect', rect: r ? { minX: r.minX, minY: r.minY, maxX: r.maxX, maxY: r.maxY } : null });
    },
    TriggerRegisterPlayerEventLeave: (tr, p) => {
      if (tr) tr.events.push({ type: 'PlayerLeave', player: p?.index });
    },
    BlzTriggerRegisterPlayerSyncEvent: (tr, p, prefix, fromServer) => {
      if (tr) tr.events.push({ type: 'SyncEvent', player: p?.index, prefix, fromServer });
    },
    CreateQuestBJ: (qType, title, desc, icon) => {
      const q = allocHandle('quest', { qType, title: String(title), desc: String(desc), icon: String(icon) });
      extGlobals.set('bj_lastCreatedQuest', q);
      return q;
    },
    GetHandleId: (h) => (h && typeof h === 'object' && '_id' in h) ? h._id : 0,
    StringHash: (s) => {
      const h = wc3StringHash(String(s ?? ''));
      if (typeof s === 'string' && !hashToString.has(h)) hashToString.set(h, s);
      return h;
    },
    ExecuteFunc: (name) => {
      const fn = runnerRef?.funcs?.[name];
      if (!fn) {
        execLog.push({ fn: name, status: 'not_found' });
        return;
      }
      try {
        runnerRef.resetOps();
        fn();
        execLog.push({ fn: name, status: 'ok' });
      } catch (e) {
        errors.push({ fn: name, error: e.message });
        execLog.push({ fn: name, status: 'error', error: e.message });
      }
    },
    InitBlizzard: () => {},
    TriggerSleepAction: () => {},
    PolledWait: () => {},

    // ---- Hashtables ----
    InitHashtable: () => {
      const ht = allocHandle('hashtable', { data: new Map() });
      hashtables.push(ht);
      return ht;
    },
    SaveInteger: (ht, pk, ck, v) => htSave(ht, pk | 0, ck | 0, 'int', v | 0),
    SaveReal: (ht, pk, ck, v) => htSave(ht, pk | 0, ck | 0, 'real', Number(v) || 0),
    SaveBoolean: (ht, pk, ck, v) => htSave(ht, pk | 0, ck | 0, 'bool', Boolean(v)),
    SaveStr: (ht, pk, ck, v) => htSave(ht, pk | 0, ck | 0, 'str', v == null ? '' : String(v)),
    SaveUnitHandle: (ht, pk, ck, v) => htSave(ht, pk | 0, ck | 0, 'unit', v),
    SaveItemHandle: (ht, pk, ck, v) => htSave(ht, pk | 0, ck | 0, 'item', v),
    SaveTriggerHandle: (ht, pk, ck, v) => htSave(ht, pk | 0, ck | 0, 'trigger', v),
    SaveTimerHandle: (ht, pk, ck, v) => htSave(ht, pk | 0, ck | 0, 'timer', v),
    SaveGroupHandle: (ht, pk, ck, v) => htSave(ht, pk | 0, ck | 0, 'group', v),
    SavePlayerHandle: (ht, pk, ck, v) => htSave(ht, pk | 0, ck | 0, 'player', v),
    SaveRectHandle: (ht, pk, ck, v) => htSave(ht, pk | 0, ck | 0, 'rect', v),
    SaveLocationHandle: (ht, pk, ck, v) => htSave(ht, pk | 0, ck | 0, 'location', v),
    SaveEffectHandle: (ht, pk, ck, v) => htSave(ht, pk | 0, ck | 0, 'effect', v),
    SaveAbilityHandle: (ht, pk, ck, v) => htSave(ht, pk | 0, ck | 0, 'ability', v),
    SaveLightningHandle: (ht, pk, ck, v) => htSave(ht, pk | 0, ck | 0, 'lightning', v),
    SaveDialogHandle: (ht, pk, ck, v) => htSave(ht, pk | 0, ck | 0, 'dialog', v),
    SaveButtonHandle: (ht, pk, ck, v) => htSave(ht, pk | 0, ck | 0, 'button', v),
    SaveSoundHandle: (ht, pk, ck, v) => htSave(ht, pk | 0, ck | 0, 'sound', v),
    SaveFrameHandle: (ht, pk, ck, v) => htSave(ht, pk | 0, ck | 0, 'frame', v),
    SaveAgentHandle: (ht, pk, ck, v) => htSave(ht, pk | 0, ck | 0, 'agent', v),

    LoadInteger: (ht, pk, ck) => htLoad(ht, pk | 0, ck | 0, 0),
    LoadReal: (ht, pk, ck) => htLoad(ht, pk | 0, ck | 0, 0),
    LoadBoolean: (ht, pk, ck) => htLoad(ht, pk | 0, ck | 0, false),
    LoadStr: (ht, pk, ck) => htLoad(ht, pk | 0, ck | 0, ''),
    LoadUnitHandle: (ht, pk, ck) => htLoad(ht, pk | 0, ck | 0, null),
    LoadItemHandle: (ht, pk, ck) => htLoad(ht, pk | 0, ck | 0, null),
    LoadTriggerHandle: (ht, pk, ck) => htLoad(ht, pk | 0, ck | 0, null),
    LoadTimerHandle: (ht, pk, ck) => htLoad(ht, pk | 0, ck | 0, null),
    LoadGroupHandle: (ht, pk, ck) => htLoad(ht, pk | 0, ck | 0, null),
    LoadPlayerHandle: (ht, pk, ck) => htLoad(ht, pk | 0, ck | 0, null),
    LoadRectHandle: (ht, pk, ck) => htLoad(ht, pk | 0, ck | 0, null),
    LoadLocationHandle: (ht, pk, ck) => htLoad(ht, pk | 0, ck | 0, null),
    LoadEffectHandle: (ht, pk, ck) => htLoad(ht, pk | 0, ck | 0, null),
    LoadDialogHandle: (ht, pk, ck) => htLoad(ht, pk | 0, ck | 0, null),
    LoadButtonHandle: (ht, pk, ck) => htLoad(ht, pk | 0, ck | 0, null),
    LoadSoundHandle: (ht, pk, ck) => htLoad(ht, pk | 0, ck | 0, null),
    LoadFrameHandle: (ht, pk, ck) => htLoad(ht, pk | 0, ck | 0, null),

    HaveSavedInteger: (ht, pk, ck) => htHave(ht, pk | 0, ck | 0),
    HaveSavedReal: (ht, pk, ck) => htHave(ht, pk | 0, ck | 0),
    HaveSavedBoolean: (ht, pk, ck) => htHave(ht, pk | 0, ck | 0),
    HaveSavedString: (ht, pk, ck) => htHave(ht, pk | 0, ck | 0),
    HaveSavedHandle: (ht, pk, ck) => htHave(ht, pk | 0, ck | 0),
    RemoveSavedInteger: (ht, pk, ck) => ht?.data?.get(pk | 0)?.delete(ck | 0),
    RemoveSavedReal: (ht, pk, ck) => ht?.data?.get(pk | 0)?.delete(ck | 0),
    RemoveSavedBoolean: (ht, pk, ck) => ht?.data?.get(pk | 0)?.delete(ck | 0),
    RemoveSavedString: (ht, pk, ck) => ht?.data?.get(pk | 0)?.delete(ck | 0),
    RemoveSavedHandle: (ht, pk, ck) => ht?.data?.get(pk | 0)?.delete(ck | 0),
    FlushChildHashtable: (ht, pk) => ht?.data?.delete(pk | 0),
    FlushParentHashtable: (ht) => ht?.data?.clear(),

    // ---- Triggers ----
    CreateTrigger: () => {
      const tr = allocHandle('trigger', { events: [], conditions: [], actions: [], enabled: true });
      if (triggers.length < 20000) triggers.push(tr);
      return tr;
    },
    DestroyTrigger: (tr) => { if (tr) tr.enabled = false; },
    EnableTrigger: (tr) => { if (tr) tr.enabled = true; },
    DisableTrigger: (tr) => { if (tr) tr.enabled = false; },
    IsTriggerEnabled: (tr) => Boolean(tr?.enabled),
    GetTriggeringTrigger: () => currentTrigger,
    Condition: (fn) => allocHandle('boolexpr', { fn, fnName: fn?.name || String(fn) }),
    Filter: (fn) => allocHandle('boolexpr', { fn, fnName: fn?.name || String(fn) }),
    DestroyBoolExpr: () => {},
    TriggerAddCondition: (tr, cond) => {
      if (tr && cond) tr.conditions.push(cond.fnName || String(cond));
      return allocHandle('triggercondition', { cond });
    },
    TriggerAddAction: (tr, fn) => {
      if (tr && fn) tr.actions.push(fn.name || String(fn));
      return allocHandle('triggeraction', { fn });
    },
    TriggerEvaluate: (tr) => {
      if (!tr || !tr.enabled) return false;
      const prev = currentTrigger;
      currentTrigger = tr;
      try {
        for (const c of tr.conditions) {
          const fn = runnerRef?.funcs?.[c];
          if (fn && !fn()) return false;
        }
        return true;
      } finally {
        currentTrigger = prev;
      }
    },
    TriggerExecute: (tr) => {
      if (!tr || !tr.enabled) return;
      const prev = currentTrigger;
      currentTrigger = tr;
      try {
        for (const a of tr.actions) {
          const fn = runnerRef?.funcs?.[a];
          if (fn) fn();
        }
      } finally {
        currentTrigger = prev;
      }
    },
    TriggerRegisterPlayerUnitEvent: (tr, p, ev, filter) => {
      if (tr) tr.events.push({ type: 'PlayerUnitEvent', player: p?.index, event: ev, filter: filter?.fnName });
    },
    TriggerRegisterAnyUnitEventBJ: (tr, ev) => {
      if (tr) tr.events.push({ type: 'AnyUnitEvent', event: ev });
    },
    TriggerRegisterPlayerChatEvent: (tr, p, msg, exact) => {
      if (tr) tr.events.push({ type: 'ChatEvent', player: p?.index, msg, exact });
    },
    TriggerRegisterTimerEvent: (tr, timeout, periodic) => {
      if (tr) tr.events.push({ type: 'TimerEvent', timeout, periodic });
    },
    TriggerRegisterEnterRegion: (tr, reg, filter) => {
      if (tr) tr.events.push({ type: 'EnterRegion', region: reg?._id });
    },
    TriggerRegisterLeaveRegion: (tr, reg, filter) => {
      if (tr) tr.events.push({ type: 'LeaveRegion', region: reg?._id });
    },
    TriggerRegisterDialogEvent: (tr, dlg) => {
      if (tr) tr.events.push({ type: 'DialogEvent', dialog: dlg?._id });
    },
    TriggerRegisterPlayerEvent: (tr, p, ev) => {
      if (tr) tr.events.push({ type: 'PlayerEvent', player: p?.index, event: ev });
    },
    TriggerRegisterUnitEvent: (tr, u, ev) => {
      if (tr) tr.events.push({ type: 'UnitEvent', unit: u?._id, event: ev });
    },
    TriggerRegisterUnitInRange: (tr, u, range) => {
      if (tr) tr.events.push({ type: 'UnitInRange', unit: u?._id, range });
    },
    BlzTriggerRegisterPlayerKeyEvent: (tr, p, key, meta, keyDown) => {
      if (tr) tr.events.push({ type: 'KeyEvent', player: p?.index, key, meta, keyDown });
    },
    BlzTriggerRegisterFrameEvent: (tr, frame, ev) => {
      if (tr) tr.events.push({ type: 'FrameEvent', frame: frame?._id, event: ev });
    },

    // ---- Timers ----
    CreateTimer: () => {
      const tm = allocHandle('timer', { timeout: 0, periodic: false, callback: null, callbackName: null, started: false });
      if (timers.length < 20000) timers.push(tm);
      return tm;
    },
    TimerStart: (tm, timeout, periodic, cb) => {
      if (!tm) return;
      tm.timeout = Number(timeout) || 0;
      tm.periodic = Boolean(periodic);
      tm.callback = typeof cb === 'function' ? cb : null;
      tm.callbackName = typeof cb === 'function' ? cb.name : null;
      tm.started = true;
    },
    PauseTimer: (tm) => { if (tm) tm.started = false; },
    DestroyTimer: (tm) => { if (tm) tm.started = false; },
    GetExpiredTimer: () => currentTimer,
    TimerGetElapsed: (tm) => tm?.timeout || 0,
    TimerGetRemaining: () => 0,
    TimerGetTimeout: (tm) => tm?.timeout || 0,

    // ---- Regions, Rects & Locations ----
    Rect: (minX, minY, maxX, maxY) => {
      const r = allocHandle('rect', { minX: +minX, minY: +minY, maxX: +maxX, maxY: +maxY });
      rects.push(r);
      return r;
    },
    GetWorldBounds: () => worldBounds,
    GetPlayableMapRect: () => playableArea,
    GetRectMinX: (r) => r?.minX ?? 0,
    GetRectMaxX: (r) => r?.maxX ?? 0,
    GetRectMinY: (r) => r?.minY ?? 0,
    GetRectMaxY: (r) => r?.maxY ?? 0,
    GetRectCenterX: (r) => r ? (r.minX + r.maxX) / 2 : 0,
    GetRectCenterY: (r) => r ? (r.minY + r.maxY) / 2 : 0,
    CreateRegion: () => allocHandle('region', { rects: [] }),
    RegionAddRect: (reg, r) => { if (reg && r) reg.rects.push(r); },
    Location: (x, y) => allocHandle('location', { x: +x, y: +y }),
    GetLocationX: (loc) => loc?.x ?? 0,
    GetLocationY: (loc) => loc?.y ?? 0,
    GetLocationZ: () => 0,
    MoveLocation: (loc, x, y) => { if (loc) { loc.x = +x; loc.y = +y; } },
    RemoveLocation: () => {},
    GetCameraMargin: () => 0,

    // ---- Players & Forces ----
    Player: (i) => players[i | 0] || players[0],
    GetPlayerId: (p) => p?.index ?? 0,
    GetPlayerName: (p) => p?.name ?? 'Player',
    SetPlayerName: (p, n) => { if (p) p.name = String(n); },
    GetPlayerSlotState: (p) => p?.slotState ?? 0,
    GetPlayerController: (p) => p?.controller ?? 1,
    GetLocalPlayer: () => players[0],
    GetPlayerState: (p, st) => st === 1 ? (p?.gold ?? 0) : (p?.lumber ?? 0),
    SetPlayerState: (p, st, v) => { if (p) { if (st === 1) p.gold = v; else p.lumber = v; } },
    CreateForce: () => allocHandle('force', { members: new Set() }),
    ForceAddPlayer: (f, p) => { if (f && p) f.members.add(p); },
    ForceRemovePlayer: (f, p) => { if (f && p) f.members.delete(p); },
    IsPlayerInForce: (p, f) => Boolean(f?.members?.has(p)),
    ForForce: (f, cb) => {
      if (!f || !cb) return;
      for (const p of f.members) {
        currentEnumPlayer = p;
        cb();
      }
    },
    GetEnumPlayer: () => currentEnumPlayer,

    // ---- Units & Items ----
    CreateUnit: (p, unitId, x, y, face) => {
      const code = intToFourCC(unitId);
      const u = allocHandle('unit', {
        owner: p?.index ?? 0,
        typeId: unitId | 0,
        code,
        name: code ? (objNames.get(code) || code) : String(unitId),
        x: +x, y: +y, face: +face,
        userData: 0,
        abilities: new Map(),
        items: [],
        alive: true
      });
      units.push(u);
      extGlobals.set('bj_lastCreatedUnit', u);
      return u;
    },
    CreateUnitAtLoc: (p, unitId, loc, face) => natives.CreateUnit(p, unitId, loc?.x ?? 0, loc?.y ?? 0, face),
    GetUnitTypeId: (u) => u?.typeId ?? 0,
    GetUnitX: (u) => u?.x ?? 0,
    GetUnitY: (u) => u?.y ?? 0,
    GetUnitFacing: (u) => u?.face ?? 0,
    GetUnitName: (u) => u?.name ?? '',
    GetOwningPlayer: (u) => players[u?.owner ?? 0],
    SetUnitUserData: (u, v) => { if (u) u.userData = v | 0; },
    GetUnitUserData: (u) => u?.userData ?? 0,
    UnitAddAbility: (u, abilId) => { if (u) u.abilities.set(abilId | 0, 1); return true; },
    UnitRemoveAbility: (u, abilId) => { if (u) u.abilities.delete(abilId | 0); return true; },
    SetUnitAbilityLevel: (u, abilId, lvl) => { if (u) u.abilities.set(abilId | 0, lvl | 0); return lvl | 0; },
    GetUnitAbilityLevel: (u, abilId) => u?.abilities?.get(abilId | 0) ?? 0,
    GetUnitState: (u, st) => 100,
    SetUnitState: () => {},
    RemoveUnit: (u) => { if (u) u.alive = false; },
    KillUnit: (u) => { if (u) u.alive = false; },
    CreateItem: (itemId, x, y) => {
      const code = intToFourCC(itemId);
      const it = allocHandle('item', {
        typeId: itemId | 0,
        code,
        name: code ? (objNames.get(code) || code) : String(itemId),
        x: +x, y: +y
      });
      items.push(it);
      extGlobals.set('bj_lastCreatedItem', it);
      return it;
    },
    GetItemTypeId: (it) => it?.typeId ?? 0,
    GetItemName: (it) => it?.name ?? '',

    // ---- Groups ----
    CreateGroup: () => allocHandle('group', { members: new Set() }),
    DestroyGroup: (g) => { if (g) g.members.clear(); },
    GroupClear: (g) => { if (g) g.members.clear(); },
    GroupAddUnit: (g, u) => { if (g && u) g.members.add(u); },
    GroupRemoveUnit: (g, u) => { if (g && u) g.members.delete(u); },
    IsUnitInGroup: (u, g) => Boolean(g?.members?.has(u)),
    FirstOfGroup: (g) => g ? (g.members.values().next().value || null) : null,
    ForGroup: (g, cb) => {
      if (!g || !cb) return;
      for (const u of [...g.members]) {
        currentEnumUnit = u;
        cb();
      }
    },
    GetEnumUnit: () => currentEnumUnit,

    // ---- Object Strings & Tooltips (REAL MAP DATA) ----
    BlzGetAbilityExtendedTooltip: (abilId, lvl) => {
      const code = intToFourCC(abilId);
      if (!code) return '';
      const arr = tips.get(code);
      return (arr && arr[lvl | 0] !== undefined) ? arr[lvl | 0] : '';
    },
    BlzGetAbilityTooltip: (abilId, lvl) => {
      const code = intToFourCC(abilId);
      return code ? (objNames.get(code) || '') : '';
    },
    GetObjectName: (objId) => {
      const code = intToFourCC(objId);
      return code ? (objNames.get(code) || code) : '';
    },
    GetAbilityName: (abilId) => natives.GetObjectName(abilId),
    GetLocalizedString: (s) => String(s ?? ''),

    // ---- Strings, Conversions, Math, Bitwise ----
    I2S: (i) => String(i | 0),
    S2I: (s) => parseInt(String(s ?? ''), 10) || 0,
    I2R: (i) => Number(i) || 0,
    R2I: (r) => Math.trunc(Number(r) || 0) | 0,
    R2S: (r) => (Number(r) || 0).toFixed(3),
    R2SW: (r, w, p) => (Number(r) || 0).toFixed(p | 0),
    S2R: (s) => parseFloat(String(s ?? '')) || 0,
    SubString: (s, start, end) => String(s ?? '').slice(start | 0, end | 0),
    StringLength: (s) => String(s ?? '').length,
    StringCase: (s, upper) => upper ? String(s ?? '').toUpperCase() : String(s ?? '').toLowerCase(),
    ModuloInteger: (a, b) => b ? ((a % b) + Math.abs(b)) % Math.abs(b) : 0,
    ModuloReal: (a, b) => b ? a % b : 0,
    SquareRoot: (x) => Math.sqrt(Math.max(0, Number(x) || 0)),
    Pow: (x, y) => Math.pow(Number(x) || 0, Number(y) || 0),
    Sin: (x) => Math.sin(Number(x) || 0),
    Cos: (x) => Math.cos(Number(x) || 0),
    Tan: (x) => Math.tan(Number(x) || 0),
    Asin: (x) => Math.asin(Number(x) || 0),
    Acos: (x) => Math.acos(Number(x) || 0),
    Atan: (x) => Math.atan(Number(x) || 0),
    Atan2: (y, x) => Math.atan2(Number(y) || 0, Number(x) || 0),
    Deg2Rad: (d) => (Number(d) || 0) * Math.PI / 180,
    Rad2Deg: (r) => (Number(r) || 0) * 180 / Math.PI,
    IMinBJ: (a, b) => Math.min(a | 0, b | 0),
    IMaxBJ: (a, b) => Math.max(a | 0, b | 0),
    RMinBJ: (a, b) => Math.min(+a, +b),
    RMaxBJ: (a, b) => Math.max(+a, +b),
    IAbsBJ: (a) => Math.abs(a | 0),
    RAbsBJ: (a) => Math.abs(+a),
    GetRandomInt: (lo, hi) => lo + Math.floor(rand() * (hi - lo + 1)),
    GetRandomReal: (lo, hi) => lo + rand() * (hi - lo),
    BlzBitAnd: (a, b) => (a & b) | 0,
    BlzBitOr: (a, b) => (a | b) | 0,
    BlzBitXor: (a, b) => (a ^ b) | 0,

    // ---- Common Handle Creators (Dialogs, Quests, Sounds, Frames, etc.) ----
    DialogCreate: () => allocHandle('dialog', { buttons: [], title: '' }),
    DialogSetMessage: (d, m) => { if (d) d.title = String(m); },
    DialogAddButton: (d, text, hotkey) => {
      const btn = allocHandle('button', { text: String(text), hotkey });
      if (d) d.buttons.push(btn);
      return btn;
    },
    CreateQuest: () => allocHandle('quest', { title: '', desc: '', items: [] }),
    QuestSetTitle: (q, t) => { if (q) q.title = String(t); },
    QuestSetDescription: (q, d) => { if (q) q.desc = String(d); },
    CreateSound: (f) => allocHandle('sound', { file: f }),
    CreateSoundFromLabel: (l) => allocHandle('sound', { label: l }),
    CreateMultiboard: () => allocHandle('multiboard', {}),
    CreateTimerDialog: (tm) => allocHandle('timerdialog', { timer: tm }),
    AddSpecialEffect: (m, x, y) => allocHandle('effect', { model: m, x, y }),
    AddSpecialEffectTarget: (m, w, att) => allocHandle('effect', { model: m, target: w?._id, attach: att }),
    BlzCreateFrame: (name, owner, prio, ctx) => allocHandle('frame', { name, owner: owner?._id, ctx }),
    BlzCreateFrameByType: (type, name, owner, inh, ctx) => allocHandle('frame', { type, name, owner: owner?._id, ctx }),
    BlzGetFrameByName: (name, ctx) => allocHandle('frame', { name, ctx }),
    BlzGetOriginFrame: (t, idx) => allocHandle('frame', { originType: t, idx }),
  };
  if (options.extend) {
    Object.assign(natives, options.extend({ natives, allocHandle, players, units, extGlobals, objNames, getRunner: () => runnerRef }));
  }

  function makeTrackedArray(name, jassType, defaultVal, trackGlobal = true) {
    const store = new Map();
    if (trackGlobal) {
      globalArrays.set(name, { type: jassType, defaultVal, store });
    }
    return new Proxy({}, {
      get(_, prop) {
        if (prop === '__store') return store;
        const idx = typeof prop === 'string' ? Number(prop) : NaN;
        if (!Number.isNaN(idx)) {
          return store.has(idx) ? store.get(idx) : defaultVal;
        }
        return undefined;
      },
      set(_, prop, value) {
        const idx = typeof prop === 'string' ? Number(prop) : NaN;
        if (!Number.isNaN(idx)) {
          store.set(idx, value);
        }
        return true;
      }
    });
  }

  const rt = {
    _arr: (name, type, defVal) => makeTrackedArray(name, type, defVal, true),
    _localArr: (defVal) => makeTrackedArray(null, null, defVal, false),
    _fn: (name) => {
      const impl = natives[name] || ((...args) => {
        missingNatives.set(name, (missingNatives.get(name) || 0) + 1);
        return 0;
      });
      if (!options.onNativeCall) return impl;
      return (...args) => {
        const result = impl(...args);
        options.onNativeCall(name, args, result);
        return result;
      };
    },
    _g: (name) => {
      if (extGlobals.has(name)) return extGlobals.get(name);
      missingGlobals.set(name, (missingGlobals.get(name) || 0) + 1);
      // Return a deterministic unique int for unknown WC3 enum constants
      const val = wc3StringHash(name);
      extGlobals.set(name, val);
      return val;
    },
    _setG: (name, val) => {
      extGlobals.set(name, val);
    },
    attachRunner: (r) => { runnerRef = r; },
    getState: () => ({
      objNames, hashtables, globalArrays, triggers, timers, units, items, rects,
      hashToString, missingNatives, missingGlobals, execLog, errors, handles
    })
  };

  return rt;
}

function serializeValue(val, objNames, hashToString) {
  if (val === null || val === undefined) return null;
  if (typeof val === 'boolean' || typeof val === 'string') return val;
  if (typeof val === 'number') {
    const code = intToFourCC(val);
    if (code && objNames.has(code)) {
      return { raw: val, code, name: objNames.get(code) };
    }
    return val;
  }
  if (typeof val === 'object' && '_id' in val) {
    if (val._kind === 'unit' || val._kind === 'item') {
      return { _kind: val._kind, _id: val._id, code: val.code, name: val.name, x: val.x, y: val.y };
    }
    if (val._kind === 'rect') {
      return { _kind: 'rect', _id: val._id, minX: val.minX, minY: val.minY, maxX: val.maxX, maxY: val.maxY };
    }
    if (val._kind === 'trigger') {
      return { _kind: 'trigger', _id: val._id, conditions: val.conditions, actions: val.actions };
    }
    return { _kind: val._kind, _id: val._id };
  }
  return String(val);
}

async function main() {
  const t0 = Date.now();

  // 1. Transpile if needed
  if (!fs.existsSync(TRANSPILED_FILE) || process.argv.includes('--retranspile')) {
    const src = fs.readFileSync(path.join(MAP_DIR, 'war3map.j'), 'utf8');
    const res = transpileJass(src);
    fs.writeFileSync(TRANSPILED_FILE, res.code, 'utf8');
    console.log(`Transpiled in ${Date.now() - t0}ms`);
  }

  // 2. Load transpiled module & run main()
  const mod = await import(pathToFileURL(TRANSPILED_FILE).href);
  const rt = createWC3Runtime();
  const runner = mod.createMapRunner(rt);
  rt.attachRunner(runner);

  console.log('Running main()...');
  try {
    runner.funcs.main();
    console.log('main() completed!');
  } catch (e) {
    console.error('main() threw:', e.message);
  }

  // 3. Optionally fire one-shot startup timers (<= 5s, non-periodic) to capture delayed init data
  const st = rt.getState();
  const startupTimers = st.timers.filter(tm => tm.started && !tm.periodic && tm.timeout <= 5 && tm.callback);
  console.log(`Firing ${startupTimers.length} one-shot startup timers (<= 5s)...`);
  for (const tm of startupTimers) {
    try {
      runner.resetOps();
      tm.callback();
    } catch (e) {
      st.errors.push({ fn: `timer:${tm.callbackName}`, error: e.message });
    }
  }

  // 4. Collect & dump results
  fs.mkdirSync(OUT_DIR, { recursive: true });
  const globalsSnapshot = runner.getGlobals();

  // Map hashtable handle -> global var name
  const htVarNames = new Map();
  for (const [gName, gVal] of Object.entries(globalsSnapshot)) {
    if (gVal && typeof gVal === 'object' && gVal._kind === 'hashtable') {
      htVarNames.set(gVal._id, gName);
    }
  }

  // Dump hashtables
  const htDump = {};
  let totalHtEntries = 0;
  for (const ht of st.hashtables) {
    if (ht.data.size === 0) continue;
    const varName = htVarNames.get(ht._id) || `hashtable_${ht._id}`;
    const parents = {};
    let entryCount = 0;
    for (const [pk, childMap] of ht.data.entries()) {
      const pkCode = intToFourCC(pk);
      const pkStr = st.hashToString.get(pk);
      const pkLabel = pkCode && st.objNames.has(pkCode)
        ? `${pkCode} (${st.objNames.get(pkCode)})`
        : pkStr
          ? `hash("${pkStr}") [${pk}]`
          : String(pk);
      const children = {};
      for (const [ck, { type, val }] of childMap.entries()) {
        const ckStr = st.hashToString.get(ck);
        const ckLabel = ckStr ? `hash("${ckStr}") [${ck}]` : String(ck);
        children[ckLabel] = serializeValue(val, st.objNames, st.hashToString);
        entryCount++;
      }
      parents[pkLabel] = children;
    }
    totalHtEntries += entryCount;
    htDump[varName] = { handleId: ht._id, parentCount: ht.data.size, entryCount, data: parents };
  }
  fs.writeFileSync(path.join(OUT_DIR, 'hashtables.json'), JSON.stringify(htDump, null, 2), 'utf8');

  // Dump populated global arrays
  const arrDump = {};
  let populatedArrayCount = 0;
  let totalArrayEntries = 0;
  for (const [name, info] of st.globalArrays.entries()) {
    if (info.store.size === 0) continue;
    populatedArrayCount++;
    totalArrayEntries += info.store.size;
    const entries = {};
    for (const [k, v] of info.store.entries()) {
      entries[k] = serializeValue(v, st.objNames, st.hashToString);
    }
    arrDump[name] = { type: info.type, count: info.store.size, entries };
  }
  fs.writeFileSync(path.join(OUT_DIR, 'global-arrays.json'), JSON.stringify(arrDump, null, 2), 'utf8');

  // Dump triggers, timers, units (only non-empty triggers to keep file clean)
  const activeTriggers = st.triggers
    .filter(tr => tr.events.length > 0 || tr.conditions.length > 0 || tr.actions.length > 0)
    .map(tr => ({
      id: tr._id,
      enabled: tr.enabled,
      events: tr.events.slice(0, 50),
      eventCount: tr.events.length,
      conditions: tr.conditions.slice(0, 20),
      actions: tr.actions.slice(0, 20)
    }));
  fs.writeFileSync(path.join(OUT_DIR, 'triggers.json'), JSON.stringify(activeTriggers, null, 2), 'utf8');

  fs.writeFileSync(path.join(OUT_DIR, 'timers.json'), JSON.stringify(
    st.timers.filter(t => t.started).map(t => ({ id: t._id, timeout: t.timeout, periodic: t.periodic, callback: t.callbackName })),
    null, 2
  ), 'utf8');

  fs.writeFileSync(path.join(OUT_DIR, 'units.json'), JSON.stringify(
    st.units.map(u => ({ id: u._id, owner: u.owner, code: u.code, name: u.name, x: u.x, y: u.y, face: u.face })),
    null, 2
  ), 'utf8');

  // Dump summary report
  const topMissingNatives = [...st.missingNatives.entries()].sort((a, b) => b[1] - a[1]).slice(0, 30);
  const summary = {
    elapsedMs: Date.now() - t0,
    executeFuncTotal: st.execLog.length,
    executeFuncOk: st.execLog.filter(x => x.status === 'ok').length,
    executeFuncErrors: st.execLog.filter(x => x.status === 'error').length,
    totalErrors: st.errors.length,
    sampleErrors: st.errors.slice(0, 20),
    hashtablesPopulated: Object.keys(htDump).length,
    hashtableSummary: Object.fromEntries(Object.entries(htDump).map(([k, v]) => [k, { parents: v.parentCount, entries: v.entryCount }])),
    totalHashtableEntries: totalHtEntries,
    populatedGlobalArrays: populatedArrayCount,
    totalArrayEntries,
    topGlobalArrays: Object.entries(arrDump)
      .sort((a, b) => b[1].count - a[1].count)
      .slice(0, 25)
      .map(([k, v]) => ({ name: k, type: v.type, count: v.count })),
    triggersRegistered: st.triggers.length,
    timersStarted: st.timers.filter(t => t.started).length,
    unitsSpawned: st.units.length,
    itemsSpawned: st.items.length,
    rectsCreated: st.rects.length,
    topMissingNatives: Object.fromEntries(topMissingNatives)
  };
  fs.writeFileSync(path.join(OUT_DIR, 'summary.json'), JSON.stringify(summary, null, 2), 'utf8');

  console.log('\n=== SANDBOX SUMMARY ===');
  console.log(JSON.stringify(summary, null, 2));
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) await main();

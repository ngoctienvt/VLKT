/**
 * Đọc roster, tiên quyết, giá trị theo cấp của từng phái con từ JASS:
 *  - hàm khởi tạo phái (chứa `set DM2[lk]="PREFIX"`) -> 14 slot kỹ năng, hệ số, znr khởi tạo
 *  - hàm level-up đi liền sau (signature unit,player,integer,integer,boolean,integer)
 *  - bảng SKILL_RQ ('DoRM') -> CS, cấp yêu cầu, điểm kỹ năng, tiên quyết
 */
import { evalExpr, findCalls, splitArgs } from './jass-functions.mjs';
import { RUNTIME_GLOBALS, evalWithDigits, localsBefore } from './level-branch-evaluator.mjs';

const LEVELUP_SIG = /unit \w+,player \w+,integer \w+,integer \w+,boolean \w+,integer \w+/;

export function parseSkillRq(abilities) {
  const tip = abilities['DoRM']?.tip || '';
  return tip.split(',').map((e, idx) => {
    const m = e.trim().match(/^(\d+)-(\d+)-(\d+)-(\d+)-(\d+)$/);
    if (!m) return null;
    return {
      slot: idx + 1,
      requiredChuyenSinh: +m[1],
      baseLevel: +m[2],
      levelStep: +m[3],
      skillPointCost: +m[4],
      prereqSlot: +m[5]
    };
  }).filter(Boolean);
}

/** Tên biến local giữ cấp kỹ năng (vd DMp) trong hàm level-up. */
function levelVarName(body) {
  const m = body.match(/local integer (\w+)=LoadInteger\(la,z7w\(WG,lk\),A1\)/);
  return m ? m[1] : 'DMp';
}

/** Tách thân hàm level-up thành nhánh theo A1==N. */
function splitBranches(body) {
  const branches = {};
  const re = /(?:^|\n)(?:if|elseif) A1==(\d+) then\n/g;
  const hits = [...body.matchAll(re)];
  hits.forEach((h, i) => {
    const start = h.index + h[0].length;
    const end = i + 1 < hits.length ? hits[i + 1].index : body.length;
    branches[+h[1]] = body.slice(start, end);
  });
  return branches;
}

function evalPerLevel(expr, varName) {
  const out = [];
  for (let L = 1; L <= 10; L++) out.push(evalExpr(expr, { [varName]: L, mH: 1 }));
  return out;
}

/** Như evalPerLevel, nhưng biểu thức không tính thẳng được thì thử lại với các biến gán trước lệnh gọi `call`. */
function evalPerLevelIn(branch, call, expr, varName) {
  return evalPerLevel(expr, varName).map((v, i) => v
    ?? evalWithDigits(expr, localsBefore(branch, call, { ...RUNTIME_GLOBALS, [varName]: i + 1, mH: 1 })));
}

/** Trích mana/cooldown/znr/passive cho 1 nhánh level-up. */
function parseBranch(branch, varName) {
  const res = { mana: null, cooldown: null, znr: null, statCalls: [], rawLen: branch.length };
  const manaCall = findCalls(branch, 'BlzSetUnitAbilityManaCost')[0];
  if (manaCall) {
    let expr = manaCall[3];
    if (/^\w+$/.test(expr)) {
      const m = [...branch.matchAll(new RegExp(`set ${expr}=([^\\n]+)`, 'g'))].pop();
      if (m) expr = m[1];
    }
    res.mana = { expr, perLevel: evalPerLevel(expr, varName) };
  }
  const cdCall = findCalls(branch, 'BlzSetUnitAbilityCooldown')[0];
  if (cdCall) res.cooldown = { expr: cdCall[3], perLevel: evalPerLevelIn(branch, 'BlzSetUnitAbilityCooldown', cdCall[3], varName) };
  const znr = findCalls(branch, 'znr')[0];
  if (znr) {
    // znr(unit, sectIdx, abilityId, pU, py, DMO, DMn, A1)
    const args = znr.slice(3, 7);
    res.znr = args.map(a => ({ expr: a, perLevel: evalPerLevelIn(branch, 'znr', a, varName) }));
  }
  for (const fn of ['z8m', 'z8v', 'z8X', 'z8W', 'z8Y', 'z8w']) {
    for (const c of findCalls(branch, fn)) {
      res.statCalls.push({ fn, args: c.slice(1), perLevel: evalPerLevel(c[c.length - 1], varName) });
    }
  }
  const other = [...branch.matchAll(/call (\w+)\(([^\n]*)\)/g)].map(m => m[1]);
  res.otherCalls = [...new Set(other.filter(n => !['BlzSetUnitAbilityManaCost','BlzSetUnitAbilityCooldown','znr','UnitAddAbility','z8m','z8v','z8X','z8W'].includes(n)))];
  return res;
}

/** Trả về mảng sect: {prefix, initFn, levelFn, b2, slots:{N:{abilityId, coef, znr0, ...}}} */
export function parseSects(jass) {
  const { functions, order } = jass;
  const sects = [];
  for (let i = 0; i < order.length; i++) {
    const f = functions.get(order[i]);
    const m = f.body.match(/set DM2\[lk\]="(\w+)"/);
    if (!m) continue;
    const sect = { prefix: m[1], initFn: f.name, startLine: f.startLine, slots: {} };
    sect.b2 = +(f.body.match(/set B2\[lk\]=(\d+)/)?.[1] ?? 0);
    sect.displayName = f.body.match(/call Vfl\(lk-1,pk,"([^"]+)"\)/)?.[1] || '';
    sect.heroModel = f.body.match(/set DMV\[lk\]="([^"]+)"/)?.[1] || '';
    sect.bonusNotes = [...f.body.matchAll(/set (?:Ca|Cr)\[B2\[lk\]\]="([^"]+)"/g)].map(x => x[1]);
    // Ability chỉ có trong war3map.w3a (vd. C4B3, AisA) không có chú thích /*tên*/ trong readable.j.
    for (const x of f.body.matchAll(/SaveInteger\(la,z7w\(DMd,lk\),(\d+),'(\w{4})'(?:\/\*([^*]*)\*\/)?\)/g)) {
      sect.slots[+x[1]] = { slot: +x[1], abilityId: x[2], abilityName: x[3] ?? '' };
    }
    for (const x of f.body.matchAll(/SaveReal\(la,z7w\(DMm,lk\),(\d+),([\d.]+)\*1\.\)/g)) {
      if (sect.slots[+x[1]]) sect.slots[+x[1]].coef = parseFloat(x[2]);
    }
    for (const x of f.body.matchAll(/call znr\(lA,lk-1,LoadInteger\(la,z7w\(DMd,lk\),\d+\),([^\n]*),(\d+)\)\n/g)) {
      const args = splitArgs(x[1] + '');
      const slot = +x[2];
      if (sect.slots[slot]) sect.slots[slot].znr0 = args.slice(0, 4).map(a => evalExpr(a));
    }
    sect.zoN = {};
    for (const c of findCalls(f.body, 'zoN')) sect.zoN[+c[1]] = c.slice(2).map(a => evalExpr(a));
    // hàm level-up kế tiếp
    for (let j = i + 1; j < Math.min(order.length, i + 4); j++) {
      const g = functions.get(order[j]);
      if (LEVELUP_SIG.test(g.params) && /A1==1 then/.test(g.body)) {
        sect.levelFn = g.name;
        const v = levelVarName(g.body);
        const br = splitBranches(g.body);
        for (const [slot, text] of Object.entries(br)) {
          if (sect.slots[slot]) sect.slots[slot].levelUp = parseBranch(text, v);
        }
        break;
      }
    }
    sects.push(sect);
  }
  return sects;
}

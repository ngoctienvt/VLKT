/**
 * JASS-to-JS Transpiler for VLKT war3map.j Sandbox Execution
 *
 * Converts war3map.j (147k+ lines) into a single executable JS module function
 * `createMapRunner(rt)` where:
 *  - All JASS globals are fast local `let` variables (arrays use rt._arr(defaultVal))
 *  - All JASS functions are real JS functions registered in `funcs`
 *  - All external WC3 natives / BJ functions route through `rt._fn("Name")`
 *  - All external WC3 constants / BJ globals route through `rt._g("Name")`
 *  - Every loop has an op-limit guard to prevent infinite hangs
 */
import fs from 'fs';

const JS_RESERVED = new Set([
  'break','case','catch','class','const','continue','debugger','default',
  'delete','do','else','export','extends','finally','for','function','if',
  'import','in','instanceof','new','return','super','switch','this','throw',
  'try','typeof','var','void','while','with','yield','let','static','enum',
  'await','implements','interface','package','private','protected','public',
  'arguments','eval','Object','Array','String','Number','Boolean','Map','Set',
  'Math','Date','Error','Proxy','Symbol','Promise','Function','JSON','console'
]);

const JASS_KEYWORDS = new Set([
  'and','or','not','null','true','false','function','returns','takes','nothing',
  'local','set','call','if','then','elseif','else','endif','loop','exitwhen',
  'endloop','return','globals','endglobals','constant','array','type','extends',
  'native','debug'
]);

export function mangle(name) {
  if (JS_RESERVED.has(name) || name.startsWith('_j_') || name.startsWith('__')) {
    return '_j_' + name;
  }
  return name;
}

function defaultValForType(jassType) {
  switch (jassType) {
    case 'integer':
    case 'real':
      return '0';
    case 'boolean':
      return 'false';
    case 'string':
      return '""';
    default:
      return 'null';
  }
}

/**
 * Tokenize a JASS expression string into tokens.
 * Handles strings, hex ($XXXX / 0xXXXX), fourcc ('ABCD'), numbers, identifiers, operators.
 */
function tokenizeExpr(expr) {
  const tokens = [];
  let i = 0;
  const n = expr.length;
  while (i < n) {
    const c = expr[i];
    if (c === ' ' || c === '\t' || c === '\r' || c === '\n') {
      i++;
      continue;
    }
    // Line comment
    if (c === '/' && expr[i + 1] === '/') break;

    // String literal
    if (c === '"') {
      let s = '"';
      i++;
      while (i < n) {
        const ch = expr[i];
        if (ch === '\\' && i + 1 < n) {
          const nxt = expr[i + 1];
          // Valid JS escapes vs raw backslash
          if ('nrt"\\'.includes(nxt)) {
            s += '\\' + nxt;
          } else {
            s += '\\\\' + nxt;
          }
          i += 2;
        } else if (ch === '"') {
          s += '"';
          i++;
          break;
        } else if (ch === '\n') {
          s += '\\n';
          i++;
        } else if (ch === '\r') {
          i++;
        } else {
          s += ch;
          i++;
        }
      }
      tokens.push({ type: 'str', val: s });
      continue;
    }

    // FourCC 'ABCD'
    if (c === "'") {
      let raw = '';
      i++;
      while (i < n && expr[i] !== "'") {
        raw += expr[i++];
      }
      if (i < n) i++; // closing '
      let val = 0;
      for (let k = 0; k < raw.length; k++) {
        val = (val << 8) | raw.charCodeAt(k);
      }
      tokens.push({ type: 'num', val: String(val | 0) });
      continue;
    }

    // Hex literal $XXXX
    if (c === '$' && i + 1 < n && /[0-9a-fA-F]/.test(expr[i + 1])) {
      i++;
      let hex = '';
      while (i < n && /[0-9a-fA-F]/.test(expr[i])) hex += expr[i++];
      const num = parseInt(hex, 16) | 0;
      tokens.push({ type: 'num', val: String(num) });
      continue;
    }

    // Hex literal 0xXXXX
    if (c === '0' && (expr[i + 1] === 'x' || expr[i + 1] === 'X')) {
      i += 2;
      let hex = '';
      while (i < n && /[0-9a-fA-F]/.test(expr[i])) hex += expr[i++];
      const num = parseInt(hex, 16) | 0;
      tokens.push({ type: 'num', val: String(num) });
      continue;
    }

    // Number literal (including .5 and 5.)
    if ((c >= '0' && c <= '9') || (c === '.' && i + 1 < n && expr[i + 1] >= '0' && expr[i + 1] <= '9')) {
      let num = '';
      let hasDot = false;
      while (i < n && ((expr[i] >= '0' && expr[i] <= '9') || (expr[i] === '.' && !hasDot))) {
        if (expr[i] === '.') hasDot = true;
        num += expr[i++];
      }
      if (num.endsWith('.')) num += '0';
      if (num.startsWith('.')) num = '0' + num;
      tokens.push({ type: 'num', val: num });
      continue;
    }

    // Identifier
    if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c === '_') {
      let id = '';
      while (i < n && /[a-zA-Z0-9_]/.test(expr[i])) id += expr[i++];
      tokens.push({ type: 'id', val: id });
      continue;
    }

    // Two-char operators
    const two = expr.slice(i, i + 2);
    if (two === '==' || two === '!=' || two === '<=' || two === '>=') {
      tokens.push({ type: 'op', val: two });
      i += 2;
      continue;
    }

    // Single-char operator / punctuation
    tokens.push({ type: 'op', val: c });
    i++;
  }
  return tokens;
}

/**
 * Strip // comments outside strings from a single line.
 */
function stripLineComment(line) {
  let inStr = false;
  for (let i = 0; i < line.length; i++) {
    const c = line[i];
    if (inStr) {
      if (c === '\\') { i++; continue; }
      if (c === '"') inStr = false;
    } else {
      if (c === '"') inStr = true;
      else if (c === '/' && line[i + 1] === '/') return line.slice(0, i);
    }
  }
  return line;
}

/**
 * Convert a JASS expression into JS using known globals, map functions, and current locals.
 */
function transpileExpr(expr, knownGlobals, knownFuncs, currentLocals) {
  const toks = tokenizeExpr(expr);
  const out = [];
  for (let i = 0; i < toks.length; i++) {
    const t = toks[i];
    if (t.type === 'str' || t.type === 'num' || t.type === 'op') {
      out.push(t.val);
      continue;
    }
    // Identifier
    const id = t.val;
    if (id === 'and') { out.push('&&'); continue; }
    if (id === 'or') { out.push('||'); continue; }
    if (id === 'not') { out.push('!'); continue; }
    if (id === 'null' || id === 'true' || id === 'false') { out.push(id); continue; }

    // `function foo` reference in expression
    if (id === 'function' && i + 1 < toks.length && toks[i + 1].type === 'id') {
      const fnName = toks[++i].val;
      if (knownFuncs.has(fnName)) {
        out.push(mangle(fnName));
      } else {
        out.push(`__rt._fn(${JSON.stringify(fnName)})`);
      }
      continue;
    }

    const nextIsCall = (i + 1 < toks.length && toks[i + 1].type === 'op' && toks[i + 1].val === '(');

    if (currentLocals.has(id)) {
      out.push(mangle(id));
    } else if (nextIsCall) {
      if (knownFuncs.has(id)) {
        out.push(mangle(id));
      } else {
        out.push(`__rt._fn(${JSON.stringify(id)})`);
      }
    } else if (knownGlobals.has(id)) {
      out.push(mangle(id));
    } else if (knownFuncs.has(id)) {
      out.push(mangle(id));
    } else {
      // External WC3 constant or Blizzard.j global
      out.push(`__rt._g(${JSON.stringify(id)})`);
    }
  }
  return out.join(' ');
}

export function transpileJass(jassSource) {
  const rawLines = jassSource.split(/\r?\n/);

  // Pass 0: merge multiline string literals if any
  const lines = [];
  let accum = null;
  for (let i = 0; i < rawLines.length; i++) {
    const line = rawLines[i];
    if (accum !== null) {
      accum += '\\n' + line;
      // check if closed
      let inS = true;
      for (let j = 0; j < line.length; j++) {
        if (line[j] === '\\') { j++; continue; }
        if (line[j] === '"') { inS = !inS; }
      }
      if (!inS) {
        lines.push(accum);
        accum = null;
      }
      continue;
    }
    const clean = stripLineComment(line);
    let inS = false;
    for (let j = 0; j < clean.length; j++) {
      if (clean[j] === '\\') { j++; continue; }
      if (clean[j] === '"') inS = !inS;
    }
    if (inS) {
      accum = clean;
    } else {
      lines.push(clean);
    }
  }
  if (accum !== null) lines.push(accum + '"');

  // Pass 1: collect all global names/meta and all function names
  const knownGlobals = new Map(); // name -> { type, isArray, isConst }
  const knownFuncs = new Set();

  let inGlobals = false;
  for (const raw of lines) {
    const t = raw.trim();
    if (!t) continue;
    if (t === 'globals') { inGlobals = true; continue; }
    if (t === 'endglobals') { inGlobals = false; continue; }
    if (inGlobals) {
      const m = t.match(/^(?:(constant)\s+)?(\w+)\s+(array\s+)?(\w+)(?:\s*=\s*(.*))?$/);
      if (m) {
        knownGlobals.set(m[4], {
          type: m[2],
          isArray: Boolean(m[3]),
          isConst: Boolean(m[1]),
          initExpr: m[5] || null
        });
      }
      continue;
    }
    const fm = t.match(/^(?:constant\s+)?function\s+(\w+)\s+takes\s+(.*?)\s+returns\s+(\w+)/);
    if (fm) {
      knownFuncs.add(fm[1]);
    }
  }

  // Pass 2: emit JS
  const out = [];
  out.push('export function createMapRunner(__rt) {');
  out.push('  let __ops = 0;');
  out.push('  const __MAX_OPS = 500000;');
  out.push('  const __resetOps = () => { __ops = 0; };');

  // Emit globals
  const emptyLocals = new Set();
  for (const [name, info] of knownGlobals) {
    const jsName = mangle(name);
    if (info.isArray) {
      out.push(`  let ${jsName} = __rt._arr(${JSON.stringify(name)}, ${JSON.stringify(info.type)}, ${defaultValForType(info.type)});`);
    } else if (info.initExpr !== null) {
      const jsInit = transpileExpr(info.initExpr, knownGlobals, knownFuncs, emptyLocals);
      out.push(`  let ${jsName} = ${jsInit};`);
    } else {
      out.push(`  let ${jsName} = ${defaultValForType(info.type)};`);
    }
  }

  // Emit functions
  inGlobals = false;
  let inFunc = false;
  let currentLocals = new Set();

  for (let li = 0; li < lines.length; li++) {
    const t = lines[li].trim();
    if (!t) continue;
    if (t === 'globals') { inGlobals = true; continue; }
    if (t === 'endglobals') { inGlobals = false; continue; }
    if (inGlobals) continue;

    if (!inFunc) {
      const fm = t.match(/^(?:constant\s+)?function\s+(\w+)\s+takes\s+(.*?)\s+returns\s+(\w+)/);
      if (fm) {
        inFunc = true;
        currentLocals = new Set();
        const fnName = fm[1];
        const paramsStr = fm[2].trim();
        const jsParams = [];
        if (paramsStr !== 'nothing') {
          for (const p of paramsStr.split(',')) {
            const parts = p.trim().split(/\s+/);
            const pName = parts[parts.length - 1];
            currentLocals.add(pName);
            jsParams.push(mangle(pName));
          }
        }
        out.push(`  function ${mangle(fnName)}(${jsParams.join(', ')}) {`);
      }
      continue;
    }

    if (t === 'endfunction') {
      out.push('  }');
      inFunc = false;
      currentLocals = new Set();
      continue;
    }

    // Statements inside function
    if (t.startsWith('local ')) {
      const lm = t.match(/^local\s+(\w+)\s+(array\s+)?(\w+)(?:\s*=\s*(.*))?$/);
      if (lm) {
        const [, lType, isArr, lName, lInit] = lm;
        currentLocals.add(lName);
        const jsName = mangle(lName);
        if (isArr) {
          out.push(`    let ${jsName} = __rt._localArr(${defaultValForType(lType)});`);
        } else if (lInit !== undefined) {
          out.push(`    let ${jsName} = ${transpileExpr(lInit, knownGlobals, knownFuncs, currentLocals)};`);
        } else {
          out.push(`    let ${jsName} = ${defaultValForType(lType)};`);
        }
      }
      continue;
    }

    if (t.startsWith('set ')) {
      const body = t.slice(4).trim();
      // Find top-level '=' (not ==, !=, <=, >=, not inside brackets/parens/strings)
      let eqIdx = -1;
      let depth = 0, inS = false;
      for (let i = 0; i < body.length; i++) {
        const ch = body[i];
        if (inS) {
          if (ch === '\\') { i++; continue; }
          if (ch === '"') inS = false;
          continue;
        }
        if (ch === '"') { inS = true; continue; }
        if (ch === '[' || ch === '(') { depth++; continue; }
        if (ch === ']' || ch === ')') { depth--; continue; }
        if (depth === 0 && ch === '=' && body[i - 1] !== '!' && body[i - 1] !== '<' && body[i - 1] !== '>' && body[i - 1] !== '=' && body[i + 1] !== '=') {
          eqIdx = i;
          break;
        }
      }
      if (eqIdx !== -1) {
        const lhs = body.slice(0, eqIdx).trim();
        const rhs = body.slice(eqIdx + 1).trim();
        // Check if lhs is an external BJ global (e.g. set bj_forLoopAIndex = 1)
        const lhsSimple = lhs.match(/^(\w+)$/);
        if (lhsSimple && !currentLocals.has(lhsSimple[1]) && !knownGlobals.has(lhsSimple[1])) {
          out.push(`    __rt._setG(${JSON.stringify(lhsSimple[1])}, ${transpileExpr(rhs, knownGlobals, knownFuncs, currentLocals)});`);
        } else {
          out.push(`    ${transpileExpr(lhs, knownGlobals, knownFuncs, currentLocals)} = ${transpileExpr(rhs, knownGlobals, knownFuncs, currentLocals)};`);
        }
      }
      continue;
    }

    if (t.startsWith('call ')) {
      const body = t.slice(5).trim();
      out.push(`    ${transpileExpr(body, knownGlobals, knownFuncs, currentLocals)};`);
      continue;
    }

    if (t.startsWith('if ')) {
      const cond = t.replace(/^if\s+/, '').replace(/\s+then$/, '').trim();
      out.push(`    if (${transpileExpr(cond, knownGlobals, knownFuncs, currentLocals)}) {`);
      continue;
    }

    if (t.startsWith('elseif ')) {
      const cond = t.replace(/^elseif\s+/, '').replace(/\s+then$/, '').trim();
      out.push(`    } else if (${transpileExpr(cond, knownGlobals, knownFuncs, currentLocals)}) {`);
      continue;
    }

    if (t === 'else') {
      out.push('    } else {');
      continue;
    }

    if (t === 'endif') {
      out.push('    }');
      continue;
    }

    if (t === 'loop') {
      out.push('    while (true) { if (++__ops > __MAX_OPS) throw new Error("OP_LIMIT");');
      continue;
    }

    if (t.startsWith('exitwhen ')) {
      const cond = t.slice(9).trim();
      out.push(`      if (${transpileExpr(cond, knownGlobals, knownFuncs, currentLocals)}) break;`);
      continue;
    }

    if (t === 'endloop') {
      out.push('    }');
      continue;
    }

    if (t === 'return') {
      out.push('    return;');
      continue;
    }

    if (t.startsWith('return ')) {
      const expr = t.slice(7).trim();
      out.push(`    return ${transpileExpr(expr, knownGlobals, knownFuncs, currentLocals)};`);
      continue;
    }
  }

  // Export function registry and global snapshot getter
  out.push('  const __funcs = {');
  for (const fn of knownFuncs) {
    out.push(`    ${JSON.stringify(fn)}: ${mangle(fn)},`);
  }
  out.push('  };');

  out.push('  function __getGlobals() {');
  out.push('    return {');
  for (const [name] of knownGlobals) {
    out.push(`      ${JSON.stringify(name)}: ${mangle(name)},`);
  }
  out.push('    };');
  out.push('  }');

  out.push('  return { funcs: __funcs, getGlobals: __getGlobals, resetOps: __resetOps };');
  out.push('}');

  return {
    code: out.join('\n'),
    globalCount: knownGlobals.size,
    funcCount: knownFuncs.size,
    globalMeta: Object.fromEntries(knownGlobals)
  };
}

// CLI mode
if (process.argv[1] && process.argv[1].endsWith('jass-transpile.mjs')) {
  const srcPath = process.argv[2] || (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/_spike/map/war3map.j';
  const outPath = process.argv[3] || (process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '/data/_spike/war3map.transpiled.mjs';
  const t0 = Date.now();
  const src = fs.readFileSync(srcPath, 'utf8');
  const res = transpileJass(src);
  fs.writeFileSync(outPath, res.code, 'utf8');
  console.log(`Transpiled ${srcPath} -> ${outPath} in ${Date.now() - t0}ms (${res.globalCount} globals, ${res.funcCount} funcs, ${(res.code.length / 1024 / 1024).toFixed(2)} MB)`);
}

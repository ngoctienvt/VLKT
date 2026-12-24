/**
 * Tính giá trị theo cấp của một nhánh level-up JASS khi biểu thức đi qua biến trung gian
 * (`set A5=30+2*DMp`, chuỗi if/elseif theo cấp) hoặc cắt chữ số bằng S2I(SubString(I2S(x),a,b)).
 */
import { evalExpr } from './jass-functions.mjs';

/** Hằng toàn cục map gán lúc chạy (FZ=Fh*SDa, dF=2*VOb*SDa); khớp máu Oán Hồn đã port: 5*dF+4*FZ*L = 500000+40000L. */
export const RUNTIME_GLOBALS = { FZ: 10000, dF: 100000 };

const DIGITS = /S2I\(SubString\((I2S|R2S)\(((?:[^()]|\([^()]*\))*)\),(\d+),(\d+)\)\)/g;

/** Như evalExpr, thêm phép cắt chữ số của map (R2S luôn in 3 số lẻ). */
export function evalWithDigits(expr, vars) {
  const flat = String(expr).replace(DIGITS, (whole, fn, inner, from, to) => {
    const v = evalExpr(inner, vars);
    if (v == null) return whole;
    const text = fn === 'R2S' ? v.toFixed(3) : String(Math.trunc(v));
    return String(parseInt(text.slice(+from, +to), 10) || 0);
  });
  return evalExpr(flat, vars);
}

/** true/false cho so sánh số đơn giản; null khi điều kiện phụ thuộc trạng thái game. */
function evalCondition(cond, vars) {
  const m = cond.match(/^([^<>=!]+)(>=|<=|==|>|<)([^<>=!]+)$/);
  if (!m) return null;
  const a = evalExpr(m[1], vars), b = evalExpr(m[3], vars);
  if (a == null || b == null) return null;
  return { '>=': a >= b, '<=': a <= b, '==': a === b, '>': a > b, '<': a < b }[m[2]];
}

/** Chạy các lệnh `set` của nhánh tới lệnh gọi `untilCall`, trả về bảng biến. Khối có điều kiện không rõ thì bỏ qua. */
export function localsBefore(branch, untilCall, vars) {
  const env = { ...vars };
  const stack = []; // {active: đang chạy thân, done: đã có nhánh đúng (hoặc không rõ)}
  const running = () => stack.every(s => s.active);
  for (const line of branch.split('\n')) {
    let m;
    if ((m = line.match(/^if (.+) then$/))) {
      const c = running() ? evalCondition(m[1], env) : null;
      stack.push({ active: c === true, done: c !== false });
    } else if ((m = line.match(/^elseif (.+) then$/)) && stack.length) {
      const top = stack[stack.length - 1];
      top.active = false;
      if (top.done) continue;
      const c = evalCondition(m[1], env);
      top.active = c === true; top.done = c !== false;
    } else if (line === 'else' && stack.length) {
      const top = stack[stack.length - 1];
      top.active = !top.done; top.done = true;
    } else if (line === 'endif' && stack.length) stack.pop();
    else if (running() && line.startsWith(`call ${untilCall}(`)) break;
    else if (running() && (m = line.match(/^set (\w+)=(.+)$/))) {
      const v = evalWithDigits(m[2], env);
      if (v == null) delete env[m[1]]; else env[m[1]] = v;
    }
  }
  return env;
}

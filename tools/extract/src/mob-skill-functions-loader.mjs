// Nạp định nghĩa hàm boss dùng chung: tools/extract/data/mob-skill-functions/<fn>.json (mỗi file một hàm, khoá = tên file).
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const DIR = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../data/mob-skill-functions');

export function loadMobSkillFunctions() {
  // Trên Windows zLX và zLx cần hai tên file khác nhau. Tên JASS vẫn phân biệt hoa thường.
  const out = Object.create(null);
  for (const f of fs.readdirSync(DIR).filter(n => n.endsWith('.json')).sort()) {
    const { functionName = path.basename(f, '.json'), ...spec } = JSON.parse(fs.readFileSync(path.join(DIR, f), 'utf8'));
    if (Object.hasOwn(out, functionName)) throw new Error('Trùng hàm boss: ' + functionName);
    out[functionName] = spec;
  }
  return out;
}

import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {saveDefinition} from './save-definition.mjs';

const DIR = fileURLToPath(new URL('../data/mob-skill-functions/', import.meta.url));

export function encodedName(name) {
  if (typeof name !== 'string' || !/^[A-Za-z][A-Za-z0-9_]{0,99}$/.test(name))
    throw new Error('Tên hàm JASS không hợp lệ');
  return `${name.toLowerCase()}-${Buffer.from(name, 'ascii').toString('hex')}.json`;
}

export function loadMobSkillFunctions(dir = DIR) {
  const out = Object.create(null);
  for (const f of fs.readdirSync(dir).filter(n => /\.json$/i.test(n)).sort()) {
    const file = path.join(dir, f);
    if (!fs.lstatSync(file).isFile()) throw new Error('Không phải file thường: ' + f);
    const {functionName, ...spec} = JSON.parse(fs.readFileSync(file, 'utf8'));
    if (!functionName || f !== encodedName(functionName)) throw new Error(`Sai functionName: ${f} / ${functionName}`);
    if (Object.hasOwn(out, functionName)) throw new Error('Trùng hàm boss: ' + functionName);
    out[functionName] = spec;
  }
  return out;
}

export function createMobSkillFunction(name, spec, dir = DIR) {
  const file = encodedName(name);
  if (!spec || typeof spec !== 'object' || Array.isArray(spec) ||
      (Object.hasOwn(spec, 'functionName') && spec.functionName !== name))
    throw new Error('Sai định nghĩa hoặc functionName: ' + name);
  if (Object.hasOwn(loadMobSkillFunctions(dir), name)) throw new Error('Trùng hàm boss: ' + name);
  return saveDefinition(dir, file, 'functionName', name, {functionName:name, ...spec});
}

export function updateMobSkillFunction(name, spec, previous, dir = DIR) {
  if (typeof previous !== 'string') throw new Error('Cần nội dung gốc');
  return saveDefinition(dir, encodedName(name), 'functionName', name, spec, previous);
}

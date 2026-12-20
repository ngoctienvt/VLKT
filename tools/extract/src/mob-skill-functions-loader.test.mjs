import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {createMobSkillFunction as create, updateMobSkillFunction as update, loadMobSkillFunctions as load} from './mob-skill-functions-loader.mjs';

function fixture(t) {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'vlkt-jass-'));
  t.after(() => {
    for (const f of fs.readdirSync(dir)) fs.unlinkSync(path.join(dir, f));
    fs.rmdirSync(dir);
  });
  return dir;
}

test('zHT and zHt survive on case-insensitive filesystems', t => {
  const dir = fixture(t);
  const a = create('zHT', {jass:'line'}, dir);
  const b = create('zHt', {jass:'nova'}, dir);
  assert.notEqual(a.toLowerCase(), b.toLowerCase());
  assert.equal(load(dir).zHT.jass, 'line');
  assert.equal(load(dir).zHt.jass, 'nova');
  assert.throws(() => create('zHT', {}, dir), /Trùng/);
  assert.equal(load(dir).zHT.jass, 'line');
});

test('legacy files and aliases cannot be replaced', t => {
  const dir = fixture(t);
  const old = path.join(dir, 'zHT.json');
  fs.writeFileSync(old, '{"jass":"line"}', {flag:'wx'});
  fs.writeFileSync(path.join(dir, 'zHt-nova.json'), '{"functionName":"zHt"}', {flag:'wx'});
  for (const name of ['zHT','zHt','../zHT','a/b','C:bad']) assert.throws(() => create(name, {}, dir));
  assert.throws(() => create('newFn', {functionName:'zHT'}, dir));
  assert.equal(fs.readFileSync(old, 'utf8'), '{"jass":"line"}');
  assert.equal(fs.readdirSync(dir).length, 2);
});

test('mislabelled encoded file blocks loading', t => {
  const dir = fixture(t);
  fs.writeFileSync(path.join(dir, 'zht-7a4854.json'), '{"functionName":"zHt"}', {flag:'wx'});
  assert.throws(() => load(dir), /Sai functionName/);
});

test('update checks identity, retains exact backup and rejects stale writes', t => {
  const dir = fixture(t);
  const file = create('zHT', {jass:'old'}, dir);
  const old = fs.readFileSync(file, 'utf8');
  assert.throws(() => update('zHT', {functionName:'zHt'}, old, dir));
  assert.equal(fs.readFileSync(file, 'utf8'), old);
  update('zHT', {functionName:'zHT',jass:'new'}, old, dir);
  assert.equal(load(dir).zHT.jass, 'new');
  const backup = fs.readdirSync(dir).find(f => f.endsWith('.bak'));
  assert.equal(fs.readFileSync(path.join(dir, backup), 'utf8'), old);
  assert.throws(() => update('zHT', {functionName:'zHT'}, old, dir));
  assert.equal(load(dir).zHT.jass, 'new');
});

test('existing lock and invalid input leave original intact', t => {
  const dir = fixture(t);
  const file = create('zHt', {jass:'nova'}, dir);
  const old = fs.readFileSync(file, 'utf8');
  fs.writeFileSync(file + '.lock', 'held', {flag:'wx'});
  assert.throws(() => update('zHt', {functionName:'zHt'}, old, dir), {code:'EEXIST'});
  assert.equal(fs.readFileSync(file, 'utf8'), old);
  assert.equal(fs.readFileSync(file + '.lock', 'utf8'), 'held');
});

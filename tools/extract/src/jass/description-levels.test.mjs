import test from 'node:test';
import assert from 'node:assert/strict';
import { fillTemplate, levelTemplate, applyDescriptionFix } from './description-levels.mjs';

const row = f => ({ perLevel: Array.from({ length: 10 }, (_, i) => f(i + 1)) });

test('fills the four values and the element name of one level', () => {
  const znr = [row(L => 2 + L), row(() => 3), row(L => L * 2), row(L => L)];
  assert.equal(fillTemplate('! / @.# / &', znr, 2, ['Kim', 'Mộc']), '4 / 3.4 / Mộc');
  assert.equal(fillTemplate('@', undefined, 1), '@');
});

test('keeps only level dependent slots as indexed tokens', () => {
  const t = levelTemplate('a !% b @ c #', [row(L => L * 10), row(() => 7), row(L => L)]);
  assert.equal(t.text, 'a {0}% b 7 c {1}');
  assert.deepEqual(t.values, ['10|20|30|40|50|60|70|80|90|100', '1|2|3|4|5|6|7|8|9|10']);
  assert.equal(levelTemplate('a @', [row(L => L), row(() => 7)]), null);
});

test('applyDescriptionFix thay số theo cấp và số cố định', () => {
  const levels = { text: 'Công {0}%, choáng {1}%\nGiãn cách 30 giây', values: ['1000|1300', '8|9'] };
  const r = applyDescriptionFix('', levels, { values: { 0: { base: 420, perLevel: 180 } }, replace: [['30 giây', '15 giây']] }, 2);
  assert.deepEqual(r.levels, { text: 'Công {0}%, choáng {1}%\nGiãn cách 15 giây', values: ['600|780', '8|9'] });
  assert.equal(r.description, 'Công 600%, choáng 8%\nGiãn cách 15 giây');
  const capped = applyDescriptionFix('', levels, { values: { 1: { base: 80, perLevel: 15, max: 100 } } }, 2);
  assert.equal(capped.levels.values[1], '95|100');
});

test('applyDescriptionFix báo lỗi khi chữ hoặc số cần sửa không còn', () => {
  assert.throws(() => applyDescriptionFix('abc', null, { replace: [['x', 'y']] }));
  assert.throws(() => applyDescriptionFix('', { text: '{0}', values: ['1|2'] }, { values: { 3: { base: 1, perLevel: 1 } } }));
});

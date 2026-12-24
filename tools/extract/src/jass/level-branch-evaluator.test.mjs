import test from 'node:test';
import assert from 'node:assert/strict';
import { evalWithDigits, localsBefore } from './level-branch-evaluator.mjs';

const at = (branch, L) => localsBefore(branch, 'znr', { DMp: L });

test('cuts the digits the map prints separately', () => {
  assert.equal(evalWithDigits('S2I(SubString(I2S(A5),0,1))', { A5: 32 }), 3);
  assert.equal(evalWithDigits('S2I(SubString(I2S(A5),1,2))', { A5: 32 }), 2);
  assert.equal(evalWithDigits('S2I(SubString(I2S(A5),0,2))-10', { A5: 205 }), 10);
  assert.equal(evalWithDigits('S2I(SubString(R2S(x),2,3))', { x: 4.5 }), 5);
});

test('follows if/elseif/else chains on the skill level', () => {
  const b = 'if DMp>=9 then\nset A5=3\nelseif DMp>=5 then\nset A5=2\nelse\nset A5=1\nendif\ncall znr(A5)';
  assert.deepEqual([1, 4, 5, 8, 9, 10].map(L => at(b, L).A5), [1, 1, 2, 2, 3, 3]);
});

test('clamps and ignores blocks that depend on game state', () => {
  const b = 'if not lx then\nset A5=99\nendif\nset A5=DMp\nif A5>8 then\nset A5=8\nendif\ncall znr(A5)\nset A5=0';
  assert.deepEqual([3, 8, 10].map(L => at(b, L).A5), [3, 8, 8]);
});

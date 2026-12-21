// zo3 applies zoM on the second armor piece, then zoI on the third.
// Keep branch order: zoM lists 45 twice, and has no matching branch for 20.
export function readGearSets(jass, names, stats) {
  const keys = { C: 'NgoaiPhong', A: 'NoiPhong', W: 'MaxHp', u: 'MaxHpPct',
    t: 'SucManh', k: 'GanCot', Z: 'ThanPhap', Y: 'NoiCong' };
  function read(name) {
    const start = jass.indexOf('function ' + name + ' takes ');
    if (start < 0) throw new Error('Missing ' + name);
    const result = new Map();
    let current;
    for (const line of jass.slice(start, jass.indexOf('endfunction', start)).split(/\r?\n/)) {
      const branch = line.match(/^(?:else)?if (.+) then$/);
      if (branch) {
        current = [];
        const range = branch[1].match(/^OK>=(\d+) and OK<=(\d+)$/);
        const ids = range ? Array.from({length: +range[2] - +range[1] + 1}, (_, i) => +range[1] + i)
          : branch[1].split(' or ').map(x => Number(x.match(/^OK==(\d+)$/)?.[1]));
        for (const id of ids) {
          if (!names[id - 1]) throw new Error('Unknown set in ' + line);
          if (!result.has(id)) result.set(id, current);
        }
      } else if (line.startsWith('call z8')) {
        const match = line.match(/^call z8(\w)\(lA,(?:(\w+),)?(?:R2I\()?(\$[0-9A-F]+|[\d.]+)\*mH(?:\),true)?\)$/);
        if (!match) throw new Error('Unexpected modifier ' + line);
        const [, op, key, raw] = match;
        const value = raw.startsWith('$') ? parseInt(raw.slice(1), 16) : Number(raw);
        const stat = op === 'm' ? stats[key]?.[0] : keys[op];
        if (!stat || !Number.isFinite(value)) throw new Error('Invalid modifier ' + line);
        current.push({ source: 'set', stat, value, isPercent: stat.endsWith('Pct') });
      } else if (line && !/^(function |call Vr\w+\(lA\)|endif$)/.test(line)) {
        throw new Error('Unexpected set rule ' + line);
      }
    }
    return result;
  }
  const pairs = read('zoM'), triples = read('zoI');
  return [...triples].sort(([a], [b]) => a - b).map(([id, bonus]) => ({
    setId: 'zpa_' + id, name: names[id - 1], pieceBonuses: pairs.has(id) ? {2: pairs.get(id), 3: bonus} : {3: bonus},
  }));
}

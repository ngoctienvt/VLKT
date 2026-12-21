/**
 * Parse WC3 SLK tables, TXT string/profile files, and W3A/W3U object mods
 * into clean JSON dictionaries: unit-types, abilities, items, doodad-types, strings.
 */

export function stripWc3Colors(str) {
  if (!str) return '';
  return String(str)
    .replace(/\|c[0-9a-fA-F]{8}/g, '')
    .replace(/\|r/g, '')
    .replace(/\|n/g, '\n')
    .trim();
}

export function parseSLK(buf) {
  if (!buf) return [];
  const text = buf.toString('latin1');
  const rows = new Map();
  let y = 0;
  let x = 0;

  for (const line of text.split(/\r?\n/)) {
    if (!line.startsWith('C;')) continue;
    let val = null;
    const parts = line.split(';');
    for (let i = 1; i < parts.length; i++) {
      const p = parts[i];
      if (!p) continue;
      const code = p[0];
      if (code === 'Y') y = parseInt(p.slice(1), 10);
      else if (code === 'X') x = parseInt(p.slice(1), 10);
      else if (code === 'K') {
        val = p.slice(1);
        if (val.startsWith('"') && val.endsWith('"')) {
          val = val.slice(1, -1);
        } else if (!Number.isNaN(Number(val)) && val !== '') {
          val = Number(val);
        }
      }
    }
    if (val === null) continue;
    if (!rows.has(y)) rows.set(y, []);
    rows.get(y)[x] = val;
  }

  const header = rows.get(1) || [];
  const result = [];
  for (const [r, arr] of rows) {
    if (r < 2) continue;
    const obj = {};
    for (let c = 1; c < header.length; c++) {
      const key = header[c];
      if (key && arr[c] !== undefined) {
        obj[key] = arr[c];
      }
    }
    if (Object.keys(obj).length > 0) result.push(obj);
  }
  return result;
}

export function parseIniTxt(buf) {
  if (!buf) return {};
  const text = buf.toString('utf8');
  const sections = {};
  let currentId = null;

  for (const rawLine of text.split(/\r?\n/)) {
    const line = rawLine.trim();
    if (!line || line.startsWith('//')) continue;
    const sec = line.match(/^\[([^\]]+)\]$/);
    if (sec) {
      currentId = sec[1];
      if (!sections[currentId]) sections[currentId] = {};
      continue;
    }
    if (!currentId) continue;
    const eq = line.indexOf('=');
    if (eq <= 0) continue;
    const key = line.slice(0, eq).trim();
    const val = line.slice(eq + 1).trim();
    sections[currentId][key] = val;
  }
  return sections;
}

/**
 * Parse binary w3a / w3u / w3t object editor modification files
 * hasLevels = true for w3a/w3d/w3q, false for w3u/w3t/w3b/w3h
 */
export function parseObjectMod(buf, hasLevels = false) {
  if (!buf || buf.length < 8) return {};
  let o = 0;
  const version = buf.readInt32LE(o); o += 4;
  const result = {};

  const readCStr = () => {
    let end = o;
    while (end < buf.length && buf[end] !== 0) end++;
    const s = buf.toString('utf8', o, end);
    o = end + 1;
    return s;
  };

  for (let table = 0; table < 2; table++) {
    if (o + 4 > buf.length) break;
    const objCount = buf.readInt32LE(o); o += 4;
    for (let i = 0; i < objCount; i++) {
      if (o + 12 > buf.length) break;
      const origId = buf.toString('latin1', o, o + 4); o += 4;
      const customId = buf.toString('latin1', o, o + 4); o += 4;
      const id = customId === '\0\0\0\0' ? origId : customId;
      const modCount = buf.readInt32LE(o); o += 4;
      const mods = {};

      for (let m = 0; m < modCount; m++) {
        const fieldId = buf.toString('latin1', o, o + 4); o += 4;
        const varType = buf.readInt32LE(o); o += 4;
        let level = 0;
        let dataPtr = 0;
        if (hasLevels) {
          level = buf.readInt32LE(o); o += 4;
          dataPtr = buf.readInt32LE(o); o += 4;
        }
        let value;
        if (varType === 0) { value = buf.readInt32LE(o); o += 4; }
        else if (varType === 1 || varType === 2) { value = buf.readFloatLE(o); o += 4; }
        else if (varType === 3) { value = readCStr(); }
        else { value = buf.readInt32LE(o); o += 4; }
        o += 4; // end marker

        if (hasLevels && level > 0) {
          if (!mods[fieldId]) mods[fieldId] = {};
          mods[fieldId][level] = value;
        } else {
          mods[fieldId] = value;
        }
      }
      result[id] = { origId, customId: customId === '\0\0\0\0' ? null : customId, mods };
    }
  }
  return result;
}

function splitList(val) {
  if (!val || val === '_') return [];
  return String(val).split(',').map(s => s.trim()).filter(Boolean);
}

function num(v, def = 0) {
  if (v === undefined || v === null || v === '_' || v === '-') return def;
  const n = Number(v);
  return Number.isNaN(n) ? def : n;
}

export function extractObjects(resolver) {
  const rd = p => resolver.read(p, { trackMissing: false })?.buffer || null;

  // Strings from TXT files
  const unitStrings = {
    ...parseIniTxt(rd('Units\\HumanUnitStrings.txt')),
    ...parseIniTxt(rd('Units\\NeutralUnitStrings.txt')),
    ...parseIniTxt(rd('Units\\CampaignUnitStrings.txt'))
  };
  const abilityStrings = {
    ...parseIniTxt(rd('Units\\CommonAbilityStrings.txt')),
    ...parseIniTxt(rd('Units\\NeutralAbilityStrings.txt')),
    ...parseIniTxt(rd('Units\\CampaignAbilityStrings.txt'))
  };
  const itemStrings = parseIniTxt(rd('Units\\ItemStrings.txt'));

  // SLKs
  const unitUI = parseSLK(rd('Units\\UnitUI.slk'));
  const unitData = parseSLK(rd('Units\\UnitData.slk'));
  const unitBalance = parseSLK(rd('Units\\UnitBalance.slk'));
  const unitWeapons = parseSLK(rd('Units\\UnitWeapons.slk'));
  const unitAbils = parseSLK(rd('Units\\unitAbilities.slk'));
  const abilityData = parseSLK(rd('Units\\AbilityData.slk'));
  const itemData = parseSLK(rd('Units\\ItemData.slk'));
  const doodadData = parseSLK(rd('Doodads\\Doodads.slk'));
  const destData = parseSLK(rd('Units\\DestructableData.slk'));

  const w3u = parseObjectMod(rd('war3map.w3u'), false);
  const w3a = parseObjectMod(rd('war3map.w3a'), true);

  // Merge Units
  const units = {};
  const ensureUnit = id => {
    if (!units[id]) units[id] = { id };
    return units[id];
  };

  for (const r of unitUI) {
    const id = r.unitUIID;
    if (!id) continue;
    const u = ensureUnit(id);
    u.model = r.file && r.file !== '_' ? String(r.file) : null;
    u.modelScale = num(r.modelScale, 1);
    u.scale = num(r.scale, 1);
    u.rgb = [num(r.red, 255), num(r.green, 255), num(r.blue, 255)];
    u.art = r.Art || null;
    u.teamColor = num(r.teamColor, -1);
    u.unitSound = r.unitSound || null;
  }

  for (const r of unitData) {
    const id = r.unitID;
    if (!id) continue;
    const u = ensureUnit(id);
    u.race = r.race || null;
    u.moveType = r.movetp || null;
    u.moveHeight = num(r.moveHeight, 0);
    u.turnRate = num(r.turnRate, 0.6);
    u.canFlee = num(r.canFlee, 0) === 1;
  }

  for (const r of unitBalance) {
    const id = r.unitBalanceID;
    if (!id) continue;
    const u = ensureUnit(id);
    u.level = num(r.level, 1);
    u.hp = num(r.HP, 100);
    u.hpRegen = num(r.regenHP, 0);
    u.mana = num(r.manaN, 0);
    u.manaInitial = num(r.mana0, 0);
    u.manaRegen = num(r.regenMana, 0);
    u.armor = num(r.def, 0);
    u.armorType = r.defType || 'normal';
    u.moveSpeed = num(r.spd, 270);
    u.sightDay = num(r.sight, 1800);
    u.sightNight = num(r.nsight, 800);
    u.primaryAttr = r.Primary || null;
    u.str = num(r.STR, 0);
    u.agi = num(r.AGI, 0);
    u.int = num(r.INT, 0);
    u.strPlus = num(r.STRplus, 0);
    u.agiPlus = num(r.AGIplus, 0);
    u.intPlus = num(r.INTplus, 0);
    u.bountyDice = num(r.bountydice, 0);
    u.bountySides = num(r.bountysides, 0);
    u.bountyBase = num(r.bountyplus, 0);
    u.collision = num(r.collision, 32);
    u.goldCost = num(r.goldcost, 0);
    u.lumberCost = num(r.lumbercost, 0);
    u.isHero = /^[A-Z]/.test(id);
  }

  for (const r of unitWeapons) {
    const id = r.unitWeapID;
    if (!id) continue;
    const u = ensureUnit(id);
    u.attackBase = num(r.dmgplus1, 0);
    u.attackDice = num(r.dice1, 0);
    u.attackSides = num(r.sides1, 0);
    u.attackCooldown = num(r.cool1, 1.5);
    u.attackRange = num(r.rangeN1, 100);
    u.attackType = r.atkType1 || 'normal';
    u.weaponType = r.weapTp1 || 'normal';
    u.acquireRange = num(r.acquire, 500);
    u.projectileSpeed = num(r.Missilespeed, 0);
    u.projectileArt = r.Missileart || null;
  }

  for (const r of unitAbils) {
    const id = r.unitAbilID;
    if (!id) continue;
    const u = ensureUnit(id);
    u.abilities = splitList(r.abilList);
    u.heroAbilities = splitList(r.heroAbilList);
  }

  for (const [id, u] of Object.entries(units)) {
    const s = unitStrings[id] || {};
    u.name = stripWc3Colors(s.Name || s.Tip || id);
    u.rawName = s.Name || id;
    u.properNames = s.Propernames ? splitList(s.Propernames) : [];
    u.tooltip = stripWc3Colors(s.Tip || '');
    u.description = stripWc3Colors(s.Ubertip || '');
    if (s.Art) u.art = s.Art;
    if (w3u[id]) u.overrides = w3u[id].mods;
  }

  // Abilities
  const abilities = {};
  for (const r of abilityData) {
    const id = r.alias;
    if (!id) continue;
    const s = abilityStrings[id] || {};
    const levels = num(r.levels, 1);
    const levelData = [];
    for (let lv = 1; lv <= Math.max(1, levels); lv++) {
      levelData.push({
        level: lv,
        cooldown: num(r[`Cool${lv}`], 0),
        manaCost: num(r[`Cost${lv}`], 0),
        range: num(r[`Rng${lv}`], 0),
        area: num(r[`Area${lv}`], 0),
        duration: num(r[`Dur${lv}`], 0),
        heroDuration: num(r[`HeroDur${lv}`], 0),
        dataA: r[`DataA${lv}`] ?? null,
        dataB: r[`DataB${lv}`] ?? null,
        dataC: r[`DataC${lv}`] ?? null,
        dataD: r[`DataD${lv}`] ?? null,
        buffId: r[`BuffID${lv}`] || null
      });
    }
    abilities[id] = {
      id,
      code: r.code || null,
      name: stripWc3Colors(s.Name || s.Tip || id),
      rawName: s.Name || id,
      tip: stripWc3Colors(s.Tip || ''),
      ubertip: stripWc3Colors(s.Ubertip || ''),
      rawUbertip: s.Ubertip || '',
      researchTip: stripWc3Colors(s.Researchtip || ''),
      researchUbertip: stripWc3Colors(s.Researchubertip || ''),
      hotkey: s.Hotkey || null,
      art: s.Art || null,
      levels,
      hero: num(r.hero, 0) === 1,
      item: num(r.item, 0) === 1,
      reqLevel: num(r.reqLevel, 1),
      levelData,
      overrides: w3a[id]?.mods || null
    };
  }
  // Include any string-only abilities
  for (const [id, s] of Object.entries(abilityStrings)) {
    if (!abilities[id] && id.length === 4) {
      abilities[id] = {
        id,
        code: null,
        name: stripWc3Colors(s.Name || s.Tip || id),
        rawName: s.Name || id,
        tip: stripWc3Colors(s.Tip || ''),
        ubertip: stripWc3Colors(s.Ubertip || ''),
        rawUbertip: s.Ubertip || '',
        hotkey: s.Hotkey || null,
        art: s.Art || null,
        levels: 1,
        levelData: [],
        overrides: w3a[id]?.mods || null
      };
    }
  }

  // Custom abilities that exist only in war3map.w3a (not in the map's AbilityData.slk),
  // e.g. C4B3 TLVT03 La Hán Quyền, AisA NMD01 Vọng Nguyệt Tâm Pháp: build them from the base
  // ability (origId) plus the w3a field overrides.
  for (const [id, o] of Object.entries(w3a)) {
    if (abilities[id] || !o.customId) continue;
    const m = o.mods;
    const base = abilities[o.origId] || null;
    const at = (f, lv) => (m[f] && typeof m[f] === 'object' ? (m[f][lv] ?? m[f][1]) : m[f]);
    const str = f => String(at(f, 1) ?? '').replace(/\r\n/g, '\n');
    const levels = num(at('alev', 1) ?? base?.levels, 1);
    const prefix = o.origId.slice(1);
    const dataField = (letter, lv) => {
      const idx = 'ABCDEFGHI'.indexOf(letter) + 1;
      const v = at(prefix + idx, lv);
      return v ?? base?.levelData?.[lv - 1]?.[`data${letter}`] ?? null;
    };
    const levelData = [];
    for (let lv = 1; lv <= Math.max(1, levels); lv++) {
      const b = base?.levelData?.[lv - 1] || {};
      levelData.push({
        level: lv,
        cooldown: num(at('acdn', lv) ?? b.cooldown, 0),
        manaCost: num(at('amcs', lv) ?? b.manaCost, 0),
        range: num(at('aran', lv) ?? b.range, 0),
        area: num(at('aare', lv) ?? b.area, 0),
        duration: num(at('adur', lv) ?? b.duration, 0),
        heroDuration: num(at('ahdu', lv) ?? b.heroDuration, 0),
        dataA: dataField('A', lv), dataB: dataField('B', lv), dataC: dataField('C', lv), dataD: dataField('D', lv),
        buffId: at('abuf', lv) || b.buffId || null
      });
    }
    abilities[id] = {
      id,
      code: base?.code || o.origId,
      name: stripWc3Colors(str('anam') || base?.name || id),
      rawName: str('anam') || id,
      tip: stripWc3Colors(str('atp1') || base?.tip || ''),
      ubertip: stripWc3Colors(str('aub1') || base?.ubertip || ''),
      rawUbertip: str('aub1') || base?.rawUbertip || '',
      researchTip: stripWc3Colors(str('aret')),
      researchUbertip: stripWc3Colors(str('arut')),
      hotkey: str('ahky') || base?.hotkey || null,
      art: str('aart') || base?.art || null,
      levels,
      hero: num(at('aher', 1) ?? (base?.hero ? 1 : 0), 0) === 1,
      item: num(at('aite', 1) ?? (base?.item ? 1 : 0), 0) === 1,
      reqLevel: num(at('arlv', 1) ?? base?.reqLevel, 1),
      levelData,
      overrides: m
    };
  }

  // Items
  const items = {};
  for (const r of itemData) {
    const id = r.itemID;
    if (!id) continue;
    const s = itemStrings[id] || {};
    items[id] = {
      id,
      class: r.class || 'Permanent',
      level: num(r.Level, 1),
      goldCost: num(r.goldcost, 0),
      lumberCost: num(r.lumbercost, 0),
      uses: num(r.uses, 0),
      perishable: num(r.perishable, 0) === 1,
      usable: num(r.usable, 0) === 1,
      droppable: num(r.droppable, 1) === 1,
      sellable: num(r.sellable, 1) === 1,
      abilities: splitList(r.abilList),
      model: r.file || null,
      name: stripWc3Colors(s.Name || s.Tip || id),
      rawName: s.Name || id,
      description: stripWc3Colors(s.Ubertip || s.Description || ''),
      rawDescription: s.Ubertip || s.Description || '',
      art: s.Art || null
    };
  }

  // Doodad & Destructable types
  const doodadTypes = {};
  for (const r of doodadData) {
    const id = r.doodID;
    if (!id) continue;
    doodadTypes[id] = {
      id,
      name: r.Name || id,
      category: r.category || '',
      file: r.file || null,
      numVar: num(r.numVar, 1),
      defScale: num(r.defScale, 1),
      pathTex: r.pathTex || null,
      walkable: num(r.walkable, 0) === 1
    };
  }
  for (const r of destData) {
    const id = r.DestructableID;
    if (!id) continue;
    doodadTypes[id] = {
      id,
      name: r.Name || id,
      category: r.category || 'destructable',
      file: r.file || null,
      numVar: num(r.numVar, 1),
      defScale: num(r.defScale, 1),
      pathTex: r.pathTex || null,
      walkable: num(r.walkable, 0) === 1,
      isDestructable: true
    };
  }

  // Combined strings dictionary
  const strings = {
    units: Object.fromEntries(Object.entries(units).map(([k, v]) => [k, { name: v.name, description: v.description }])),
    abilities: Object.fromEntries(Object.entries(abilities).map(([k, v]) => [k, { name: v.name, tip: v.tip, ubertip: v.ubertip }])),
    items: Object.fromEntries(Object.entries(items).map(([k, v]) => [k, { name: v.name, description: v.description }]))
  };

  return { units, abilities, items, doodadTypes, strings };
}

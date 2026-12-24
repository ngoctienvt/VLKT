# JASS analyzer: semantic renaming and cast tracing

`tools/jass-analyzer/` works on any Warcraft III `war3map.j` after the protection layer is removed (for VLKT, after `w3jassdec`). It does two things that a deprotector cannot:

1. **Semantic renaming.** The protector's random names (`jhhh8`, `SdK`, `Dc7`) are gone for good. The analyzer infers new names from what the code does and writes a renamed copy plus a symbol map. The input file is never modified.
2. **Cast tracing.** It runs the map script in the JASS sandbox, casts one spell on test units, advances the game clock, and logs every side effect (damage, unit state, buffs, dummy units, movement, effects, timers) with a timestamp and the JASS function that caused it.

## Quick start (VLKT)

```powershell
node tools/jass-analyzer/cli.mjs rename --adapter vlkt
node tools/jass-analyzer/cli.mjs trace --adapter vlkt --ability Pbba --level 1 --seconds 8 --targets 3
node tools/jass-analyzer/cli.mjs trace --adapter vlkt --all-spells
```

| Output | Content |
|---|---|
| `data/raw/war3map.named.j` | Renamed script. Each renamed function header ends with `// was <oldName>`. |
| `data/raw/war3map.named.symbols.json` | `stats`, `spells` (rawcode -> owned functions and structs), `structs` (fields), `renames` (old -> new, with the reason). |
| `data/raw/cast-traces/<code>-L<level>.txt/.json` | Timeline, per-target damage summary, final life, errors, natives the sandbox does not implement. |
| `data/raw/cast-traces/index-L<level>.json` | One row per spell for `--all-spells`. |

Existing tools keep reading `war3map.readable.j`. Old names stay searchable through the `// was` notes and `renames` in the symbol file.

## Naming rules

Passes run in this order. The first pass to name a symbol wins. `main` and `config` are never renamed.

| Prefix | Meaning | How it is found |
|---|---|---|
| `ABIL_/UNIT_/ITEM_/BUFF_<code>_<Name>`, `RAW_<code>` | Global that only ever holds one rawcode | Every value assigned to an integer global is the same `'XXXX'` or `$hex` rawcode. |
| `w_<Native>` | Exact wrapper | The body is one call to a native, with only parameters, literals or engine constants as arguments. |
| `sk_<code>_<Name>_cond/_onCast/_onEffect/_register` | Spell entry points | `GetSpellAbilityId()==X` (directly or through a local), the trigger that registers it, and its `EVENT_PLAYER_UNIT_SPELL_*`. A function called in the matching branch is a handler only if that branch's function is its sole caller, so shared helpers (angle, distance) keep their own names. |
| `sk_<code>_<Name>_fnN/_timerN/_enumN/_filterN/_cbN` | Helper owned by one spell | Every caller of the helper belongs to the same spell. The role says how the helper is referenced (as a timer callback, a group callback, and so on). |
| `<owner>_Data_alloc/_free/_fN_<type>`, `structN_...` | Rebuilt vJASS struct | JassHelper allocator pattern. Fields are global arrays indexed by the instance id, followed across functions. |
| `h_<Native>` | Small helper (6 statements or fewer) | Named after its first native that has a side effect. Less exact than `w_`. |

Names are heuristics. Before relying on a name, check its `reason` in the symbol file.

## Cast tracing details

- `main()` runs first, then `--warmup` seconds of game timers (default 5). After that a caster (player 0, ability at `--level`) and `--targets` enemies (player 12, `--distance` away) are spawned. The CHANNEL, CAST, EFFECT, FINISH and ENDCAST triggers then fire in that order.
- A call is logged when it runs from cast code (the trigger, or timers started by cast code) or when it touches the caster, a target, or a unit the cast created. Area enumeration only sees those units.
- `TriggerSleepAction`/`PolledWait` are not suspended. They are counted under `sleeps`.
- `--rng max` (the default) makes `GetRandomReal/Int` return the upper bound, so `roll <= chance` procs and crits never fire and the trace shows base numbers. `--rng min` forces every proc to fire. `--rng seeded` uses the sandbox PRNG.
- From code, `world.rng` also accepts a function returning `[0,1)`, which gives repeatable statistics over many casts, and `world.casterUnitTypes` lists the `UNIT_TYPE_*` names the caster has. VLKT marks bosses with `UNIT_TYPE_TAUREN`, so pass it (with `casterPlayer: 24`, the neutral-aggressive owner) when tracing a boss function that branches on it. Call arguments accept `null`, `true` and `false`.
- Units have 1e9 life and mana, so a multi-hit spell is never cut short. The report gives `lifeLost` per unit.

### Tracing a function directly (boss skills)

Boss skills are not spell triggers of their own. In VLKT, `z0X`/`z0K`/`z0C` dispatch by unit type to a boss function such as `zOf(lA, FE, c7, cZ)`, so `--ability` never reaches them, and boss functions keep their original names in `war3map.named.j`. Use `--call` to run the function itself:

```powershell
node tools/jass-analyzer/cli.mjs trace --adapter vlkt --call zOf --args caster,1000,target1.x,target1.y --caster-type n03A --caster-player 12 --target-player 0 --distance 400 --seconds 3
```

- `--args` is a comma list. Each item is a number, `caster`, `targetN`, `targetN.x`/`targetN.y`, or a JASS global name (original name).
- Pass `FE = 1000` so each hit's coefficient is `amount / 1000` (the share of FE). The port's `statScale` is `0.051 × feCoef × that share`.
- Put the boss on the hostile player (`--caster-player 12`) and the targets on a player (`--target-player 0`). VLKT boss code checks `IsUnitEnemy(u, cY)` with `cY = PLAYER_NEUTRAL_AGGRESSIVE`; with the default owners the boss hits itself.
- The cast world is an open flat field: every point is walkable, so movement probes (`Vel`: `SetItemPosition` + `GetItemX/Y`) never stop a dash.
- Output: `data/raw/cast-traces/<fn>-call.txt/.json`.

### Porting VLKT boss functions in batches

Three scripts do the searching, so a porting session reads one brief per function and writes data. Use a fresh session per batch of about 10 functions: a long session re-sends its whole history on every turn.

1. **Briefs.** `node tools/jass-analyzer/adapters/vlkt-boss-brief.mjs --all` (or a list of names) writes `data/raw/boss-briefs/<fn>-<hex>.md` (about 2–3k tokens each) and `index.json`. A brief holds:
   - the units and slots that use the function;
   - the standard trace: hits per target with time and share of FE, units moved, models, timers;
   - the scalar constants it reads, and its control and damage calls (`zzQ`, `zzy`, `VrK`…; stuns do not show in the trace);
   - its own code with timer and group callbacks from `war3map.named.j`; map-wide helpers appear by header only;
   - the 3 most similar ported functions with their definitions (structural fingerprint: natives, numeric literals, models, shared helpers).
   `index.json` flags functions that use `GetRandom*` (`random`) and groups functions that share a helper (`families`), which are cheaper to port together.
2. **Write the data.** From the brief: `createMobSkillFunction`, then `node tools/extract/src/add-boss-function-to-mob-overrides.mjs <fn>`. Once per batch: the loader test, `build-skills.mjs`, `build-mob-skills.mjs`, and a diff of `mob-skills.json`.
3. **Parity fixture.** `node tools/jass-analyzer/adapters/vlkt-boss-trace-fixtures.mjs <fn> [<fn>…]` records the standard trace in `game/Core.Tests/Fixtures/boss-trace-parity.json`. `BossTraceParityTests` then replays each entry in Core and checks hit count, hit times (±1 tick), FE share per hit and final positions. No hand-written test is needed. Functions that use `GetRandom*` are refused; they need a dedicated test.
4. `dotnet test game/Core.Tests --filter "FullyQualifiedName~BossTraceParity"` per batch, the full suite at the end.

Standard scenario, the same in the trace and in the parity test:
- The boss stands at the origin and FE = 1000.
- Three targets stand 400 wc3 away at WC3 angles 0°, 120° and 240°.
- The point or direction is target1.
- Rolls take their upper bound, so there are no crits, dodges or procs.
- Arguments come from the dispatcher's parameter names: `lA` caster, `FE` 1000, `BL` target1, `c7,cZ` target1's position, `cS` 0. Unknown parameters are listed in the brief.

Notes:
- Ported functions as of 2026-12-20: `zOf` (dash and blasts) and `zgw` (rotating rocks, a twin of `z2Q`). Of the 75 unported, 31 use random rolls, and 17 deal no damage in the standard scenario (random points, or damage through state the scenario does not set up); read the code for those.
- Do not judge by file name whether a function has a definition: `zgw-7a6757.json` holds `zgW`. `node tools/extract/src/report-missing-handlers.mjs` lists the functions still `needs-spec` and reads `VLKT v2.396_decoded.j` in the repo root, so keep that file. `w3jassdec.exe` is only needed to decode a new map version.
- To check a direction or distance by hand, trace with `--call` and move the point, for example `--args caster,1000,300,0` with the target at 400.
- In Core a WC3 heading θ points to (cos θ, −sin θ), so a target at WC3 angle θ sits at Core `X = r·cos θ`, `Z = −r·sin θ`.
- The parity test found that a unit standing exactly on a knockback centre moves toward WC3 angle 0, because `Atan2(0, 0) = 0`. Core now does the same (`BossDashBlastTests`).

### Hero setup (adapter `prepareCast`)

Map scripts usually keep hero stats and skill levels in their own tables, not in unit fields. An adapter can export `prepareCast(ctx)`, which runs after spawning and before the cast. `ctx` provides `caster`, `targets`, `level`, `ability`, `native(name)`, `fn(name)` and `global(name)`. Names are the original JASS names; they are resolved through the symbol file when the renamed source is traced. Use `--setup none` to skip it.

The VLKT adapter gives the caster an attack stat of `STAT_BASE = 1000`: internal attack `cO[handle][EF]` for `z8y`, and base damage for `z8U`. It sets only the traced skill's slot in `la[z7w(WG, lk)][slot]` to `--level`. The slot comes from `skill-sources.json`, so passives in other slots stay off. Each damage summary then has `coefficients = amount / 1000`, the skill's `statScale` at that level. Hero Str, Agi and Int are 100 each.

### Checking the port

```powershell
node tools/jass-analyzer/cli.mjs trace --adapter vlkt --all-spells --level 1 --seconds 10 --targets 3
node tools/jass-analyzer/cli.mjs trace --adapter vlkt --all-spells --level 5 --seconds 10 --targets 3
node tools/jass-analyzer/adapters/vlkt-compare-traces.mjs --levels 1,5
```

This compares the traced coefficients with `statScale + statScalePerLevel * L` in `game/Content/skills.json`. The trace setup also triggers some of the port's multipliers, so those variants count as a match too:
- `nonBossDamageMult`, because the targets are non-boss creeps.
- `firstTargetDamageMult`.
- `allPotentialBonusDivisor/Cap`, with the trace hero's potential sum of 300.

Results go to `data/raw/cast-traces/compare-skills.json`.

History of the comparison on 2026-12-20:
1. The first run matched 90 of 94 rows (47 spells × 2 levels).
2. `SssG` Ngọc Long Xuyên Nguyệt Quyết (`thuy_yen_ln_10`) was a real gap: `vGk6` gives the missile's first victim ×1.5. Fixing it took two changes. The data now has `firstTargetDamageMult: 1.5` in `TYLN.json`. Core now counts a missile's victims from earlier flight steps as previous targets (`MissileFirstTargetDamageTests`).
3. `K0UQ` was a false alarm: the port already has `allPotentialBonusDivisor: 15`.
4. After the fix, all 94 of 94 rows match.

`zV6`, the low-life bonus behind the `EltO` buff, is still unmodeled. It is neutral in the trace.

The hit-count column (`wavesMatch`) is only a hint: `waves` in the port does not always mean hits per target.

### Limits

- Damage through a dummy unit or an ability the sandbox does not implement is not seen.
- Spells that check map state before acting log nothing. For example, `D6Pv` needs a stored target. On VLKT, 118 of 184 spells produce events and 47 deal damage.
- Multipliers that come from map state the adapter does not set are left at their neutral value: equipment, buffs, sect bonuses, and the caster's life for `zV6`.
- Timings follow the map's own timer step, so they can differ from the nominal values. For example, `R9Jv` waves land every 0.1875 s (6 ticks of 0.03125 s), not every 0.1667 s.

## Other maps

No adapter is needed:

```powershell
node tools/jass-analyzer/cli.mjs rename --in war3map.j --out out/war3map.named.j --map-dir <extracted map folder> [--names names.json:ability]
node tools/jass-analyzer/cli.mjs trace --jass out/war3map.named.j --transpiled out/war3map.named.mjs --ability A000 --out-dir out/traces
```

`--map-dir` reads `*Strings.txt` and `*.slk` for rawcode names. `--names` accepts `{code: name}`, `{code: {name}}` or `[{id, name}]`. Maps written in Lua (Reforged 1.31+) are not supported. The trace uses the VLKT sandbox (`tools/script-analysis/jass-sandbox.mjs`), which reads object names from VLKT paths when they exist. A map that needs extra natives needs them added there.

## Tests

```powershell
node --test tools/jass-analyzer/jass-analyzer.test.mjs
```

The fixture `test-fixtures/obfuscated-spell-map.j` covers every naming pass, ExecuteFunc renaming, hex and comment safety, and an exact trace result: 3 ticks of `50 x level` damage at 1, 2 and 3 s.

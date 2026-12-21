/** Verify structured RPG dumps against literal source coverage in war3map.deob.j. */
import fs from 'node:fs';
import path from 'node:path';

const ROOT = path.resolve((process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + '');
const RAW = path.join(ROOT, 'data/raw/sandbox-dump');
const src = fs.readFileSync(path.join(ROOT, 'data/_spike/war3map.deob.j'), 'utf8');
const sourceLines=src.split(/\r?\n/);
const dump = name => JSON.parse(fs.readFileSync(path.join(RAW, name), 'utf8'));
const fail = [];
const checks = {};

const questBody = src.match(/function zof\b[\s\S]*?endfunction/)?.[0] ?? '';
const sourceQuestIds = [...questBody.matchAll(/SaveStr\(la,z7w\(EY,lw\),(\d+),/g)].map(m => +m[1]).sort((a,b)=>a-b);
const quests = dump('quests-decoded.json');
const dumpQuestIds = quests.map(q => q.questId).sort((a,b)=>a-b);
const questJournal=dump('quest-journal-decoded.json');
checks.quests = { source: sourceQuestIds.length, dumped: dumpQuestIds.length, exactIds: JSON.stringify(sourceQuestIds) === JSON.stringify(dumpQuestIds), nonemptyDescriptions: quests.every(q => q.description.trim()), cleanDescriptions: quests.every(q=>!/^\s*"/.test(q.description)), sourceLinesMatch: quests.every(q=>sourceLines[q.source.line-1]?.includes(q.source.expression)), journalEntriesJoined: quests.filter(q=>q.journal).length===questJournal.questJournalEntryCount, journalStepsSourceRetained: quests.filter(q=>q.journal?.questAbilityRawcode).every(q=>q.journal.steps.length>0&&q.journal.questAbility?.rawUbertip) };
if (!checks.quests.exactIds || !checks.quests.nonemptyDescriptions || !checks.quests.cleanDescriptions || !checks.quests.sourceLinesMatch || !checks.quests.journalEntriesJoined || !checks.quests.journalStepsSourceRetained) fail.push('quests');

const setBody = src.match(/function zo4\b[\s\S]*?endfunction/)?.[0] ?? '';
const setIds = new Set();
for (const m of setBody.matchAll(/(?:if|elseif)\s+([^\n]+?)\s+then/g)) {
  const cond = m[1], range = cond.match(/OK>=(\d+)\s+and\s+OK<=(\d+)/);
  if (range) for (let n=+range[1]; n<=+range[2]; n++) setIds.add(n);
  for (const exact of cond.matchAll(/OK==(\d+)/g)) setIds.add(+exact[1]);
}
const sets = dump('sets-decoded.json');
const dumpSetIds = new Set(sets.map(s => s.setId));
checks.sets = { source: setIds.size, dumped: sets.length, exactIds: setIds.size === dumpSetIds.size && [...setIds].every(id=>dumpSetIds.has(id)), named: sets.every(s => s.name && !s.name.startsWith('Set #')), bonusCoverage: sets.filter(s => s.tier1Bonus && s.tier2Bonus).length };
if (!checks.sets.exactIds || !checks.sets.named) fail.push('sets');

const zouBody = src.match(/function zou\b[\s\S]*?endfunction/)?.[0] ?? '';
const sourceOutfits = new Set();
for (const m of zouBody.matchAll(/SaveInteger\(la,z7w\((SVn|SVo),lk\),(\d+),'(\w{4})'/g)) {
  const sect = zouBody.slice(0,m.index).match(/if\s+B2\[lk\]==(\d+)\s+then(?:(?!endif)[\s\S])*(?!endif)/g)?.at(-1)?.match(/B2\[lk\]==(\d+)/)?.[1] ?? 'default';
  sourceOutfits.add(`${sect}:${m[1]}:${m[2]}:${m[3]}`);
}
const outfits = dump('outfits-decoded.json');
const dumpOutfits = new Set();
for (const [slot,e] of Object.entries(outfits.defaultOutfits)) dumpOutfits.add(`default:SVn:${slot}:${e.code}`);
for (const [slot,e] of Object.entries(outfits.defaultAuras)) dumpOutfits.add(`default:SVo:${slot}:${e.code}`);
for (const [sect,groups] of Object.entries(outfits.bySect)) {
  for (const [slot,e] of Object.entries(groups.outfits)) dumpOutfits.add(`${sect}:SVn:${slot}:${e.code}`);
  for (const [slot,e] of Object.entries(groups.auras)) dumpOutfits.add(`${sect}:SVo:${slot}:${e.code}`);
}
checks.outfits = { source: sourceOutfits.size, dumped: dumpOutfits.size, exactEntries: sourceOutfits.size === dumpOutfits.size && [...sourceOutfits].every(x=>dumpOutfits.has(x)) };
if (!checks.outfits.exactEntries) fail.push('outfits');

const mapItems = dump('item-catalog-decoded.json');
const itemRows = Object.values(dump('hashtables.json').dm.data);
const itemIds = mapItems.map(item => item.itemId).sort((a,b)=>a-b);
checks.itemCatalog = {
  dumped: mapItems.length,
  sourceRows: itemRows.length,
  allNamesAndTooltips: mapItems.every(item => item.name?.trim() && typeof item.tooltip === 'string'),
  uniqueIds: new Set(itemIds).size === mapItems.length,
  hasTipIndex: mapItems.every(item => item.nameIndex >= 1 && item.nameIndex <= 502)
};
if (mapItems.length !== itemRows.length || mapItems.length !== 501 || !checks.itemCatalog.allNamesAndTooltips || !checks.itemCatalog.uniqueIds || !checks.itemCatalog.hasTipIndex) fail.push('itemCatalog');

const recipes = dump('shop-recipes-decoded.json');
const npcCatalog=dump('npc-catalog-decoded.json');
const menuOptionIds=new Set(Object.keys(npcCatalog.menuOptions).map(Number));
const shopSlotIds=new Set(Object.keys(npcCatalog.shopSlots).map(Number));
const npcOptionRefs=Object.values(npcCatalog.npcsByUnitId).flatMap(n=>n.menuOptionIds);
const gridSlotRefs=[...Object.values(npcCatalog.optionGrids),...Object.values(npcCatalog.sectOptionGrids)].flatMap(g=>g.slots).filter(Boolean);
const npcActionKinds=Object.values(npcCatalog.shopSlots).reduce((acc,slot)=>(acc[slot.actionKind]=(acc[slot.actionKind]??0)+1,acc),{});
checks.npcCatalog={npcs:Object.keys(npcCatalog.npcsByUnitId).length,menuOptions:Object.keys(npcCatalog.menuOptions).length,shopSlots:shopSlotIds.size,optionReferencesResolved:npcOptionRefs.every(id=>menuOptionIds.has(id)),gridSlotReferencesResolved:gridSlotRefs.every(id=>shopSlotIds.has(id)),allSlotsClassified:Object.values(npcCatalog.shopSlots).every(slot=>slot.actionKind&&slot.title),actionKinds:npcActionKinds};
if(!checks.npcCatalog.optionReferencesResolved||!checks.npcCatalog.gridSlotReferencesResolved||!checks.npcCatalog.allSlotsClassified)fail.push('npcCatalog');
const reqs = recipes.recipes.flatMap(recipe => recipe.requirements);
checks.shopRecipes = {
  expectedSlots: 631,
  dumpedSlots: recipes.recipes.length,
  eachSlotHasSource: recipes.recipes.every(recipe => recipe.source && Number.isInteger(recipe.shopSlotId)),
  requirementKindsValid: reqs.every(req => ['item','condition','unresolved_item'].includes(req.kind)),
  unresolvedResolutionRecorded: reqs.filter(req=>req.kind==='unresolved_item').every(req=>['material_name','composite_alternative','level_scaled'].includes(req.descriptorType)&&['no_exact_item_definition','ambiguous_name_variants','ambiguous_exact_matches'].includes(req.itemResolution?.status)&&(req.itemResolution.status!=='no_exact_item_definition'||JSON.stringify(req.itemResolution.catalogsChecked)===JSON.stringify(recipes.catalogsChecked))),
  countsMatch: Object.values(recipes.requirementCounts).reduce((a,b)=>a+b,0) === reqs.length
};
if (checks.shopRecipes.dumpedSlots !== checks.shopRecipes.expectedSlots || !checks.shopRecipes.eachSlotHasSource || !checks.shopRecipes.requirementKindsValid || !checks.shopRecipes.unresolvedResolutionRecorded || !checks.shopRecipes.countsMatch) fail.push('shopRecipes');
const craftingMaterials=dump('crafting-materials-decoded.json');
checks.craftingMaterials={uniqueNames:craftingMaterials.materials.length,occurrences:craftingMaterials.materials.reduce((n,m)=>n+m.occurrenceCount,0),matchesSourceRequirements:craftingMaterials.occurrences===reqs.filter(r=>r.kind!=='condition').length,allRowsHaveRecipeSources:craftingMaterials.materials.every(m=>m.recipeSlots.length===m.occurrenceCount&&m.recipeSlots.every(s=>Number.isInteger(s.shopSlotId))),unresolvedCatalogsRecorded:craftingMaterials.materials.filter(m=>m.resolution?.status==='no_exact_item_definition').every(m=>JSON.stringify(m.resolution.catalogsChecked)===JSON.stringify(craftingMaterials.catalogsChecked))};
if(!checks.craftingMaterials.matchesSourceRequirements||!checks.craftingMaterials.allRowsHaveRecipeSources||!checks.craftingMaterials.unresolvedCatalogsRecorded)fail.push('craftingMaterials');
const rewardSites=dump('drop-item-grants-decoded.json');
const mapItemIds=new Set(dump('item-catalog-decoded.json').map(item=>Number(item.itemId)));
checks.lootAndRewards={sourceSites:rewardSites.count,dumpedSites:rewardSites.grants.length,allSourceLinesMatch:rewardSites.grants.every(site=>sourceLines[site.line-1]?.trim()===site.source),allResolvedIdsExist:rewardSites.grants.every(site=>site.itemResolution.candidateIds.every(id=>mapItemIds.has(id))),allDynamicExpressionsRetained:rewardSites.grants.filter(site=>site.itemResolution.status==='dynamic_item_expression').every(site=>site.itemIdExpression&&site.quantityExpression),worldItemCreationSites:rewardSites.worldItemCreationSource.count,allWorldItemLinesMatch:rewardSites.worldItemCreationSource.sites.every(site=>sourceLines[site.line-1]?.trim()===site.source)};
if(checks.lootAndRewards.sourceSites!==checks.lootAndRewards.dumpedSites||!checks.lootAndRewards.allSourceLinesMatch||!checks.lootAndRewards.allResolvedIdsExist||!checks.lootAndRewards.allDynamicExpressionsRetained||!checks.lootAndRewards.allWorldItemLinesMatch)fail.push('lootAndRewards');
const dungeonSource=dump('dungeon-system-source.json');
const dungeonFunctions=Object.values(dungeonSource.systems).flatMap(system=>system.functions);
checks.dungeons={systems:Object.keys(dungeonSource.systems).length,allSourceSpansMatch:dungeonFunctions.every(fn=>sourceLines.slice(fn.startLine-1,fn.endLine).join('\n')===fn.source),allRootsHaveClosure:Object.values(dungeonSource.systems).every(system=>system.roots.every(name=>system.functions.some(fn=>fn.name===name))),rootCountConsistent:dungeonSource.totalRootFunctions===new Set(Object.values(dungeonSource.systems).flatMap(system=>system.roots)).size};
if(checks.dungeons.systems!==10||!checks.dungeons.allSourceSpansMatch||!checks.dungeons.allRootsHaveClosure||!checks.dungeons.rootCountConsistent)fail.push('dungeons');

const equipmentPaths=dump('equipment-trigger-paths-source.json');
const registeredEquipmentHandlers=new Map([...src.matchAll(/call TriggerAddCondition\((\w+),Condition\(function\s+(\w+)\)\)/g)].map(m=>[m[1],m[2]]));
const sourceFunctionMap=new Map([...src.matchAll(/^function\s+(\w+)\s+takes\s+.*?\s+returns\s+\w+[\s\S]*?^endfunction/gm)].map(m=>[m[1],m[0]]));
checks.equipmentTriggerPaths={wrappers:equipmentPaths.paths.length,allWrappersHaveSource:equipmentPaths.paths.every(p=>sourceFunctionMap.has(p.wrapper)),allTriggersLinked:equipmentPaths.paths.every(p=>!p.trigger||(p.handlers.length===1&&registeredEquipmentHandlers.get(p.trigger)===p.handlers[0])),allClosureBodiesMatchSource:equipmentPaths.paths.flatMap(p=>p.closureFunctions).every(f=>sourceLines.slice(f.startLine-1,f.endLine).join('\n')===f.source),allHandlersInClosure:equipmentPaths.paths.every(p=>p.handlers.every(h=>p.closureFunctions.some(f=>f.name===h)))};
if(checks.equipmentTriggerPaths.wrappers!==36||!checks.equipmentTriggerPaths.allWrappersHaveSource||!checks.equipmentTriggerPaths.allTriggersLinked||!checks.equipmentTriggerPaths.allClosureBodiesMatchSource||!checks.equipmentTriggerPaths.allHandlersInClosure)fail.push('equipmentTriggerPaths');

const functionIndex = dump('jass-function-index.json');
const sourceFunctionCount = [...src.matchAll(/^function\s+\w+\s+takes\s+.*?\s+returns\s+\w+/gm)].length;
const globalsBody=src.match(/^globals\s*\r?\n([\s\S]*?)^endglobals\s*$/m)?.[1]??'';
const sourceGlobalCount=globalsBody.split(/\r?\n/).filter(line=>/^(?:constant\s+)?[A-Za-z_]\w*\s+(?:array\s+)?[A-Za-z_]\w*(?:\s*=\s*.*)?$/.test(line.trim())).length;
checks.jassFunctionIndex = {
  sourceFunctions: sourceFunctionCount,
  indexedFunctions: functionIndex.functionCount,
  sourceGlobals: sourceGlobalCount,
  indexedGlobals: functionIndex.globalDeclarations.length,
  uniqueGlobalNames: new Set(functionIndex.globalDeclarations.map(g=>g.name)).size===functionIndex.globalDeclarations.length,
  allGlobalLinesMatchSource: functionIndex.globalDeclarations.every(g=>sourceLines[g.line-1]===g.source),
  includesUninitializedArrays: functionIndex.globalDeclarations.filter(g=>g.isArray&&!g.initializer).length>0,
  uniqueNames: new Set(functionIndex.functions.map(f=>f.name)).size === functionIndex.functionCount,
  validLineSpans: functionIndex.functions.every(f=>f.startLine>0 && f.endLine>=f.startLine),
  writesAreReferences: functionIndex.functions.every(f=>f.globalsWritten.every(name=>f.globalsReferenced.includes(name)))
};
if (checks.jassFunctionIndex.sourceFunctions !== checks.jassFunctionIndex.indexedFunctions || checks.jassFunctionIndex.sourceGlobals!==checks.jassFunctionIndex.indexedGlobals || !checks.jassFunctionIndex.uniqueGlobalNames || !checks.jassFunctionIndex.allGlobalLinesMatchSource || !checks.jassFunctionIndex.includesUninitializedArrays || !checks.jassFunctionIndex.uniqueNames || !checks.jassFunctionIndex.validLineSpans || !checks.jassFunctionIndex.writesAreReferences) fail.push('jassFunctionIndex');
const jassSourceDump=dump('jass-function-source.json');
const sourceFunctionsByName=new Map(functionIndex.functions.map(f=>[f.name,f]));
checks.jassFunctionSource={sourceFunctions:sourceFunctionCount,dumpedFunctions:jassSourceDump.functionCount,allFunctionsHaveBody:jassSourceDump.functions.every(f=>sourceFunctionsByName.has(f.name)),allBodiesMatchSource:jassSourceDump.functions.every(f=>sourceLines.slice(f.startLine-1,f.endLine).join('\n')===f.source),allLineSpansMatchIndex:jassSourceDump.functions.every(f=>{const indexed=sourceFunctionsByName.get(f.name);return indexed.startLine===f.startLine&&indexed.endLine===f.endLine}),globalsBlockComplete:jassSourceDump.globals[0]?.source==='globals'&&jassSourceDump.globals.at(-1)?.source==='endglobals'};
if(checks.jassFunctionSource.sourceFunctions!==checks.jassFunctionSource.dumpedFunctions||!checks.jassFunctionSource.allFunctionsHaveBody||!checks.jassFunctionSource.allBodiesMatchSource||!checks.jassFunctionSource.allLineSpansMatchIndex||!checks.jassFunctionSource.globalsBlockComplete)fail.push('jassFunctionSource');
const triggerHandlers=dump('trigger-handler-source.json');
const triggerRows=JSON.parse(fs.readFileSync(path.join(RAW,'triggers.json'),'utf8'));
checks.triggerHandlerSource={sourceTriggers:triggerRows.length,dumpedTriggers:triggerHandlers.triggerCount,sourceReferences:triggerRows.reduce((n,t)=>n+t.conditions.length+t.actions.length,0),dumpedReferences:triggerHandlers.handlerReferenceCount,allHandlersHaveSource:triggerRows.flatMap(t=>[...t.conditions,...t.actions]).every(name=>!!triggerHandlers.handlers[name]?.source),allTriggerRowsRetained:triggerHandlers.triggers.length===triggerRows.length};
if(checks.triggerHandlerSource.sourceTriggers!==checks.triggerHandlerSource.dumpedTriggers||checks.triggerHandlerSource.sourceReferences!==checks.triggerHandlerSource.dumpedReferences||!checks.triggerHandlerSource.allHandlersHaveSource||!checks.triggerHandlerSource.allTriggerRowsRetained)fail.push('triggerHandlerSource');
const triggerCallgraphs=dump('trigger-callgraphs-source.json');
const triggerGraphNames=new Set(triggerCallgraphs.functions.map(f=>f.name));
const triggerRoots=[...new Set(triggerRows.flatMap(t=>[...t.conditions,...t.actions]))];
const allJassFunctionNames=new Set(jassSourceDump.functions.map(f=>f.name));
checks.triggerCallgraphs={sourceFunctions:jassSourceDump.functionCount,triggers:triggerRows.length,engineEntryRoots:triggerCallgraphs.engineEntryRoots,mapHandlerRoots:triggerRoots.length,registeredCallbackRoots:triggerCallgraphs.registeredCallbackRoots,staticExecuteFuncRoots:triggerCallgraphs.staticExecuteFuncRoots,allHandlerRoots:triggerCallgraphs.triggerHandlerRoots,reachableFunctions:triggerCallgraphs.reachableFunctionCount,unreachableFunctions:triggerCallgraphs.unreachableFunctionCount,allRootsHaveClosure:Object.entries(triggerCallgraphs.closureByHandler).every(([name,closure])=>closure.includes(name))&&triggerRoots.every(name=>triggerCallgraphs.closureByHandler[name]?.includes(name)),allDirectCallsResolved:triggerCallgraphs.functions.every(f=>f.calls.every(name=>triggerGraphNames.has(name))),allCodeCallbacksResolved:triggerCallgraphs.functions.every(f=>(f.callbackFunctions??[]).every(name=>triggerGraphNames.has(name))),allTriggerCallbacksResolved:triggerCallgraphs.functions.every(f=>f.triggerCallbacks.every(name=>triggerGraphNames.has(name))),allExecuteFuncTargetsResolved:triggerCallgraphs.functions.every(f=>(f.executeFuncTargets??[]).every(name=>triggerGraphNames.has(name))),unreachableFunctionsPresentInFullSource:triggerCallgraphs.unreachableFunctions.every(f=>allJassFunctionNames.has(f.name)),functionPartitionComplete:triggerCallgraphs.reachableFunctionCount+triggerCallgraphs.unreachableFunctionCount===jassSourceDump.functionCount};
if(triggerCallgraphs.triggerCount!==triggerRows.length||triggerCallgraphs.mapTriggerHandlerRoots!==triggerRoots.length||Object.keys(triggerCallgraphs.closureByHandler).length!==triggerCallgraphs.triggerHandlerRoots||!checks.triggerCallgraphs.allRootsHaveClosure||!checks.triggerCallgraphs.allDirectCallsResolved||!checks.triggerCallgraphs.allCodeCallbacksResolved||!checks.triggerCallgraphs.allTriggerCallbacksResolved||!checks.triggerCallgraphs.allExecuteFuncTargetsResolved||!checks.triggerCallgraphs.unreachableFunctionsPresentInFullSource||!checks.triggerCallgraphs.functionPartitionComplete)fail.push('triggerCallgraphs');
const executeFuncDispatch=dump('executefunc-dispatch-decoded.json');
const sourceExecuteFuncCount=[...src.matchAll(/\bExecuteFunc\(/g)].length;
checks.executeFuncDispatch={sourceCalls:sourceExecuteFuncCount,dumpedCalls:executeFuncDispatch.callCount,staticallyResolved:executeFuncDispatch.staticallyResolved,neverHasFunctionName:executeFuncDispatch.neverHasFunctionName,runtimeOrUnknown:executeFuncDispatch.runtimeOrUnknown,allTargetNamesAreFunctions:executeFuncDispatch.callsites.every(c=>c.resolvedTargets.every(name=>allJassFunctionNames.has(name))),allTargetsPresentInCallgraph:executeFuncDispatch.callsites.every(c=>c.resolvedTargets.every(name=>triggerGraphNames.has(name))),allCallsAccountedFor:executeFuncDispatch.callsites.length===sourceExecuteFuncCount};
if(checks.executeFuncDispatch.sourceCalls!==checks.executeFuncDispatch.dumpedCalls||executeFuncDispatch.runtimeOrUnknown!==0||executeFuncDispatch.unresolvedFunctionNames.length||!checks.executeFuncDispatch.allTargetNamesAreFunctions||!checks.executeFuncDispatch.allTargetsPresentInCallgraph||!checks.executeFuncDispatch.allCallsAccountedFor)fail.push('executeFuncDispatch');
const reachabilityAudit=dump('function-reachability-audit.json');
checks.functionReachabilityAudit={sourceFunctions:jassSourceDump.functionCount,reachableFunctions:reachabilityAudit.reachableFunctionCount,unreachableFunctions:reachabilityAudit.unreachableFunctionCount,unreachableReferencedFromReachable:reachabilityAudit.unreachableReferencedFromReachable,allRowsPointToFullSource:reachabilityAudit.functions.every(f=>allJassFunctionNames.has(f.name)),partitionComplete:reachabilityAudit.reachableFunctionCount+reachabilityAudit.unreachableFunctionCount===jassSourceDump.functionCount};
if(reachabilityAudit.sourceFunctionCount!==jassSourceDump.functionCount||checks.functionReachabilityAudit.unreachableReferencedFromReachable!==0||!checks.functionReachabilityAudit.allRowsPointToFullSource||!checks.functionReachabilityAudit.partitionComplete)fail.push('functionReachabilityAudit');

const bossCallgraphs=dump('boss-skill-callgraphs-source.json');
const bossRoots=dump('boss-skill-functions-source.json').functions.map(f=>f.fn);
const callgraphNames=new Set(bossCallgraphs.functions.map(f=>f.name));
checks.bossSkillCallgraphs={roots:bossCallgraphs.skillFunctionCount,reachableFunctions:bossCallgraphs.reachableFunctionCount,allRootsHaveClosure:bossRoots.every(name=>bossCallgraphs.closures[name]?.includes(name)),allDirectCallsResolved:bossCallgraphs.functions.every(f=>f.calls.every(name=>callgraphNames.has(name))),allCodeCallbacksResolved:bossCallgraphs.functions.every(f=>(f.callbackFunctions??[]).every(name=>callgraphNames.has(name))),allTriggerCallbacksResolved:bossCallgraphs.functions.every(f=>f.triggerCallbacks.every(name=>callgraphNames.has(name))),allExecuteFuncTargetsResolved:bossCallgraphs.functions.every(f=>(f.executeFuncTargets??[]).every(name=>callgraphNames.has(name)))};
if(checks.bossSkillCallgraphs.roots!==bossRoots.length||!checks.bossSkillCallgraphs.allRootsHaveClosure||!checks.bossSkillCallgraphs.allDirectCallsResolved||!checks.bossSkillCallgraphs.allCodeCallbacksResolved||!checks.bossSkillCallgraphs.allTriggerCallbacksResolved||!checks.bossSkillCallgraphs.allExecuteFuncTargetsResolved)fail.push('bossSkillCallgraphs');

const questCallgraphs=dump('quest-callgraphs-source.json');
const questRootNames=Object.values(dump('repeatable-quest-systems-source.json').groups).flat().map(f=>f.name).concat(['zof','aK0uc']);
const questGraphNames=new Set(questCallgraphs.functions.map(f=>f.name));
checks.questCallgraphs={roots:questCallgraphs.rootCount,unresolvedRoots:questCallgraphs.unresolvedRoots.length,reachableFunctions:questCallgraphs.reachableFunctionCount,allDirectCallsResolved:questCallgraphs.functions.every(f=>f.calls.every(name=>questGraphNames.has(name))),allCodeCallbacksResolved:questCallgraphs.functions.every(f=>(f.callbackFunctions??[]).every(name=>questGraphNames.has(name))),allTriggerCallbacksResolved:questCallgraphs.functions.every(f=>f.triggerCallbacks.every(name=>questGraphNames.has(name))),allExecuteFuncTargetsResolved:questCallgraphs.functions.every(f=>(f.executeFuncTargets??[]).every(name=>questGraphNames.has(name))),everyRootHasClosure:questRootNames.every(name=>questCallgraphs.closures[name]?.includes(name))};
if(checks.questCallgraphs.roots!==new Set(questRootNames).size||checks.questCallgraphs.unresolvedRoots!==0||!checks.questCallgraphs.allDirectCallsResolved||!checks.questCallgraphs.allCodeCallbacksResolved||!checks.questCallgraphs.allTriggerCallbacksResolved||!checks.questCallgraphs.allExecuteFuncTargetsResolved||!checks.questCallgraphs.everyRootHasClosure)fail.push('questCallgraphs');

const meridianEffects = dump('meridian-node-effects-decoded.json');
checks.meridianEffects = {
  nodes: meridianEffects.nodes.length,
  uniqueNodeIds: new Set(meridianEffects.nodes.map(n=>n.nodeId)).size === 60,
  coversAllSlots: meridianEffects.nodes.every(n=>n.nodeId === (n.meridianIndex-1)*15+n.slot && n.slot>=1 && n.slot<=15),
  usesAbilityRawcodes: meridianEffects.nodes.every(n=>n.abilityRawcode === dump('meridian-system-decoded.json').meridians[n.meridianIndex-1]?.rawcode)
};
if (checks.meridianEffects.nodes !== 60 || !checks.meridianEffects.uniqueNodeIds || !checks.meridianEffects.coversAllSlots || !checks.meridianEffects.usesAbilityRawcodes) fail.push('meridianEffects');

const gems = dump('gem-system-decoded.json');
checks.gems = {
  tiers: gems.tiers.length,
  eightGemRanksPerTier: gems.gemRanksPerTier===8 && gems.runtimeIdMapping.tiers.every(t=>t.lastId-t.firstId+1===8),
  fourEquipmentCategoriesPerTier: gems.tiers.every(t=>t.equipmentCategories.length===4),
  sourceFunctionsRetained: Boolean(gems.runtimeIdMapping.source && gems.effectFormula.source && gems.effectFormula.dispatcherSource && gems.effectApplication.source),
  sixteenEffectBranches: gems.effectApplication.tierCases.length===4 && gems.effectApplication.tierCases.every(t=>t.equipmentCategoryCases.length===4 && t.equipmentCategoryCases.every(c=>c.statements.length>0)),
  allRowsClassified: gems.tiers.every(t=>t.equipmentCategories.every(r=>typeof r.hasTooltipData==='boolean' && typeof r.hasTooltipBaseValue==='boolean' && Array.isArray(r.jassEffectStatements))),
  eachTooltipRowHasEffectCode: gems.tiers.every(t=>t.equipmentCategories.every(r=>r.jassEffectStatements.length>0)),
  missingTooltipValuesMatch: gems.missingTooltipValueRows.length === gems.tiers.flatMap(t=>t.equipmentCategories.filter(r=>!r.hasTooltipBaseValue)).length,
  missingTooltipValueResolvedFromSource: gems.missingTooltipValueRows.length===1 && gems.missingTooltipValueRows[0].recoveredBaseValue==='5' && gems.missingTooltipValueRows[0].recoveredSuffix==='%' && gems.missingTooltipValueRows[0].jassEffectStatements.some(s=>s.includes('mH*Fg*.05')),
  noUnresolvedEffectRows: gems.unresolvedEffectRows.length===0,
  twoSocketOperationsSourceDumped:gems.socketSystem.slotCount===2 && JSON.stringify(gems.socketSystem.itemFields.map(x=>x.field))===JSON.stringify(['Ov','OM']) && gems.socketSystem.operations.length===6 && gems.socketSystem.operations.every(x=>x.source&&x.startLine>0),
  transferGuardRecorded:gems.socketSystem.transferTargetMustBeUnsocketed===true
};
if (checks.gems.tiers !== 4 || !checks.gems.eightGemRanksPerTier || !checks.gems.fourEquipmentCategoriesPerTier || !checks.gems.sourceFunctionsRetained || !checks.gems.sixteenEffectBranches || !checks.gems.allRowsClassified || !checks.gems.eachTooltipRowHasEffectCode || !checks.gems.missingTooltipValuesMatch || !checks.gems.missingTooltipValueResolvedFromSource || !checks.gems.noUnresolvedEffectRows || !checks.gems.twoSocketOperationsSourceDumped || !checks.gems.transferGuardRecorded) fail.push('gems');

const jsonFiles = [];
function collectJson(dir) {
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) collectJson(full);
    else if (entry.isFile() && entry.name.endsWith('.json')) jsonFiles.push(full);
  }
}
collectJson(RAW);
const invalidJson = [];
for (const file of jsonFiles) {
  try { JSON.parse(fs.readFileSync(file, 'utf8')); }
  catch (error) { invalidJson.push({ file: path.relative(ROOT, file), error: error.message }); }
}
const coverageManifest=dump('dump-coverage.json');
const rawDumpFileNames=jsonFiles.map(file=>path.relative(RAW,file).replace(/\\/g,'/')).sort();
checks.jsonFiles = { count: jsonFiles.length, invalidCount: invalidJson.length, invalidJson, inventoryCount:coverageManifest.artifactInventory?.count??0, inventoryMatches:JSON.stringify(rawDumpFileNames)===JSON.stringify([...(coverageManifest.artifactInventory?.files??[])].sort()) };
if (invalidJson.length||!checks.jsonFiles.inventoryMatches||checks.jsonFiles.inventoryCount!==jsonFiles.length) fail.push('jsonFiles');

console.log(JSON.stringify({ checks, fail }, null, 2));
if (fail.length) process.exitCode = 1;

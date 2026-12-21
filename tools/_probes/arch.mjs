import { FS, MPQ } from '@wowserhq/stormjs';import fs from 'fs';
FS.mkdir('/m'); FS.mount(FS.filesystems.NODEFS,{root:(process.env.VLKT_ROOT || 'E:/VoLamKyTruyen') + ''},'/m');
const mpq = await MPQ.open('/m/VLKT v2.396.w3x','r');
const f=mpq.openFile('war3map.j');const j=Buffer.from(f.read()).toString('latin1');f.close();
const c=r=>(j.match(r)||[]).length;
const names=['GetLocalPlayer','TriggerSleepAction','PolledWait','ExecuteFunc','TriggerSyncStart','SyncStoredInteger','StoreInteger','InitGameCache','SaveGameCache','InitHashtable','SaveInteger','CreateMultiboard','CreateLeaderboard','DialogCreate','CreateTextTag','BlzCreateFrame','BlzGetFrameByName','BlzLoadTOCFile','BlzFrameSetText','Preload','PreloadGenEnd','DisplayTextToPlayer','CreateTimer','TimerStart','GetRandomInt','GetRandomReal','SetCameraField','UnitDamageTarget','IssuePointOrder','IssueTargetOrder','AddSpecialEffect','UnitAddAbility','TriggerRegisterPlayerChatEvent','TriggerRegisterAnyUnitEventBJ','TriggerRegisterPlayerUnitEvent','EnumItemsInRect','GroupEnumUnitsInRange','CreateItem','BlzSetUnitBaseDamage','BlzSetAbilityRealLevelField','StringHash','I2S','SubString'];
const out={};for(const n of names)out[n]=c(new RegExp('\\b'+n+'\\s*\\(','g'));console.log(out);
const chats=[...j.matchAll(/TriggerRegisterPlayerChatEvent\([^,]+,[^,]+,\s*"([^"]*)"/g)].map(m=>m[1]);console.log('chat cmds',[...new Set(chats)].slice(0,40));
mpq.close();

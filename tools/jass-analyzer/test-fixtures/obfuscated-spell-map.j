// Obfuscated-style fixture: one spell with a struct, timer and damage wrapper.
globals
integer Qa='A001'/*Fire Wave*/
integer FA=7
integer Kz=0
integer array Kr
integer Kc=0
unit array Ku
unit array Kt
integer array Kn
integer array Ix
timer array Km
integer Zg=$41303032
string Xs="Qd"
endglobals
function Wd takes unit a,unit b,real c returns nothing
call UnitDamageTarget(a,b,c,true,false,ATTACK_TYPE_HERO,DAMAGE_TYPE_NORMAL,null)
endfunction
function Hx takes unit a,integer b returns nothing
local player p=GetOwningPlayer(a)
call UnitAddAbility(a,b)
call SetPlayerAbilityAvailable(p,b,false)
set p=null
endfunction
function Al takes nothing returns integer
local integer this=Kz
if this!=0 then
set Kz=Kr[this]
else
set Kc=Kc+1
set this=Kc
endif
set Kr[this]=-1
return this
endfunction
function Fr takes integer this returns nothing
set Kr[this]=Kz
set Kz=this
endfunction
function Tk takes nothing returns nothing
local integer i=0
local integer d=1
loop
exitwhen i>8
if Km[i]==GetExpiredTimer() then
set d=i
endif
set i=i+1
endloop
call Wd(Ku[d],Kt[d],50.*GetUnitAbilityLevel(Ku[d],Qa))
set Kn[d]=Kn[d]-1
if Kn[d]<=0 then
call PauseTimer(Km[d])
call Fr(d)
endif
endfunction
function Hc takes nothing returns boolean
local integer d=Al()
set Ku[d]=GetTriggerUnit()
set Kt[d]=GetSpellTargetUnit()
set Kn[d]=3
set Ix[$FA]=FA
set Km[d]=CreateTimer()
call TimerStart(Km[d],1.,true,function Tk)
return false
endfunction
function Cn takes nothing returns boolean
return GetSpellAbilityId()==Qa and Hc()
endfunction
function Qd takes nothing returns nothing
local trigger t=CreateTrigger()
call TriggerRegisterAnyUnitEventBJ(t,EVENT_PLAYER_UNIT_SPELL_EFFECT)
call TriggerAddCondition(t,Condition(function Cn))
set t=null
endfunction
function main takes nothing returns nothing
call ExecuteFunc("Qd")
endfunction

$ErrorActionPreference = 'Stop'
$root = 'E:\VoLamKyTruyen'
Set-Location $root

function Invoke-Checked([string]$Command, [string[]]$Arguments) {
  & $Command @Arguments
  if ($LASTEXITCODE -ne 0) { throw "$Command $($Arguments -join ' ') failed with exit code $LASTEXITCODE" }
}

Invoke-Checked 'node' @('tools/script-analysis/extract-rpg-tables.mjs')
Invoke-Checked 'node' @('tools/script-analysis/export-decoded-tables.mjs')
Invoke-Checked 'python' @('tools/extract/extract-npc-catalog.py', '--dump-raw')
Invoke-Checked 'node' @('tools/extract/src/list-boss-skill-functions.mjs')
Invoke-Checked 'node' @('tools/script-analysis/dump-jass-systems.mjs')
Invoke-Checked 'node' @('tools/script-analysis/dump-jass-function-source.mjs')
Invoke-Checked 'node' @('tools/script-analysis/dump-trigger-handler-source.mjs')
Invoke-Checked 'node' @('tools/script-analysis/dump-trigger-callgraphs.mjs')
Invoke-Checked 'node' @('tools/script-analysis/dump-executefunc-dispatch.mjs')
Invoke-Checked 'node' @('tools/script-analysis/audit-jass-function-reachability.mjs')
Invoke-Checked 'node' @('tools/extract/src/dump-boss-skill-sources.mjs')
Invoke-Checked 'node' @('tools/extract/src/dump-boss-skill-facts.mjs')
Invoke-Checked 'node' @('tools/extract/src/dump-boss-skill-callgraphs.mjs')
Invoke-Checked 'node' @('tools/script-analysis/dump-progression-formulas.mjs')
Invoke-Checked 'node' @('tools/script-analysis/dump-kim-xa-upgrades.mjs')
Invoke-Checked 'node' @('tools/script-analysis/dump-shop-recipes.mjs')
Invoke-Checked 'node' @('tools/script-analysis/dump-crafting-materials.mjs')
Invoke-Checked 'node' @('tools/script-analysis/dump-item-reward-sites.mjs')
Invoke-Checked 'node' @('tools/script-analysis/dump-dungeon-system-source.mjs')
Invoke-Checked 'node' @('tools/script-analysis/dump-equipment-trigger-paths.mjs')
Invoke-Checked 'node' @('tools/script-analysis/dump-gem-system.mjs')
Invoke-Checked 'node' @('tools/script-analysis/dump-meridian-system.mjs')
Invoke-Checked 'node' @('tools/script-analysis/dump-meridian-node-effects.mjs')
Invoke-Checked 'node' @('tools/script-analysis/dump-sect-mastery-abilities.mjs')
Invoke-Checked 'node' @('tools/script-analysis/dump-quest-catalog.mjs')
Invoke-Checked 'node' @('tools/script-analysis/dump-repeatable-quests.mjs')
Invoke-Checked 'node' @('tools/script-analysis/dump-quest-callgraphs.mjs')
Invoke-Checked 'node' @('tools/script-analysis/dump-mob-catalog.mjs')
Invoke-Checked 'node' @('tools/script-analysis/write-dump-coverage.mjs')
Invoke-Checked 'node' @('tools/script-analysis/validate-rpg-dumps.mjs')

Write-Output 'All raw dump extractors and validators completed.'

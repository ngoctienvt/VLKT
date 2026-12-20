. ./tools/scripts/godot-path.ps1
$env:VLKT_PORT=18777
if(netstat -ano | sls ':18777\s'){throw 'Port busy'}
$dir="$pwd\plans\reports"
function LaunchChest($role){$p=Start-Process -WindowStyle Hidden -FilePath $env:VLKT_GODOT -ArgumentList "--headless --path game --log-file $dir\chest-$role.log -- chest-smoke $role" -PassThru; Write-Host "$role $($p.Id)"; $p}
$s=LaunchChest server
Start-Sleep 5
$c=LaunchChest client
$s.WaitForExit();$c.WaitForExit();"exit $($s.ExitCode) $($c.ExitCode)"; rg 'ChestSmoke|ERROR|WARNING|Resource chest' "$dir\chest-server.log" "$dir\chest-client.log" | select -first 16

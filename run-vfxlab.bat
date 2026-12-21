@echo off
chcp 65001 >nul
cd /d "%~dp0"
set "GODOT=%~dp0Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
if not exist "%GODOT%" set "GODOT=%~dp0..\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
if not exist "%GODOT%" (echo [LOI] Khong tim thay Godot 4.7.2 mono trong thu muc du an hoac thu muc cha & pause & exit /b 1)
if exist "%~dp0..\_tools\dotnet\dotnet.exe" (set "DOTNET_ROOT=%~dp0..\_tools\dotnet" & set "PATH=%~dp0..\_tools\dotnet;%PATH%" & set "DOTNET_MULTILEVEL_LOOKUP=0")
where dotnet >nul 2>nul || (echo [LOI] Chua cai .NET SDK. Tai .NET 8 SDK tai https://dotnet.microsoft.com/download & pause & exit /b 1)
dotnet --list-sdks
echo === Build C# ===
dotnet build game\VLKT.csproj -c Debug > run-vfxlab.log 2>&1 || (type run-vfxlab.log & echo [LOI] Build that bai & pause & exit /b 1)
echo === Import tai nguyen (lan dau hoi lau) ===
"%GODOT%" --headless --path game --import >> run-vfxlab.log 2>&1
echo === Mo phong test VFX ===
"%GODOT%" --path game res://VfxLab.tscn --log-file "%~dp0vfxlab-run.log"
echo Phong test VFX da dong. Ma thoat: %ERRORLEVEL%
pause

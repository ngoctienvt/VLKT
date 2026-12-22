@echo off
rem Chay ban thu "the gioi lien mach": Bien Kinh, Thieu Lam va Nga My lien nhau, di bo qua lai khong can cong.
rem Ban thuong van chay bang run-vlkt.bat. Choi chung thi moi may deu phai mo bang file nay.
chcp 65001 >nul
cd /d "%~dp0"
set "ROOT=%~dp0.."
if not exist "%ROOT%\Godot_v4.7.2-stable_mono_win64" set "ROOT=%~dp0..\.."
set "GODOT=%ROOT%\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
if not exist "%GODOT%" (echo [LOI] Khong tim thay Godot: %GODOT% & pause & exit /b 1)
if exist "%ROOT%\_tools\dotnet\dotnet.exe" (set "DOTNET_ROOT=%ROOT%\_tools\dotnet" & set "PATH=%ROOT%\_tools\dotnet;%PATH%" & set "DOTNET_MULTILEVEL_LOOKUP=0")
where dotnet >nul 2>nul || (echo [LOI] Chua cai .NET SDK. Tai .NET 8 SDK tai https://dotnet.microsoft.com/download & pause & exit /b 1)
rem Dat trong thu muc con cua ban dang choi: dung chung data\raw, chep rieng saves de khong dung toi nhan vat that.
if not exist "data\raw\terrain.bin" if exist "..\data\raw\terrain.bin" (if not exist data mkdir data & mklink /J "data\raw" "%~dp0..\data\raw")
if not exist "data\raw\terrain.bin" (echo [LOI] Thieu data\raw & pause & exit /b 1)
if not exist "saves" if exist "..\saves" xcopy "..\saves" "saves\" /E /I /Q /Y >nul
echo === Build C# ===
dotnet build game\VLKT.csproj -c Debug > run-the-gioi-lien-mach.log 2>&1 || (type run-the-gioi-lien-mach.log & echo [LOI] Build that bai & pause & exit /b 1)
echo === Import tai nguyen (lan dau hoi lau) ===
"%GODOT%" --headless --path game --import >> run-the-gioi-lien-mach.log 2>&1
echo === Chay game ===
"%GODOT%" --path game --log-file "%~dp0game-run.log" -- the-gioi-lien-mach
echo Game da dong. Ma thoat: %ERRORLEVEL%
pause

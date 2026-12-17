@echo off
setlocal
cd /d "%~dp0"
where dotnet >nul 2>&1
if errorlevel 1 (
 echo Install the .NET 8 SDK or use the Crossover Motion HD menu in Unity 6000.0.24f1.
 pause
 exit /b 1
)
echo This will render up to 20.16 GB in MotionHD. Existing valid files are kept.
dotnet run -c Release --project Tools/Atelier/Atelier.csproj -- all MotionHD
if errorlevel 1 (
 echo Generation failed. Check the error above.
 pause
 exit /b 1
)
echo Ready. Open Boot.unity in Unity 6000.0.24f1.
pause

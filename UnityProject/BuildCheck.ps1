param([string]$Editor = "$env:ProgramFiles\Unity\Hub\Editor\6000.0.24f1\Editor\Unity.exe")
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath $Editor)) { throw "Unity 6000.0.24f1 not found at $Editor" }
if ((Get-Item -LiteralPath $Editor).VersionInfo.ProductVersion -notmatch '^6000\.0\.24(f1)?(\D|$)') {
    throw "Expected Unity 6000.0.24f1"
}
$logs = Join-Path $PSScriptRoot 'Logs'
New-Item -ItemType Directory -Force -Path $logs | Out-Null
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$buildLog = Join-Path $logs "Build-$stamp.log"
$testLog = Join-Path $logs "Smoke-$stamp.log"
$arguments = '-batchmode -quit -projectPath "{0}" -buildTarget Win64 -executeMethod BattleSpiritsCrossover.EditorTools.DuelChecks.BuildWindows -logFile "{1}"' -f $PSScriptRoot,$buildLog
$build = Start-Process -FilePath $Editor -ArgumentList $arguments -PassThru -Wait
if ($build.ExitCode -ne 0) { throw "Build failed. See $buildLog" }
$match = Select-String -LiteralPath $buildLog -Pattern 'Built (Builds/Windows-\d{8}-\d{6})' | Select-Object -Last 1
if (!$match) { throw "Missing build confirmation in $buildLog" }
$game = Join-Path $PSScriptRoot ($match.Matches[0].Groups[1].Value + '/Crossover.exe')
$arguments = '-clubSmoke -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "{0}"' -f $testLog
$run = Start-Process -FilePath $game -ArgumentList $arguments -PassThru
if (!$run.WaitForExit(300000)) { $run.Kill(); throw "Smoke timeout. See $testLog" }
if ($run.ExitCode -ne 0 -or !(Select-String -LiteralPath $testLog -SimpleMatch 'CLUB_SMOKE_PASS') -or
    (Select-String -LiteralPath $testLog -Pattern 'Exception:|Shader error|Missing Script|Compilation failed')) {
    throw "Smoke failed. See $testLog"
}
Write-Host "Passed. $game"
Write-Host "Logs: $buildLog and $testLog"

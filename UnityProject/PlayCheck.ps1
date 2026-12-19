param([string]$Editor)
$ErrorActionPreference = 'Stop'
$Editor = & "$PSScriptRoot\Tools\Tests\ResolveUnity.ps1" -Editor $Editor
Write-Host "Unity Editor: $Editor"
& "$PSScriptRoot\CheckCompilation.ps1" -Editor $Editor
$log = Join-Path $PSScriptRoot ("Logs/Play-{0}.log" -f (Get-Date -Format 'yyyyMMdd-HHmmss'))
$arguments = '-batchmode -clubSmoke -projectPath "{0}" -buildTarget Win64 -executeMethod BattleSpiritsCrossover.EditorTools.DuelChecks.SmokePlay -logFile "{1}"' -f $PSScriptRoot,$log
$play = Start-Process -FilePath $Editor -ArgumentList $arguments -PassThru
if (!$play.WaitForExit(900000)) { $play.Kill(); throw "Play timeout. See $log" }
if ($play.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch 'CLUB_SMOKE_PASS') -or
    (Select-String -LiteralPath $log -Pattern 'Exception:|Shader error|Missing Script|Compilation failed|error CS\d+')) {
    throw "Play failed. See $log"
}
Write-Host "Play Mode passed. See $log"
& "$PSScriptRoot\BuildCheck.ps1" -Editor $Editor

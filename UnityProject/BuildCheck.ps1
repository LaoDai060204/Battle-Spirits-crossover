param([string]$Editor, [switch]$VisualReview)
$ErrorActionPreference = 'Stop'
$Editor = & "$PSScriptRoot\Tools\Tests\ResolveUnity.ps1" -Editor $Editor
Write-Host "Unity Editor: $Editor"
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
if ($VisualReview) {
    $shots = Join-Path $logs "Visual-$stamp"
    New-Item -ItemType Directory -Path $shots -ErrorAction Stop | Out-Null
    $arguments = '-clubSmoke -clubVisuals "{0}" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile "{1}"' -f $shots,$testLog
}
$run = Start-Process -FilePath $game -ArgumentList $arguments -PassThru
if (!$run.WaitForExit(300000)) { $run.Kill(); throw "Smoke timeout. See $testLog" }
if ($run.ExitCode -ne 0 -or !(Select-String -LiteralPath $testLog -SimpleMatch 'CLUB_SMOKE_PASS') -or
    (Select-String -LiteralPath $testLog -Pattern 'Exception:|Shader error|Missing Script|Compilation failed')) {
    throw "Smoke failed. See $testLog"
}

if ($VisualReview) {
    foreach ($screen in 'Menu','DeckList','DeckEdit','DeckRails','Inspector','FreeBattle','Opening','Result','Customization','Shop','Pack','Field','FieldInspector','FieldGlossary') {
        $shot = Join-Path $shots "$screen.png"
        if (!(Test-Path -LiteralPath $shot -PathType Leaf) -or (Get-Item -LiteralPath $shot).Length -lt 100) { throw "Missing frame $shot" }
    }
    Write-Host "Visual review PNGs: $shots"
}
Write-Host "Passed. $game"
Write-Host "Logs: $buildLog and $testLog"

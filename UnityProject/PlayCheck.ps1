param([string]$Editor, [string]$LogPath, [switch]$VisualReview)
$ErrorActionPreference = 'Stop'
$code = $null
$timeout = $false
if ($LogPath) {
    $log = (Resolve-Path -LiteralPath $LogPath).ProviderPath
} else {
    $Editor = & "$PSScriptRoot\Tools\Tests\ResolveUnity.ps1" -Editor $Editor
    & "$PSScriptRoot\CheckCompilation.ps1" -Editor $Editor
    $log = Join-Path $PSScriptRoot ("Logs/Play-{0}.log" -f (Get-Date -Format 'yyyyMMdd-HHmmss'))
    $arguments = '-batchmode -clubSmoke -projectPath "{0}" -buildTarget Win64 -executeMethod BattleSpiritsCrossover.EditorTools.DuelChecks.SmokePlay -logFile "{1}"' -f $PSScriptRoot,$log
    $play = Start-Process -FilePath $Editor -ArgumentList $arguments -PassThru
    if (!$play.WaitForExit(900000)) {
        $timeout = $true
        $play.Kill()
        $play.WaitForExit()
    }
    $code = $play.ExitCode
    Write-Host "Unity Play exit code: $code"
}
if (!(Test-Path -LiteralPath $log -PathType Leaf)) { throw "Missing Play log at $log" }
$errors = 'Exception:|Shader error|Missing Script|Compilation failed|error CS\d+|BSC_SMOKE_FAILED'
$clues = "$errors|Fatal error|Aborting batchmode|another Unity instance|Assertion failed|UnityEngine.Debug:LogError|UnityEngine.Debug:LogAssertion|Error while|failed to initialize|Smoke timeout|StackOverflow|out of memory"
$last = Select-String -LiteralPath $log -Pattern '^(BSC_SMOKE_STAGE |SMOKE click |SMOKE victory|SMOKE defeat)' | Select-Object -Last 1
if ($last) { Write-Host "Last action: $($last.Line)" }
$pass = Select-String -LiteralPath $log -SimpleMatch 'CLUB_SMOKE_PASS' -Quiet
$failed = Select-String -LiteralPath $log -Pattern $errors -Quiet
Write-Host "CLUB_SMOKE_PASS found: $pass | Error pattern found: $failed | Timeout: $timeout"
if ($LogPath -or $timeout -or $code -ne 0 -or !$pass -or $failed) {
    Write-Host '--- Play diagnostics ---'
    $hits = @(Select-String -LiteralPath $log -Pattern $clues -Context 3,7)
    if ($hits.Count) {
        $hits | Select-Object -First 2 -Last 2 -Unique | ForEach-Object {
            Write-Host "Log line $($_.LineNumber)"
            $_.Context.PreContext | ForEach-Object { Write-Host $_ }
            Write-Host $_.Line
            $_.Context.PostContext | ForEach-Object { Write-Host $_ }
        }
    } else {
        Get-Content -LiteralPath $log -Tail 50 -Encoding UTF8 | ForEach-Object { Write-Host $_ }
    }
    if ($LogPath) {
        Write-Host 'Log inspection only. Original exit code unknown. No build launched.'
        return
    }
    throw "Play failed. See $log"
}
Write-Host "Play Mode passed. See $log"
& "$PSScriptRoot\BuildCheck.ps1" -Editor $Editor -VisualReview:$VisualReview

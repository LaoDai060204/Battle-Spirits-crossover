# Compile in the pinned Unity Editor, without Play Mode or a Windows executable.
param([string]$Editor, [string]$LogPath)
$ErrorActionPreference = 'Stop'
$exitCode = $null
if ($LogPath) {
    # Inspect a previous run without launching Unity or overwriting its log.
    $log = (Resolve-Path -LiteralPath $LogPath).ProviderPath
    if (!(Test-Path -LiteralPath $log -PathType Leaf)) { throw "Expected a log file at $log" }
} else {
    $Editor = & "$PSScriptRoot\Tools\Tests\ResolveUnity.ps1" -Editor $Editor
    Write-Host "Unity Editor: $Editor"
    $logs = Join-Path $PSScriptRoot 'Logs'
    New-Item -ItemType Directory -Path $logs -Force | Out-Null
    $log = Join-Path $logs ("Compilation-{0}.log" -f (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
    $arguments = '-batchmode -quit -projectPath "{0}" -buildTarget Win64 -executeMethod BattleSpiritsCrossover.EditorTools.DuelChecks.Run -logFile "{1}"' -f $PSScriptRoot,$log
    $process = Start-Process -FilePath $Editor -ArgumentList $arguments -Wait -PassThru
    if (!(Test-Path -LiteralPath $log)) { throw "No log generated. Unity exit code $($process.ExitCode)" }
    $exitCode = $process.ExitCode
}
$compiler = 'error CS\d+|Shader error in|Compilation failed|Scripts have compiler errors'
$issues = "$compiler|BSC_VALIDATION_FAILED|\w*Exception:|Aborting batchmode|Fatal error|another Unity instance|project is already open|error resolving packages|failed to resolve packages|no valid Unity Editor license|license.*(failed|invalid)|executeMethod.*failed"
$checked = $false
$finished = $false
$failed = $false
$stage = 'No stage recorded'
$details = @()
$tail = [System.Collections.Generic.Queue[string]]::new()
$lineNumber = 0
$through = 0
foreach ($line in [System.IO.File]::ReadLines($log)) {
    $lineNumber++
    if ($line -match 'BSC_STAGE (.+)') { $stage = $Matches[1] }
    if ($line -match 'BSC_ASSEMBLIES_OK \d+ scripts / Unity 6000\.0\.24f1') { $checked = $true }
    if ($line.Contains('Crossover validated 61 cards, six actors and 320 CPU matches.')) { $finished = $true }
    if ($line -match $compiler -or $line -match 'BSC_VALIDATION_FAILED') { $failed = $true }
    $entry = '{0} | {1}' -f $lineNumber, $line.Substring(0,[Math]::Min(800,$line.Length))
    $tail.Enqueue($entry)
    if ($tail.Count -gt 20) { [void]$tail.Dequeue() }
    if ($line -match $issues) { $through = $lineNumber + 4 }
    if ($lineNumber -le $through) {
        $details += $entry
        if ($details.Count -gt 40) { $details = $details[-40..-1] }
    }
}
if ($null -ne $exitCode) { Write-Host "Unity exit code: $exitCode" }
Write-Host "Last stage: $stage | Assemblies OK: $checked | Validation complete: $finished"
if (($null -ne $exitCode -and $exitCode -ne 0) -or $failed -or !$checked -or !$finished) {
    Write-Host '--- Unity diagnostics ---'
    if ($details.Count) { $details | ForEach-Object { Write-Host $_ } }
    else { $tail | ForEach-Object { Write-Host $_ } }
    if (!$lineNumber) { Write-Host 'Unity wrote an empty log.' }
    throw "Unity validation failed. See $log"
}
if ($LogPath) { Write-Host "Both validation markers found. Original exit code unknown. See $log" }
else { Write-Host "Unity Editor validation passed. See $log" }

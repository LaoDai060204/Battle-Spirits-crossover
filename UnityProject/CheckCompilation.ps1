# Compile in the pinned Unity Editor, without Play Mode or a Windows executable.
param([string]$Editor = "$env:ProgramFiles\Unity\Hub\Editor\6000.0.24f1\Editor\Unity.exe")
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath $Editor -PathType Leaf)) { throw "Unity 6000.0.24f1 not found at $Editor" }
if ((Get-Item -LiteralPath $Editor).VersionInfo.ProductVersion -notmatch '^6000\.0\.24(f1)?(\D|$)') {
    throw 'Expected Unity 6000.0.24f1'
}
$logs = Join-Path $PSScriptRoot 'Logs'
New-Item -ItemType Directory -Path $logs -Force | Out-Null
$log = Join-Path $logs ("Compilation-{0}.log" -f (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
$arguments = '-batchmode -quit -projectPath "{0}" -buildTarget Win64 -executeMethod BattleSpiritsCrossover.EditorTools.DuelChecks.Run -logFile "{1}"' -f $PSScriptRoot,$log
$process = Start-Process -FilePath $Editor -ArgumentList $arguments -Wait -PassThru
if (!(Test-Path -LiteralPath $log)) { throw "No log generated. Unity exit code $($process.ExitCode)" }
$failures = Select-String -LiteralPath $log -Pattern 'error CS\d+|Shader error in|Compilation failed|Scripts have compiler errors'
$checked = Select-String -LiteralPath $log -Pattern 'BSC_ASSEMBLIES_OK \d+ scripts / Unity 6000\.0\.24f1'
$finished = Select-String -LiteralPath $log -SimpleMatch 'Crossover validated 61 cards, six actors and 320 CPU matches.'
if ($process.ExitCode -ne 0 -or $failures -or !$checked -or !$finished) {
    $failures | Select-Object -First 30 | ForEach-Object { Write-Host $_.Line }
    throw "Unity validation failed. See $log"
}
Write-Host "Unity Editor validation passed. See $log"

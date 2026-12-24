param([string]$Editor)
$ErrorActionPreference = 'Stop'
$Editor = & "$PSScriptRoot\ResolveUnity.ps1" -Editor $Editor
Write-Host "Unity Editor: $Editor"
$root = (Resolve-Path "$PSScriptRoot\..\..").Path
if (!(Test-Path -LiteralPath $Editor)) { throw "Unity 6000.0.24f1 not found at $Editor" }
$log = Join-Path $root "Logs\VerifyUnity.log"
New-Item -ItemType Directory -Force -Path (Split-Path $log) | Out-Null
$arguments = @("-batchmode","-quit","-projectPath",('"' + $root + '"'),"-executeMethod",
    "BattleSpiritsCrossover.EditorTools.PresentationInstaller.Verify","-logFile",('"' + $log + '"'))
$run = Start-Process -FilePath $Editor -ArgumentList $arguments -Wait -PassThru
if ($run.ExitCode -ne 0 -or !(Test-Path $log) -or
    !(Select-String -Path $log -SimpleMatch "BSC_CONTENT_OK 6000.0.24f1" -Quiet)) {
    if (Test-Path $log) { Get-Content $log -Tail 60 }
    throw "Unity verification failed. See $log"
}
Write-Output "Unity 6000.0.24f1 and Addressables verified. See $log"

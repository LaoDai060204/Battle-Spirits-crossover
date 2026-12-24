# Windows PowerShell 5.1 and PowerShell 7. Return only the resolved executable on stdout.
param([string]$Editor)
$ErrorActionPreference = 'Stop'
$version = '6000.0.24f1'

function Find-PinnedUnity([string]$Candidate) {
    if ([string]::IsNullOrWhiteSpace($Candidate)) { return }
    $Candidate = [Environment]::ExpandEnvironmentVariables($Candidate.Trim().Trim('"'))
    foreach ($path in @($Candidate, "$Candidate\Unity.exe", "$Candidate\Editor\Unity.exe",
                        "$Candidate\$version\Editor\Unity.exe")) {
        if (!(Test-Path -LiteralPath $path -PathType Leaf -ErrorAction SilentlyContinue)) { continue }
        $file = Get-Item -LiteralPath $path
        if ($file.Name -ne 'Unity.exe') { continue }
        $product = [string]$file.VersionInfo.ProductVersion
        # Some Windows resources only expose a numeric build. VersionGuard checks
        # Application.unityVersion again inside the Editor before validation.
        if ($product -match '^6000\.0\.24f1(?![0-9A-Za-z])' -or
            $product -match '^6000\.0\.24(?:\.\d+)?(?:\s|$)') {
            return $file.FullName
        }
    }
}

if (!$Editor) { $Editor = $env:BSC_UNITY_EDITOR }
if ($Editor) {
    $resolved = Find-PinnedUnity $Editor
    if (!$resolved) { throw "Expected Unity $version at '$Editor'. Pass -Editor with the full path to Unity.exe." }
    return $resolved
}

$candidates = @("$env:ProgramFiles\Unity\Hub\Editor")
$hub = Join-Path $env:APPDATA 'UnityHub'
foreach ($name in 'secondaryInstallPath.json','editors.json') {
    $config = Join-Path $hub $name
    if (!(Test-Path -LiteralPath $config -PathType Leaf)) { continue }
    try {
        $data = Get-Content -LiteralPath $config -Raw -Encoding UTF8 | ConvertFrom-Json
        if ($data -is [string]) { $candidates += $data; continue }
        foreach ($entry in @($data,$data.data,$data.editors,$data.$version)) {
            foreach ($item in $entry) {
                if (!$item) { continue }
                $candidates += @($item.location,$item.path,$item.installPath,$item.executablePath)
                foreach ($property in $item.PSObject.Properties) {
                    if ($property.Name -match '^[A-Za-z]:\\') { $candidates += $property.Name }
                    if ($property.Value.version -eq $version) {
                        $candidates += @($property.Value.location,$property.Value.path)
                    }
                }
            }
        }
    } catch { Write-Verbose "Ignoring unreadable Unity Hub file $config" }
}
foreach ($key in 'HKCU:\Software\Unity Technologies\Installer\Unity',
                 'HKLM:\Software\Unity Technologies\Installer\Unity') {
    $install = Get-ItemProperty -LiteralPath $key -ErrorAction SilentlyContinue
    if ($install) { $candidates += @($install.Location,$install.InstallLocation) }
}
foreach ($disk in [System.IO.DriveInfo]::GetDrives()) {
    if ($disk.DriveType -ne 'Fixed' -or !$disk.IsReady) { continue }
    foreach ($dir in 'Unity\Hub\Editor','Program Files\Unity\Hub\Editor','Unity','Unity Hub\Editor','Unity\Editor','Unity Editors') {
        $candidates += Join-Path $disk.Name $dir
    }
}
foreach ($candidate in $candidates) {
    if ($candidate -isnot [string] -or $candidate -notmatch '^[A-Za-z]:\\') { continue }
    $resolved = Find-PinnedUnity $candidate
    if ($resolved) { return $resolved }
}
throw "Unity $version was not detected. In Unity Hub > Installs, locate $version and choose Show in Explorer. Run .\PlayCheck.ps1 -Editor 'FULL_PATH_TO_Editor\Unity.exe'."

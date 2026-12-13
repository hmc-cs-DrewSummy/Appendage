# Shared paths and helpers for setup.ps1 and verify.ps1. Dot-source it; don't run it directly.
# Keep this file ASCII-only: Windows PowerShell 5.1 misreads non-ASCII .ps1 files saved without a BOM.

$ErrorActionPreference = 'Continue'

$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path

# Unity stores Editor preferences in the registry. The _h suffix is a hash of the name,
# so it is the same on every machine.
$UnityPrefsKey = 'HKCU:\Software\Unity Technologies\Unity Editor 5.x'
$ScriptEditorPref = 'kScriptsDefaultApp_h2657262712'
$ScriptEditorArgsPref = 'kScriptEditorArgs_h3494240999'

# The Unity window layout for this project. The repo keeps a shared copy; Unity reads the one in UserSettings.
$LayoutRepoFile = Join-Path $PSScriptRoot 'Unity\default-6000.dwlt'
$LayoutProjectFile = Join-Path $RepoRoot 'UserSettings\Layouts\default-6000.dwlt'

# Unity Hub is either a classic install or a Microsoft Store (MSIX) one, whose folder name holds a version.
function Find-UnityHub {
    $classic = Join-Path $env:ProgramFiles 'Unity Hub\Unity Hub.exe'
    if (Test-Path $classic) { return $classic }
    $package = Get-AppxPackage -Name 'UnityTechnologies.UnityHub' -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($package) {
        $exe = Join-Path $package.InstallLocation 'app\Unity Hub.exe'
        if (Test-Path $exe) { return $exe }
    }
    return $null
}

function Get-UnityVersion {
    $file = Join-Path $RepoRoot 'ProjectSettings\ProjectVersion.txt'
    (Select-String -Path $file -Pattern '^m_EditorVersion:\s*(\S+)').Matches[0].Groups[1].Value
}

function Get-UnityChangeset {
    $file = Join-Path $RepoRoot 'ProjectSettings\ProjectVersion.txt'
    (Select-String -Path $file -Pattern '^m_EditorVersionWithRevision:.*\((\w+)\)').Matches[0].Groups[1].Value
}

# Returns the Editor folder (the one holding Unity.exe) for a version, or $null.
function Find-UnityEditor([string]$Version) {
    $roots = @(Join-Path $env:ProgramFiles 'Unity\Hub\Editor')
    $secondary = Join-Path $env:APPDATA 'UnityHub\secondaryInstallPath.json'
    if (Test-Path $secondary) {
        $custom = Get-Content $secondary -Raw | ConvertFrom-Json
        if ($custom) { $roots += $custom }
    }
    foreach ($root in $roots) {
        $editor = Join-Path $root "$Version\Editor"
        if (Test-Path (Join-Path $editor 'Unity.exe')) { return $editor }
    }
    return $null
}

function Test-UnityRunning {
    [bool](Get-Process -Name 'Unity' -ErrorAction SilentlyContinue)
}

function Get-UnityPref([string]$Name) {
    $key = Get-Item $UnityPrefsKey -ErrorAction SilentlyContinue
    if (-not $key) { return $null }
    $value = $key.GetValue($Name)
    if ($value -is [byte[]]) { return [Text.Encoding]::UTF8.GetString($value).TrimEnd([char]0) }
    return $value
}

# Unity saves string preferences as null-terminated UTF-8 bytes.
function Set-UnityPref([string]$Name, [string]$Value) {
    if (-not (Test-Path $UnityPrefsKey)) { New-Item -Path $UnityPrefsKey -Force | Out-Null }
    $bytes = [Text.Encoding]::UTF8.GetBytes($Value + [char]0)
    Set-ItemProperty -Path $UnityPrefsKey -Name $Name -Value $bytes -Type Binary
}

function Get-VSCodeExe {
    $cmd = Get-Command code -ErrorAction SilentlyContinue
    if ($cmd) {
        $exe = Join-Path (Split-Path (Split-Path $cmd.Source)) 'Code.exe'
        if (Test-Path $exe) { return $exe }
    }
    foreach ($exe in @(
            (Join-Path $env:LOCALAPPDATA 'Programs\Microsoft VS Code\Code.exe'),
            (Join-Path $env:ProgramFiles 'Microsoft VS Code\Code.exe'))) {
        if (Test-Path $exe) { return $exe }
    }
    return $null
}

# The `code` command-line tool (code.cmd), even when it isn't on PATH.
function Get-VSCodeCli {
    $exe = Get-VSCodeExe
    if (-not $exe) { return $null }
    $cli = Join-Path (Split-Path $exe) 'bin\code.cmd'
    if (Test-Path $cli) { return $cli }
    return $null
}

function Get-RecommendedExtensions {
    $file = Join-Path $RepoRoot '.vscode\extensions.json'
    @((Get-Content $file -Raw | ConvertFrom-Json).recommendations | ForEach-Object { $_.ToLowerInvariant() })
}

function Get-InstalledExtensions {
    $cli = Get-VSCodeCli
    if (-not $cli) { return @() }
    @(& $cli --list-extensions 2>$null | ForEach-Object { $_.ToLowerInvariant() })
}

function ConvertTo-ComparablePath([string]$Path) {
    if (-not $Path) { return '' }
    ($Path -replace '\\', '/').Trim().ToLowerInvariant()
}

<#
.SYNOPSIS
    Sets this machine up to work on Appendage like the main machine, then runs verify.ps1.

.DESCRIPTION
    Safe to run again at any time. It does not install Git, Git LFS, Unity Hub or VS Code
    (verify.ps1 prints the install command for each); it configures them:
      - enables Git LFS and downloads the large files
      - points git at Unity's scene/prefab merge tool (stored in this clone's .git/config)
      - installs the VS Code extensions listed in .vscode/extensions.json
      - sets VS Code as Unity's script editor          (needs Unity closed)
      - installs the shared Unity window layout if this machine has none yet (needs Unity closed)

.PARAMETER InstallUnity
    Also download and install the project's Unity version through Unity Hub. Several GB.

.PARAMETER ForceLayout
    Replace this machine's Unity window layout with the shared copy in the repo.

.PARAMETER CaptureLayout
    Copy this machine's Unity window layout into the repo so other machines can use it,
    then stop. Commit Tools/Setup/Unity/default-6000.dwlt afterwards.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File Tools\Setup\setup.ps1
#>
[CmdletBinding()]
param(
    [switch]$InstallUnity,
    [switch]$ForceLayout,
    [switch]$CaptureLayout
)

. (Join-Path $PSScriptRoot 'common.ps1')

function Write-Step([string]$Text) { Write-Host "`n== $Text" -ForegroundColor Cyan }
function Write-Skip([string]$Text) { Write-Host "   Skipped: $Text" -ForegroundColor Yellow }

if ($CaptureLayout) {
    if (-not (Test-Path $LayoutProjectFile)) { Write-Host "No layout found at $LayoutProjectFile"; exit 1 }
    Copy-Item $LayoutProjectFile $LayoutRepoFile -Force
    Write-Host "Copied this machine's layout to $LayoutRepoFile. Commit and push it to share it."
    exit 0
}

# ---------- Git LFS ----------
Write-Step 'Git LFS'
git lfs version 2>$null | Out-Null
if ($LASTEXITCODE -eq 0) {
    git lfs install | Out-Host
    git -C $RepoRoot lfs pull | Out-Host
}
else {
    Write-Skip 'Git LFS is not installed (winget install GitHub.GitLFS), then run this again'
}

# ---------- Unity Editor ----------
$unityVersion = Get-UnityVersion
$unityEditor = Find-UnityEditor $unityVersion
if (-not $unityEditor -and $InstallUnity) {
    Write-Step "Installing Unity $unityVersion through Unity Hub (this takes a while)"
    $unityHub = Find-UnityHub
    if ($unityHub) {
        & $unityHub -- --headless install --version $unityVersion --changeset (Get-UnityChangeset) | Out-Host
        $unityEditor = Find-UnityEditor $unityVersion
    }
    else {
        Write-Skip 'Unity Hub is not installed (winget install Unity.UnityHub)'
    }
}

# ---------- Unity scene merge tool ----------
Write-Step 'Unity scene merge tool'
if ($unityEditor) {
    $yamlMerge = (Join-Path $unityEditor 'Data\Tools\UnityYAMLMerge.exe') -replace '\\', '/'
    git -C $RepoRoot config --local merge.unityyamlmerge.name 'Unity SmartMerge (UnityYAMLMerge)'
    git -C $RepoRoot config --local merge.unityyamlmerge.driver "'$yamlMerge' merge -h -p --force %O %B %A %A"
    git -C $RepoRoot config --local merge.unityyamlmerge.recursive binary
    Write-Host "   Using $yamlMerge"
}
else {
    Write-Skip "Unity $unityVersion is not installed (run again with -InstallUnity)"
}

# ---------- VS Code extensions ----------
Write-Step 'VS Code extensions'
$codeCli = Get-VSCodeCli
if ($codeCli) {
    $installed = Get-InstalledExtensions
    foreach ($extension in Get-RecommendedExtensions) {
        if ($installed -contains $extension) { Write-Host "   $extension already installed" }
        else { & $codeCli --install-extension $extension | Out-Host }
    }
}
else {
    Write-Skip 'VS Code is not installed (winget install Microsoft.VisualStudioCode)'
}

# ---------- Unity preferences and layout ----------
Write-Step 'Unity preferences and window layout'
if (Test-UnityRunning) {
    Write-Skip 'Unity is open. Close it and run this again (Unity overwrites these settings when it quits)'
}
else {
    $codeExe = Get-VSCodeExe
    if ($codeExe) {
        Set-UnityPref $ScriptEditorPref ($codeExe -replace '\\', '/')
        Set-UnityPref $ScriptEditorArgsPref '$(File)'
        Write-Host '   Unity script editor set to VS Code'
    }

    if ($ForceLayout -or -not (Test-Path $LayoutProjectFile)) {
        New-Item -ItemType Directory -Force (Split-Path $LayoutProjectFile) | Out-Null
        Copy-Item $LayoutRepoFile $LayoutProjectFile -Force
        Write-Host '   Installed the shared window layout'
    }
    else {
        Write-Host '   Kept this machine''s window layout (use -ForceLayout to replace it)'
    }
}

# ---------- Check the result ----------
Write-Step 'Verifying'
& (Join-Path $PSScriptRoot 'verify.ps1')
exit $LASTEXITCODE

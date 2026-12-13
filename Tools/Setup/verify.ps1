<#
.SYNOPSIS
    Checks that this machine is set up to work on Appendage like the main machine. Changes nothing.

.DESCRIPTION
    Prints one line per check: PASS, FAIL (must fix), WARN (worth knowing) or TODO (a manual step
    a script can't check). Exits with 1 if anything FAILs, otherwise 0. setup.ps1 fixes most FAILs.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File Tools\Setup\verify.ps1
#>
[CmdletBinding()]
param()

. (Join-Path $PSScriptRoot 'common.ps1')

$results = New-Object System.Collections.Generic.List[object]
function Add-Result([string]$Status, [string]$Check, [string]$Detail) {
    $results.Add([pscustomobject]@{ Status = $Status; Check = $Check; Detail = $Detail })
}

# ---------- Git ----------
if (Get-Command git -ErrorAction SilentlyContinue) {
    Add-Result PASS 'Git' (git --version)

    $name = git config user.name
    $email = git config user.email
    if ($name -and $email) { Add-Result PASS 'Git identity' "Commits as $name" }
    else { Add-Result FAIL 'Git identity' 'Run: git config --global user.name "..." and git config --global user.email "..."' }

    $lfsVersion = git lfs version 2>$null
    if ($LASTEXITCODE -eq 0) {
        Add-Result PASS 'Git LFS installed' $lfsVersion

        if (git config --get filter.lfs.process) { Add-Result PASS 'Git LFS enabled' 'git lfs install has been run' }
        else { Add-Result FAIL 'Git LFS enabled' 'Run setup.ps1 (or: git lfs install)' }

        $pointers = @(git -C $RepoRoot lfs ls-files 2>$null | Where-Object { $_ -match '^\S+ - ' })
        if ($pointers.Count -eq 0) { Add-Result PASS 'Git LFS files' 'All large files are downloaded' }
        else { Add-Result FAIL 'Git LFS files' "$($pointers.Count) file(s) are only pointers. Run setup.ps1 (or: git lfs pull)" }
    }
    else {
        Add-Result FAIL 'Git LFS installed' 'Install it: winget install GitHub.GitLFS'
    }

    $driver = git -C $RepoRoot config --get merge.unityyamlmerge.driver
    if (-not $driver) { Add-Result FAIL 'Unity scene merge tool' 'Not configured. Run setup.ps1' }
    elseif ($driver -match "'([^']+)'" -and (Test-Path $Matches[1])) { Add-Result PASS 'Unity scene merge tool' $Matches[1] }
    else { Add-Result FAIL 'Unity scene merge tool' "Configured, but the program is missing: $driver. Run setup.ps1" }
}
else {
    Add-Result FAIL 'Git' 'Install it: winget install Git.Git'
}

# ---------- Unity ----------
$unityVersion = Get-UnityVersion

$unityHub = Find-UnityHub
if ($unityHub) { Add-Result PASS 'Unity Hub' $unityHub }
else { Add-Result FAIL 'Unity Hub' 'Install it: winget install Unity.UnityHub' }

$unityEditor = Find-UnityEditor $unityVersion
if ($unityEditor) { Add-Result PASS 'Unity Editor' "$unityVersion at $unityEditor" }
else { Add-Result FAIL 'Unity Editor' "Unity $unityVersion is not installed. Run setup.ps1 -InstallUnity, or install it from Unity Hub" }

$codeExe = Get-VSCodeExe
$scriptEditor = Get-UnityPref $ScriptEditorPref
if ($codeExe -and (ConvertTo-ComparablePath $scriptEditor) -eq (ConvertTo-ComparablePath $codeExe)) {
    Add-Result PASS 'Unity script editor' 'VS Code'
}
else {
    $current = if ($scriptEditor) { $scriptEditor } else { 'not set' }
    Add-Result FAIL 'Unity script editor' "Is '$current', should be VS Code. Run setup.ps1 with Unity closed"
}

if (-not (Test-Path $LayoutProjectFile)) {
    Add-Result FAIL 'Unity window layout' 'No layout for this project yet. Run setup.ps1 with Unity closed'
}
elseif ((Get-FileHash $LayoutProjectFile).Hash -eq (Get-FileHash $LayoutRepoFile).Hash) {
    Add-Result PASS 'Unity window layout' 'Matches the shared copy in the repo'
}
else {
    Add-Result WARN 'Unity window layout' 'Differs from the shared copy (normal after moving windows). Share yours: setup.ps1 -CaptureLayout. Take the shared one: setup.ps1 -ForceLayout'
}

# ---------- VS Code ----------
if ($codeExe) { Add-Result PASS 'VS Code' $codeExe }
else { Add-Result FAIL 'VS Code' 'Install it: winget install Microsoft.VisualStudioCode' }

if ($codeExe) {
    $installed = Get-InstalledExtensions
    foreach ($extension in Get-RecommendedExtensions) {
        if ($installed -contains $extension) { Add-Result PASS "Extension $extension" 'Installed' }
        else { Add-Result FAIL "Extension $extension" 'Missing. Run setup.ps1' }
    }
}

$sdks = if (Get-Command dotnet -ErrorAction SilentlyContinue) { @(dotnet --list-sdks 2>$null) } else { @() }
if ($sdks.Count -gt 0) { Add-Result PASS '.NET SDK' ($sdks[-1]) }
else { Add-Result WARN '.NET SDK' 'None on PATH. If C# code completion does not work in VS Code: winget install Microsoft.DotNet.SDK.10' }

Add-Result TODO 'VS Code Settings Sync' 'Personal VS Code settings sync through your account: Accounts menu (bottom left) > Backup and Sync Settings'

# ---------- Report ----------
$results | Format-Table -AutoSize -Wrap | Out-String -Width 220 | Write-Host

$failed = @($results | Where-Object Status -eq 'FAIL').Count
$warned = @($results | Where-Object Status -eq 'WARN').Count
if ($failed -gt 0) {
    Write-Host "$failed check(s) FAILED, $warned warning(s)." -ForegroundColor Red
    exit 1
}
Write-Host "All required checks passed ($warned warning(s))." -ForegroundColor Green
exit 0

---
name: setup-machine
description: Set up or check this machine for working on Appendage so it matches the developer's other machines (Unity version, Git LFS, merge tool, VS Code extensions, Unity script editor and layout). Use when the user types /setup-machine, says they're on a new or different machine, or asks whether this machine is set up the same.
---

# Set up and verify this machine

The scripts are in `Tools/Setup/`. Run them from the repo root with:

```
powershell -ExecutionPolicy Bypass -File Tools\Setup\verify.ps1
powershell -ExecutionPolicy Bypass -File Tools\Setup\setup.ps1 [-InstallUnity] [-ForceLayout]
```

`verify.ps1` changes nothing. `setup.ps1` is safe to re-run and ends by running `verify.ps1`.

## Steps

1. **Check first.** Run `verify.ps1` and read the table. If everything passes, report that and stop.

2. **Missing programs.** If Git, Git LFS, Unity Hub or VS Code FAIL as not installed, the scripts won't install them. Show the user the `winget install …` commands from the table and ask before running them. Re-run `verify.ps1` afterwards.

3. **Missing Unity Editor.** If the Unity Editor check FAILs, tell the user it's a download of several GB and ask before running `setup.ps1 -InstallUnity`. Unity Hub must be installed and signed in first; if the install fails, have them install the version from Unity Hub (Installs > Install Editor) instead.

4. **Close Unity.** The script editor and layout steps are skipped while Unity is open. If Unity is running, ask the user to close it before running setup.

5. **Run setup.** Run `setup.ps1` (with `-InstallUnity` only if agreed in step 3). Don't pass `-ForceLayout` unless the user wants the shared layout to replace this machine's.

6. **Report.** Show the final verify table in short form: what passed, anything still FAILing and why, and the WARN/TODO items.

7. **Manual steps a script can't do**, mention any that apply:
   - Sign in to Unity Hub and activate a license.
   - Turn on VS Code Settings Sync (Accounts menu > Backup and Sync Settings) with the same account as the other machine.
   - Open the project in Unity once. The first open rebuilds `Library/` and takes several minutes.
   - If Git identity FAILs, ask the user for the name and email to use; don't guess.

## Sharing a layout change

If the user rearranged Unity's windows and wants that layout on their other machines: with Unity closed, run `setup.ps1 -CaptureLayout`, then commit `Tools/Setup/Unity/default-6000.dwlt` (ask before committing or pushing).

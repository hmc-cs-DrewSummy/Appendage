# Appendage

Physics-driven 3D platformer in Unity 6 (URP, Input System, Cinemachine, PhysX): a rolling ball with a gimbaled appendage. Game ideas and the infrastructure plan are in [README.md](README.md). Current focus: the **single-player platforming** mode.

## Working with the developer

- **Explain before building.** For "what's the best way…" or design questions, answer and recommend; don't write code, create files or folders until they explicitly say to build it.
- They are learning Unity: explain Unity concepts plainly when they come up.
- Confirm before committing or pushing.

## Project layout

Everything we make lives in `Assets/_Project/`:

| Folder | Holds |
|---|---|
| `Scenes/` | `Boot`, `MainMenu`, `Sandbox` (test room), `Levels/World1/…` |
| `Scripts/` | `Player/`, `Level/` (+ `Hazards/`), `Run/`, `Progress/`, `UI/` |
| `Prefabs/` | `Player.prefab`, `Level/`, `Blocks/` (level-building kit), `UI/` |
| `Data/` | ScriptableObjects: `PlayerTuning`, `Levels/` (per-level info) |
| `Art/`, `Audio/` | Materials/Models/Textures, SFX/Music |
| `Physics/` | Physic Materials (ball, appendage, ground, ice…) |
| `Settings/` | URP assets, volume profiles, lighting, `InputSystem_Actions` |

Rules:
- Scenes, prefabs and ScriptableObject assets are created in the Unity Editor, never hand-written.
- Move or rename assets in the Unity Editor, or move the `.meta` file with them, or references break.
- Tools and scripts that are not game code go in `Tools/`.

## Two machines

The developer works on more than one Windows machine. The repo carries what makes them match:

- `Tools/Setup/verify.ps1`: read-only check, prints PASS/FAIL/WARN/TODO per item, exit code 1 on any FAIL.
- `Tools/Setup/setup.ps1`: fixes what it can, then runs verify. Flags: `-InstallUnity`, `-ForceLayout`, `-CaptureLayout`.
- `/setup-machine` (in `.claude/skills/`) walks through both.

Run them with `powershell -ExecutionPolicy Bypass -File Tools\Setup\<script>.ps1`.

What is synced where:
- Unity version, packages, project settings: git (`ProjectSettings/`, `Packages/`).
- VS Code workspace settings and extension list: git (`.vscode/`).
- Unity window layout: shared copy at `Tools/Setup/Unity/default-6000.dwlt`, installed by setup.
- Unity Editor preferences (script editor): Windows registry, set by setup.
- Personal VS Code settings (theme, keybindings, Claude panel position): VS Code Settings Sync, not git.
- Unity scene merge tool: per-clone git config, set by setup.

Habits: commit and push before switching machines, pull before starting, and don't edit the same scene on both machines without syncing in between.

`Library/`, `Temp/`, `Logs/` and `UserSettings/` are machine-local and not committed; Unity rebuilds `Library/` on first open.

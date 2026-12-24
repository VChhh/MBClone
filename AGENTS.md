# MBClone: instructions for all coding agents

Mount & Blade-style third-person battle prototype in Unity **6000.3.2f1** (URP, Input System, Cinemachine 3). This file is the single source of agent instructions. Codex reads it directly; `CLAUDE.md` imports it.

## Shared memory: read first, write last

Several agents (Codex, Claude, others) work here and share no private context. What they need to know lives in the repo:

| File | Holds |
| --- | --- |
| [Docs/Agents/STATUS.md](Docs/Agents/STATUS.md) | Current state, who is working on what, known issues, next steps |
| [Docs/Agents/memory/INDEX.md](Docs/Agents/memory/INDEX.md) | One line per durable fact or decision, linking to its file |

1. **Start:** read both files, then open the memory entries relevant to your task. Run `git status`; uncommitted changes may belong to another agent.
2. **Claim:** add a row to *Active work* in STATUS.md before editing, naming the files or area. Do not edit an area another agent has claimed; ask the user.
3. **Finish:** remove your row, update STATUS.md, and record any lasting, non-obvious lesson as a memory entry.

Rules for writing entries are in [Docs/Agents/README.md](Docs/Agents/README.md). Put project knowledge there, not in an agent's private memory.

## Layout

- `Assets/Skirmish/`: the game (`Briarwatch` namespace and asmdef). `Skirmish` owns the match and is a partial class across `Skirmish.cs`, `BattleRules.cs`, `Command.cs` and `Campaign.cs`. Most other classes are plain C# objects; `Fighter` is a MonoBehaviour and `Armory` a ScriptableObject. Architecture and balance values: [Docs/Skirmish.md](Docs/Skirmish.md).
- `Assets/Skirmish/Tests/`: Play Mode tests, which load the real `Briarwatch` scene.
- `Assets/Scripts/TerrainLoader/`: creates the terrain at runtime from a ScriptableObject in `Assets/Data/Terrains/`. In `Assembly-CSharp`, so `Briarwatch` code cannot reference it.
- `Assets/Scenes/`: `Briarwatch` (the game, first build scene), `TerrainShowcase`, `TestTerrainLoaderScene`.

## Conventions

- All gameplay time flows through `Skirmish.Simulate(dt)`. Do not read `Time.deltaTime` in gameplay classes; pause and the tests depend on this.
- No static match state, apart from the campaign slot to reopen. Restart reloads the scene. Dispose anything created at runtime (`Models`, `BattleInput`).
- Gameplay must not depend on the procedural meshes in `FighterView`, `Steed` or `Battlefield`.
- Move, create and delete assets together with their `.meta` files, and never change an existing GUID.
- Do not edit `Library/`, `Temp/`, `Logs/`, `UserSettings/` or generated `*.csproj` files.
- Tests that save a campaign must point `Chronicle.Folder` at a temporary folder, and reset it to null, so they never touch a player's saves.
- Changing a balance value means updating `Docs/Skirmish.md` and the tests that assert it.

## Verify

Run the Play Mode suite after any gameplay change. The batch command is in [Docs/Playtesting.md](Docs/Playtesting.md). Unity allows one instance per project folder, so if the Editor or another agent has this one open, test a copy of `Assets`, `Packages`, `ProjectSettings` and `Library` in a temporary folder. Never kill a Unity process you did not start.

**Do not build the player until the user tells you to** (user decision, 2026-12-23). Running the tests is still expected.

Report what you actually ran. In STATUS.md, give the date, agent and result, and keep "reported by" separate from "verified by".

## Git

Commit or push only when the user asks. Stage your own files by name rather than with `git add -A`.

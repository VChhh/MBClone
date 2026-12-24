---
type: gotcha
updated: 2026-12-23
by: claude
---

# A Windows build rewrites five settings files that should not be committed

Build only when the user asks for it.

After a player build, Unity leaves changes in `Assets/Settings/PC_RPAsset.asset`, `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset`, and `GraphicsSettings.asset`, `ProjectSettings.asset` and `UnityConnectSettings.asset` in `ProjectSettings/`. The last one turns on Unity's online services.

The simplest way to avoid this is to build from a temporary copy of `Assets`, `Packages`, `ProjectSettings` and `Library`, with the output path set to this project's `Builds/` folder.

If you build in place, first check that these files have no intended changes. Afterwards, restore them to how they were, and run `git status` to confirm. `Builds/` is ignored by git.

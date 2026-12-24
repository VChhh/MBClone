---
type: gotcha
updated: 2026-12-23
by: claude
---

# A Windows build rewrites five settings files that should not be committed

After a player build, Unity leaves changes in `Assets/Settings/PC_RPAsset.asset`, `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset`, and `GraphicsSettings.asset`, `ProjectSettings.asset` and `UnityConnectSettings.asset` in `ProjectSettings/`. The last one turns on Unity's online services.

Before building, check that these files have no intended changes. Afterwards, restore them to how they were, and run `git status` to confirm. `Builds/` is ignored by git.

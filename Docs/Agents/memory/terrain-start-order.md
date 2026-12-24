---
type: gotcha
updated: 2026-12-23
by: claude
---

# Skirmish depends on TerrainLoader having run first

`TerrainLoader.Start` creates the terrain, and `Skirmish.Start` needs `Terrain.activeTerrain`. The order is guaranteed only by `[DefaultExecutionOrder(100)]` on `Skirmish`. If it breaks, `Skirmish` logs "requires a loaded terrain" and disables itself. Keep the attribute, and do not make terrain loading asynchronous without replacing it.

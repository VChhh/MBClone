---
type: gotcha
updated: 2026-12-23
by: claude
---

# SampleScene was renamed to TerrainShowcase, not lost

Git shows `SampleScene.unity` as deleted and `TerrainShowcase.unity` as new, but both use GUID `99c9720ab356a0642a771bea13969a05`. Commit the deletion and the new scene, with their `.meta` files, together. Do not restore `SampleScene`: two assets would then share a GUID.

---
type: constraint
updated: 2026-12-23
by: claude
---

# New obstacles must go through Battlefield.Prepare, or soldiers will not avoid them

Soldiers route around only what is in the `walls` list in `Fortifications.cs`. Its local `Wall` helper adds the collider, the line-of-sight check and the NavMesh hole together. An object placed in the scene or created elsewhere gets none of these. With no walls there is no NavMesh, and soldiers steer straight at their target.

The siege gate must stay the last wall added: `Batter` opens the route by removing the last entry.

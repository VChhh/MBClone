---
type: decision
updated: 2026-12-23
by: claude
---

# Aiming and projectile hits share explicit bounds, not physics colliders

`Projectiles.Trace` tests hand-built bounds for fighters and ignores their colliders. Codex introduced this after a test caught an arrow passing through a newly spawned target whose collider had not yet had a physics step (see `Docs/Playtesting.md`). If fighter size changes in `Fighter.Setup` or `Fighter.Mount`, update the sizes in `Trace` too.

`Trace` also skips anyone whose centre is behind the ray's origin, and `AimPoint` moves the camera ray's origin level with the shooter. Both are needed: without them, an enemy between the shoulder camera and the captain draws the shot backward, or sets off a fireball at launch. `ShotsIgnoreEnemiesBehindTheCaptain` covers this.

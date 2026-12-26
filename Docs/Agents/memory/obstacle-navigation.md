---
type: constraint
updated: 2026-12-25
by: codex
---

# New obstacles must go through Battlefield.Prepare, or soldiers will not avoid them

Soldiers route around only what is in the `walls` list in `Fortifications.cs`. Its local `Wall` helper adds the collider, the line-of-sight check and the NavMesh hole together. An object placed in the scene or created elsewhere gets none of these. With no walls there is no NavMesh, and soldiers steer straight at their target.

`walls` changes during a battle: the gate, the old stretch of wall and walls of ice are all removed by their own bounds. Never remove an entry by its position in the list. After changing it, call `Bake`.

Ask `Field.Closed` whether people can walk in, not `GateHP`: a breach opens the wall while the gate still stands.

The great hall is a room 60 m above the field. `EnterHall` replaces the walls, and `Bake` then uses the height of its floor.

A town street uses the same floor lift. Its `streetFight` flag affects height sampling, navigation and gate checks. Keep `indoors` false so that weather, the camera and spells have open sky. Use `InLastStand` for rules shared by the street and hall, including waiting reserves, wall interactions and victory. `ReserveStreet` steps deployed defenders out without changing the roster. Do not spawn replacements when they come back in.

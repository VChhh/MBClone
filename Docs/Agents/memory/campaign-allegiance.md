---
type: gotcha
updated: 2026-12-24
by: claude
---

# The player may not serve Tide, so never write House.Tide for "the player's side"

Use `Marches.side`, `Home`, `Safe`, `Welcome` and `Hostile(house)`, and `Enemy(lord)` for a person, because a spouse is never an enemy. `Welcome` also turns a wanted captain away, even in their own house. `House.Free` is the player's own banner, and can own settlements.

- Change a settlement's owner only through `Marches.Change`. It also clears the fief, grant, governor and unfinished building. Setting `owner` directly leaves them behind.
- `House.Free` has no fixed color. Use `World.Shade(house)` on the map and `plan.livery` in battle.
- A captain may also be `unsworn`: `side` is then `House.Free` without a banner or land, and `employer` may name a paying house. Use `Ally(house)` and `Shielded` for places that count as friendly, and `Ruler` before offering anything that needs a throne.
- `House.Tide` belongs only in the Tide story (`Tales.cs`), which waits while the player serves someone else.
- New save fields need a default value. `JsonUtility` keeps it when an older save lacks the field. Check arrays and indexes in `Sound()` or the methods it calls: `Stocked`, `Governed`, `Bound` and `Known`.
- `RealmTests.Act` makes one random decision, for `RandomCampaignsStaySound` and the translation test. Add new campaign actions to it.

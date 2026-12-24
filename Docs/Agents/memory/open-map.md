---
type: gotcha
updated: 2026-12-24
by: claude
---

# The company can be in open country, and old saves have only nine settlements

- `Marches.here` is the nearest settlement, not proof that the company is there. Check `afield` first; `Home`, `Welcome` and `Away()` already do.
- Use `Marches.Sites` for the number of settlements, never 9 or 15. `Grow()` extends every per-settlement array of an older save. A new array of that kind must be added to it, or old saves stop loading.
- `Marches()` calls `Settle()`, which puts lords and raider bands on the map. A save whose lords all stand at (0,0) is from the old map and is settled again.
- Person ids share one number line: notables 0 to 8 and 13 to 18, companions 9 to 12, lords from 100, landmarks from 200. Test for landmarks before lords, because both are above 100.
- Chance depends on `fate`, which is drawn for each new campaign and is 0 in tests. Use `Fortune` for the war between lords and `Chance` for what happens to the player. Before `fate`, every campaign had the same war.

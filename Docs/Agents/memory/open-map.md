---
type: gotcha
updated: 2026-12-24
by: claude
---

# The company can be in open country, and old saves have fewer settlements

- `Marches.here` is the nearest settlement, not proof that the company is there. Check `afield` first; `Home`, `Welcome` and `Away()` already do.
- Use `Marches.Sites` for the number of settlements, never a number: it has been 9, 15 and 24. `Grow()` extends every per-settlement array of an older save. A new array of that kind must be added to it, or old saves stop loading.
- `Marches()` calls `Settle()`, which puts lords and raider bands on the map. A save whose lords all stand at (0,0) is from the old map and is settled again.
- Not every keep counts for the stories. `Great(site)` is true for the three old ones, and `Town` and `Capital` answer similar questions.
- Person ids share one number line, and companions are split over two ranges of it. Use `Notables.Of(site)`, `Friend(companion)`, `Which(person)` and `Joins(person)` instead of adding numbers. Lords start at 100, landmarks at 200, mercenary captains at 250 and claimants at 270. Use `IsLord(who)`, because everything after the lords is above 100 too.
- Chance depends on `fate`, which is drawn for each new campaign and is 0 in tests. Use `Fortune` for the war between lords and `Chance` for what happens to the player. Before `fate`, every campaign had the same war.

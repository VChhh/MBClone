---
type: gotcha
updated: 2026-12-24
by: claude
---

# A lord in a battle or siege is busy, so ask before moving or meeting them

Battles between lords and sieges last (`Strife.cs`). Code that moves lords, finds enemies or counts helpers must respect that:

- `FightOf(lord)` is the battle a lord is in. Such a lord does not travel, cannot stop the player and does not join the player's battles, except in the battle the player joined (`Fray`).
- `SiegeOf(site)` is the siege of a place. The besiegers are ordinary lords standing at the site.
- Call `Conclude` or `Relieved` when the player settles a battle or siege. `Finish` does that already.
- `lords` can hold 9 to 13 entries, because companions may become lords (`Vassals.cs`). Loop over `lords.Length`, never over nine.
- Lords who follow orders have `called` above 0. Those riding with the player also have `follow` above 0.

Friendly lords never take keeps themselves, so that the campaign cannot finish without the player.

**Balance:** lords used to choose the weakest settlement, which was always a village, so sieges almost never happened (6 in 300 days). `ArmyPrize` and `LonePrize` in `Target` make towns and keeps worth it. With them, simulated wars had about 29 sieges in 300 days, a third of which succeeded, and about 60 settlements changed hands. No house was eliminated in ten wars. House Thorn ended weakest in most of them, with about 3 of 15 settlements.

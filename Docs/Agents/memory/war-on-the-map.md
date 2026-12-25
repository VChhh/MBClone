---
type: gotcha
updated: 2026-12-25
by: claude
---

# A lord in a battle or siege is busy, so ask before moving or meeting them

Battles between lords and sieges last (`Strife.cs`). Code that moves lords, finds enemies or counts helpers must respect that:

- `FightOf(lord)` is the battle a lord is in. Such a lord does not travel, cannot stop the player and does not join the player's battles, except in the battle the player joined (`Fray`).
- `SiegeOf(site)` is the siege of a place. The besiegers are ordinary lords standing at the site.
- Call `Conclude` or `Relieved` when the player settles a battle or siege. `Finish` does that already.
- `lords` holds 18 entries or more, because companions may become lords (`Vassals.cs`). In an old save a companion can stand between the first nine and the new ones, so never tell a lord by position. Loop over `lords.Length`.
- Lords who follow orders have `called` above 0. Those riding with the player also have `follow` above 0.

Friendly lords never take the three old keeps (`Great`) themselves, so that the campaign cannot finish without the player.

**Balance:** lords used to choose the weakest settlement, which was always a village, so sieges almost never happened (6 in 300 days). `ArmyPrize` and `LonePrize` in `Target` make towns and keeps worth it. With them, simulated wars had about 29 sieges in 300 days, a third of which succeeded, and about 60 settlements changed hands. No house was eliminated in ten wars.

With 18 lords and 24 settlements there are about 80 sieges and 67 changes in 300 days. Tide's corner is the easiest to hold. Two rules keep the houses closer together: `Desperate` gives more men to a house with little land, and `Devotion` lets lands that the player does not rule have bad years, whoever holds them. Without the second, the player's house never lost a town to a revolt and kept growing.

**Houses can end and lords can leave** (`Downfall.cs`, `Bonds.cs`). Check `Gone(house)` before using a house as an enemy, a giver of quests or a home for rebels, and `lord.gone` before using a lord. A lord who is gone keeps the place in `lords`, with `held` at 999. Send lords who change sides to the house that needs them most: with a random choice, Ash slowly gathered the lords of the others and Thorn shrank to 5 settlements.

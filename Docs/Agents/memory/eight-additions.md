---
type: reference
updated: 2026-12-25
by: codex
---

# Keep encounter choices, battle phases and campaign progress separate

An incoming lord uses `Marches.Confront` to start a new meeting. Withdrawing leaves it intact. Resetting the response during planning would allow repeated duel rewards. A saved ambush uses the ordinary lord or band plus `concealed`. Resolve `Operation.Waylay` to its original encounter before applying losses or rewards. The duel is a short part of a field battle, independent of arena `Goal.Duel`. No participant may die in that part.

For matching simulations use `SiegeProbe -siegeProbe -streetPairs` and `ChargeProbe -chargePairs`. The latter stages a known qualifying impact. Add `-fieldTrials` for an unhealed captain using movement and melee inputs. Riders then start in their usual ranks. Add `-rearRanks` as well to give the AI a clear run behind a line. An automatic charge after positioning and a forced contact answer different questions. Neither measures how often a human player can arrange a charge. [Playtesting](../../Playtesting.md) describes the second sample and the distinction between an idle captain left alone and victory. `-companyPreviews` renders the added English and Chinese screens alongside Play Mode tests.

For town transitions, an empty courtyard can still have a live street reserve. Test with the captain down on both sides. The cohort that held the wall is in roster order with high ranks first. Always taking the first infantry weakened one wing and removed the best fighters from the gate.

The campaign uses per-settlement militia terms and cooldowns, a single timed intrigue and a baseline for the chosen ambition. `Charted` repairs encounter, militia and plot fields. `Recorded` repairs ambition progress. Keep new counts in `Tally` and credit the actual event once. See [Skirmish](../../Skirmish.md) for numbers and [STATUS](../STATUS.md) for verification.

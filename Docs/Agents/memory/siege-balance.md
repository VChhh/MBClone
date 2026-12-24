---
type: gotcha
updated: 2026-12-23
by: claude
---

# Measure siege changes with SiegeProbe, because small rules decide the result

Even sieges were first won with almost no losses. The numbers for damage and health were not the cause. These were:

- Mangonel stones hit the defenders waiting behind a closed gate.
- Climbers went over the wall one at a time and died alone.
- Half the defenders turned their backs to walk to the courtyard marker once the gate broke.
- Every death cost the same morale at any army size, so large armies fled all at once.
- Archers on the wall died in 30 seconds and hurt nobody, which made walls useless to defenders. They now take 30% damage and shoot 1.6 times harder. At 40%, an even keep defence is lost instead of won.

After changing siege rules, soldier decisions or morale, run the `SiegeProbe` test with `-siegeProbe`. It prints losses and timing for three sieges and four keep defences. Add `-second` for sieges without engines and for open battles against the enemy commander. Compare both with the tables in [Playtesting.md](../../Playtesting.md).

A siege without engines is meant to need about twice the garrison's numbers. That is why engines and starving the garrison are worth the time.

`Skirmish.Stormers` says which side attacks the wall: the player's in `Goal.Siege`, the enemy in `Goal.Hold`. Siege code must use it instead of assuming `Company.Guard`.

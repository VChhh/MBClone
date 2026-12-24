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

After changing siege rules, soldier decisions or morale, run the `SiegeProbe` test with `-siegeProbe`. It prints losses and timing for three army sizes. Compare them with the table in [Playtesting.md](../../Playtesting.md).

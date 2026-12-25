---
type: gotcha
updated: 2026-12-24
by: claude
---

# Small differences decide large battles, so look for hidden asymmetries first

When fields and armies grew (gaps A and B), an idle captain lost every even battle of 25 or more a side, and won half of those with 12. The enemy commander and house arms looked guilty, but neither was the cause. Counting damage by role showed it: company mages carried Rime, which does less than half the damage of the enemy's Ember. That gap grows with every fallen soldier. Company mages now start with Ember.

What to know before changing battle values:

- `Skirmish.Grind` is the share of damage soldiers do to each other. Healing and wards must use `Worn` too, or two mages who heal each other never finish.
- Any range above 23 m keeps mages out of reach of their own spells. `Bowshot` therefore gives them 19 m.
- With slower fights, a rule that only counts heads in a ring ends before anybody falls. An open ring needs twice as many people as the enemy.
- The sergeants (`StandReady`) keep the company together until the first order. Without them everybody arrives alone.

**How to measure:** fight each size several times with different ground and houses, and stop at half a minute to compare damage by role for both sides. Temporarily switch single advantages off in a copy of the project.

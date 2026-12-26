---
type: gotcha
updated: 2026-12-25
by: codex
---

# Measure siege changes with SiegeProbe, because small rules decide the result

Even sieges were first won with almost no losses. The numbers for damage and health were not the cause. These were:

- Mangonel stones hit the defenders waiting behind a closed gate.
- Climbers went over the wall one at a time and died alone.
- Half the defenders turned their backs to walk to the courtyard marker once the gate broke.
- Every death cost the same morale at any army size, so large armies fled all at once.
- Archers on the wall died in 30 seconds and hurt nobody, which made walls useless to defenders. They now take 30% damage and shoot 1.6 times harder. At 40%, an even keep defence is lost instead of won.

- A storming party that waited for its archers to shoot first lost them to the wall. It now attacks at once.
- Replacing the whole ram crew pulled soldiers from the ladders and the breach. Only two replacements come now.

After changing siege rules, soldier decisions or morale, run the `SiegeProbe` test with `-siegeProbe`. It prints losses and timing for three sieges and four keep defences. Add `-second` for sieges without engines and for open battles against the enemy commander. Compare both with the tables in [Playtesting.md](../../Playtesting.md).

One run proves little: moving one soldier from one troop type to another can turn a win into a loss. Compare several slightly different armies before drawing a conclusion. Even seven can mislead: after field equipment was added, an even keep defence went from 5 wins in 7 to 1 in 7, but over 27 battles it was 14 against 10. Fight the same armies with the old and the new code.

The ballista made sieges clearly harder: 21 against 18 was won 10 times in 10 without it and 7 in 10 with it. The first version, faster and stronger, made them nearly hopeless. Slow it down before changing anything else if sieges feel too hard.

The great hall, stones and the old wall (2026-12-24) made both sides of an even siege slightly easier for the player: 7 wins of 7 instead of 5 when attacking, and 6 instead of 4 when defending. Seven battles each cannot rule out chance.

The older probes healed an idle captain every frame, even when nobody else could fight. This can keep a lost battle open forever. Standard probes now stop healing the last captain. Use `-healAlone` to compare historical figures or `-timeoutProbe` to watch damage during the final 15 seconds, then turn healing off. For a slow gate, check whether everyone outside has the `Cover` order without a clear shot. See [Playtesting.md](../../Playtesting.md).

People waiting outside the street or hall are `Away`: alive, but not `Present`. Any rule that asks whether a side is beaten must add `Waiting(team)`. Forgetting them once left a siege running forever with nobody left to fight.

A siege without engines is meant to need about twice the garrison's numbers. That is why engines and starving the garrison are worth the time.

`Skirmish.Stormers` says which side attacks the wall: the player's in `Goal.Siege`, the enemy in `Goal.Hold`. Siege code must use it instead of assuming `Company.Guard`.

During the mounted raid, extra guards and the resting garrison also use `Away`. The raid stores only fighters who were present when it began. Restoring everyone would spend the town's street reserve before the courtyard fight. Keep engine health on the existing objects and defer normal victory checks until the raid ends. Disabling the assault commander for the raid also prevents the full army from withdrawing because only five guards were visible. See [EngineRaid.cs](../../../Assets/Skirmish/EngineRaid.cs).

The stairs and a ladder top share a use key. Keep the ordinary leave-wall interaction near the stairs. Test `KeepsAreDefendedFromTheWall` alongside `LadderPushDropsClimbersAndCrewRaisesIt` and `AttackersCanRaiseAndClimbAgain`.

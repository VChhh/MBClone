# Briarwatch playtest guide

## Verification record

Version 2, 2026-12-23, Unity 6000.3.2f1. Checked by Claude in this repository after merging Codex's work. Results and dates are in [STATUS.md](Agents/STATUS.md). **Nobody has recorded a manual playthrough yet.**

Before the siege rework, a one-off probe ran Rout, Control, Defend and Siege on all three maps, plus a duel, with the captain idle and healed every step. Eleven of the thirteen finished within two minutes. The other two, the duel and Control in the orchard, ran for the full four minutes because nobody fought back. A 50 vs 50 battle averaged 0.9 ms per simulation step on the development PC, which excludes rendering.

After the siege rework, `SiegeProbe` ran three sieges with the captain idle and healed every step:

| Attackers vs defenders | Gate broken | Result | Attackers left |
| --- | --- | --- | --- |
| 6 vs 6 | 56 s | Unfinished after 240 s | The captain only |
| 21 vs 18 | 42 s | Won in 59 s | 17 |
| 47 vs 44 | 36 s | Won in 61 s | 24 |

## Automated checks

Use Unity 6000.3.2f1. Open **Window → General → Test Runner → PlayMode** and run the **Briarwatch.PlayMode** assembly. Each test loads the actual build scene. Save any unrelated scene edits before running the suite.

| Check | Expected behavior |
| --- | --- |
| InputActionsReachThePlayer | A temporary keyboard opens practice, moves forward, switches to the bow and pauses. A mouse click spends one arrow. |
| WalkAndStrikeDummyThenRestart | A distant swing misses. A close light strike lands once, a heavy strike finishes the target and restart creates a fresh encounter. |
| BowAndSpellHitAtRange | The arrow and fireball travel to the dummy and win practice. |
| ShotsIgnoreEnemiesBehindTheCaptain | Arrows and fireballs aimed forward do not hit a target standing between the camera and the captain. |
| MissesDoNotDamageAndSpellHasCooldown | Casting away from the dummy misses. A second cast during cooldown consumes no mana. |
| LightComboAlternatesAndResets | A rapid second cut reverses and a delayed cut returns to the first posture. |
| HorseOrdersPauseAndDefense | Checks team counts, friendly fire, blocking, orders, pause, mount movement, dismount and defeat. |
| SquadFightsAndMatchEnds | Soldiers acquire targets, shoot, damage opponents and finish an unattended battle. |
| VictoryRequiresLastRaider | One surviving raider prevents victory. |
| DuelChargeFeintAndManualParry | A held strike charges, a guard cancels it, a matching guard stops all damage and shields break. |
| WeaponAndArmorChoicesChangeCombat | Pike reach and thrust, plate armor by damage type, and extra damage while moving forward. |
| MountCanFallAndCannotBeRemounted | A killed horse throws its rider and cannot be ridden again. |
| FireControlAndRanksDoNotLeakIntoOtherGroups | Orders affect only the selected group. |
| SiegeGateOpensAPath | Archers stand on the wall. Attackers damage the gate. Breaking it opens the route. |
| LaddersCrossTheWall | The captain climbs over while the gate still stands. |
| ObstacleDetourAndReserveWave | Routes go around rocks. A reserve wave arrives after the first is defeated. |
| StarboltCanBeInterruptedThenCast | A hit breaks the cast at no mana cost. An uninterrupted cast wins practice. |
| HealingAndFrostWork | Mend restores health and Rime slows. |
| ResourcesAndOrdersReachTheField | Weapon data and sounds load. Formation settings apply. |
| CustomSettingsDoNotLeakIntoQuickPlay | A quick battle ignores earlier custom battle settings. |
| CampaignBattlesSurviveSavingAndReloading | Losses and rewards survive a save and reload. R pauses first, and leaving counts as a defeat. |
| CustomSettingsReturnAfterABattle | Custom battle choices survive a battle. Damaged settings files are repaired or ignored. |
| CampaignCompanyDeploysAsDrilled | The saved campaign formation is used in battle. |
| SettlementsCanBeWalkedAndLeft | In all nine settlements, villagers walk, every named person can be reached, nobody can be hurt, and leaving returns to the map on the same day. |
| ConversationsOpenFromTheStreet | E opens a conversation, choices are saved, and pause works during a visit. |
| HundredUnitDeployment | Fifty a side deploy inside the arena and move. |
| WorldTests (four checks) | Food and morale, travel and trade, sieges and diplomacy, and save files with backups. |
| TaleTests (five checks) | The story reaches all three endings. Contracts pay and expire. Saves from before the story still load. |
| SiegeProbe | Optional balance report. Pass `-siegeProbe` and look for `##` lines in the log. |
| Preview | Optional graphics test. Captures the menus, campaign, conversation, settlements, field, map, close combat, siege and lower quality. Restores the previous quality tier. |

The graphics test is skipped during normal runs. To include it, close the editor for this project and run this PowerShell block from the project root. The editor writes the results under Logs. The batch test needs a graphics device for the captures.

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.3.2f1\Editor\Unity.exe'
$root = (Get-Location).Path
New-Item -ItemType Directory -Path Logs -Force | Out-Null
$arguments = '-batchmode -projectPath "' + $root + '" -runTests -testPlatform PlayMode -battlePreviews -testResults "' + $root + '\Logs\PlayMode.xml" -logFile "' + $root + '\Logs\PlayMode.log"'
$run = Start-Process -FilePath $editor -ArgumentList $arguments -WindowStyle Hidden -PassThru
$run.WaitForExit()
$run.ExitCode
```

## Manual checks

1. Start in camp. Choose practice using the mouse. Equip the bow and zoom. Center the crosshair on the rings and fire. Look away and cast to confirm a miss. Switch to the sword and finish the target.
2. Return to camp. Start a battle and mount the nearby horse. Ride around the formation. Check that the camera tracks a turn, the horse responds when reversing and the rail marks the playable boundary.
3. Order a regroup. Check that distant allies close on the captain, then order a charge. Verify that the two uniform colors, health bars, incoming blows and mana cost are easy to read.
4. Pause with Escape. Confirm that HP, mana and position stay fixed. Resume. Finish the battle and replay after both a win and a loss. Watch for duplicate soldiers, UI or cameras.
5. Fight a duel with manual guard, set under **Custom battle**. Check that you can read each attack direction in time to block it.
6. Play a siege. Climb a ladder, fire the mangonel, and check that allies go through once the gate breaks. Note whether it feels too easy.
7. Start a campaign. Trade, hire, travel and fight. Close the game, reopen it and check that the slot kept your progress.
8. Visit a town, village and keep. Speak to the notable, trade, and leave. Follow the story as far as you can.
9. Listen to every sound and the three music loops. Check their volume against each other.
10. Record the platform, screen size, input device, win or loss, battle duration and any point where targeting or controls felt unclear. These checks assess gameplay feel beyond the automated assertions.

# Thirteen features • implementation and recovery

Requested 25 December 2026, Codex. The letters here refer to the proposal after the seven field and siege additions. **D** (general map reinforcements) and **F** (pursuit) are outside this request. J applies specifically to siege relief.

**Complete and verified in Play Mode.** All thirteen requested features are present in this working tree. See [results](../Playtesting.md#final-verification-on-25-december-2026) and [manual checks](../Playtesting.md#manual-checks-for-the-thirteen). The user requested verification, commit and push on 26 December. Player builds remain deferred.

## Resume here

1. Work in `D:\Unity\MBClone` on `briarwatch-v2`. Read AGENTS.md, HANDOVER.md, STATUS.md and memory/INDEX.md. Starting HEAD `a3c7fe7` already had substantial uncommitted work, including the eight and seven earlier additions. Preserve all changes. Follow the current Git and build instructions in AGENTS.md.
2. Read the last entry below, then inspect the listed files and `git status --short`. New files may be untracked. Match their code and tests against the table before resuming. Reuse existing assets and GUIDs. Reclaim the work in STATUS if interrupted after a row was released. Never overwrite another agent's work.
3. Advance one group at a time. Append a timestamped checkpoint after each change, including unfinished work, files and the next action. Distinguish code present from verified. Keep the mechanical rules and controls in [Skirmish](../Skirmish.md), verification in [Playtesting](../Playtesting.md) and the summary in [STATUS](STATUS.md).
4. Check for an active Unity test process and the latest XML before rerunning. Use the Unity 6000.3.2f1 Editor and the Play Mode command in Playtesting. Save tests use the existing isolated BattleTests fixture. Baseline `Logs/EightSevenFinal.xml` had 336 passes. Finish with `-companyPreviews -battlePreviews -siegeProbe -chargePairs`, review failures and rerun after fixes. Check whitespace, new metadata, links and branch. Never edit generated logs.

## Work order and acceptance checks

| Step | Feature | Acceptance check | State |
| --- | --- | --- | --- |
| 1B | Recover colors | A dropped standard can be recovered by a nearby ally or captain. Restore its local courage protection only once. | Verified |
| 1C | Weapon orders | Selected troops obey polearm, shield, sidearm, blunt or automatic preference using their carried kit. No free equipment. | Verified |
| 1E | Fighting withdrawal | Covering troops fight while the rest fall back. Let the captain escape. Account for the wounded, casualties and stragglers without a free win. | Verified |
| 2G | Battlements | Reach parapets from a ladder or stairs, move and fight archers there, reach tower positions, descend safely. Keep breach and street transitions working. | Verified |
| 2H | Assault assignments | Choose crews and routes for the ram, both ladders, tower and covering fire. Reassign after destruction. | Verified |
| 2I | Defensive lines | A large town has a playable inner gate and a final stand. Allow an orderly fallback with actual survivors. | Verified |
| 2J | Relief | A real nearby allied lord enters an active siege from outside. The besiegers fight on two fronts. Do not duplicate the lord or troops. | Verified |
| 3M | Veteran histories | Retain individual service, battles, kills and commanders across deployments and saves. Handle losses and roster changes. | Verified |
| 3A | Battlefield promotions | Recognize distinguished regulars by name, let the captain promote them into persistent companions and preserve their identity and gear. | Verified |
| 4K | Enlistment | Optional ordinary soldier service under a lord with issued kit, wages, orders and earned authority. Keep the same captain and existing saves. | Verified |
| 4L | Personal rivalries | Remember outcomes and treatment per lord. Rival behavior affects meetings, pursuit, challenges and reconciliation. | Verified |
| 4N | Deserter parties | Soldiers who leave become parties on the map with their old ranks and kit. Fight the actual group and resolve once. | Verified |
| 4O | Tournament championship | Town events count toward a seasonal ranking with returning competitors, a final and one prize. Persist progress. | Verified |

## Finding the implementation

The [real-scene tests](../../Assets/Skirmish/Tests/ThirteenTests.cs) below all start with `Thirteen`. Check the named test and current source before resuming. The menu tour also exercises the new pages and reads a temporary save between screens.

| Selection | Main source in Assets/Skirmish | Test suffix |
| --- | --- | --- |
| B C E | FieldCommand, Ranks, Command, BattleRules, Rounds and Camp | BannerRecovery, AllyRecoversColors, WeaponsFromKit, Withdrawal |
| G H | Battlements, Siege, Fighter and Command | BoardRampart, StairsAndTower, AssaultRoutes |
| I J | Relief, Street, Breach, Marches and Campaign | InnerGate, SiegeFinalLine, ReliefFromRoad |
| A M | ServiceRoll, Promotions, Recovery, Detached and Aftermath | VeteranOath, VeteranRankAndRecovery, FallenEliteKeepsIdentity |
| K | Service, Marches, Skirmish and Command | ServeInRanks |
| L | Realm, Challenge, Nobles and Atlas | PersonalGrudges |
| N | Deserters, Atlas, Detached, Rounds and Command | DesertersRetainKit |
| O | Championship, Contests and People | Championship |
| Pages and controls | ServiceRoll, Campaign, FieldCommand, MapView, Resources/Languages/zh.txt | Previews and the separate PageTests tour |

## Checkpoints

- 2026-12-25 17:58 local, Codex. Read project rules, confirmed the branch and recorded the claim. No code edits for these thirteen yet. Start with colors, orders and withdrawal in Ranks, Command, BattleInput and Rounds. Keep controls accessible, use the simulation clock and update English and Chinese help.
- 2026-12-25 17:59 local, Codex. First pass in FieldCommand.cs, Ranks, Command, Camp, Skirmish, Salvage and Rounds. Next add real-scene tests for dropped flags, equipment fallback, retreat and cover, then start battlements.
- 2026-12-25 18:02 local, Codex. FieldOrders menu, banner and withdrawal tests passed 3/3 in EightThirteenField.
- 2026-12-25 18:02 local, Codex. Battlements.cs, Fighter, Siege, Command, FieldCommand. Next finish inner gate and relief, then add siege tests. Check mounted dismount, melee and crew fallback.
- 2026-12-25 18:03 local, Codex. Relief.cs and Street/Breach, Marches and Campaign. Next test walking and combat on the wall, manual crew orders, gate traversal and late allied lord entry.
- 2026-12-25 18:20 local, Codex. EightThirteenSiege passed 17/18 including siege probe. Investigating the melee assertion on the walk in ThirteenBoardRampart. Use the real camera facing and rerun before marking G verified.
- 2026-12-25 18:21 local, Codex. Camera corrected in ThirteenTests. EightThirteenRampart passed 18/18 with -siegeProbe. Started AM in ServiceRoll, Recovery, Detached, Promotions, Campaign, Ledger, Aftermath and Skirmish. Next add Company access, bilingual UI and persistence tests.
- 2026-12-25 18:22 local, Codex. Company → Field book now exposes the roll and oath. Tests for identity, rank, injury, save/load and subsequent deployment are in ThirteenTests. Run the focused suite before K.
- 2026-12-25 18:24 local, Codex. EightThirteenRoll passed 15/15 including the oath, rank, save and recovery checks. Implemented initial N in Deserters, Atlas, Detached, Marches, MapView, Rounds, Campaign and Command. Verify the deserter band persists and fields its old equipment after adding K.
- 2026-12-25 18:25 local, Codex. Service.cs and ServicePage sign the same captain up for a day under a real friendly lord. Test orders, wages, return of kit and N deserter map fights. Next add personal rivalries and seasonal finals.
- 2026-12-25 18:27 local, Codex. Realm, Marches, Nobles, Challenge, Atlas, MapView, Field book and ThirteenPersonalGrudges cover victories, captures, mercy, humiliation and hostile pursuit. Next run focused tests and implement O.
- 2026-12-25 18:27 local, Codex. EightThirteenOrders passed 13/14 after resolving the existing Commission name. Service works. N failed because a nearby lord removed the deserter on the creation tick. Skip that sweep for their first day and disable automatic band recruitment for former soldiers. Retest with L.
- 2026-12-25 18:29 local, Codex. Championship, Contests, Marches, Ledger and ServiceRoll now track the seasonal table and final. PageTests tours all four Field book pages. Run Thirteen, tournament and both language checks before full verification.
- 2026-12-25 18:30 local, Codex. EightThirteenLord passed 32/32. EightThirteenCup passed 16/16 including the seasonal final, duplicate payout guard and Chinese page tour. Run the full suite, examine previews and improve edge cases before sign-off.
- 2026-12-25 18:31 local, Codex. Added continuous stair travel alongside the interact shortcut, registered recruitment dates and made known fallen soldiers take casualty priority over generic recruit losses. Also let independent captains sign up with non-hostile lords. Verify these after the regular full run, which began before the refinements.
- 2026-12-25 18:33 local, Codex. README, Skirmish and memory/readiness now describe the controls, rules and casualty handling. Full run in progress. Check the expanded preview flags and test results before closing STATUS.
- 2026-12-25 18:34 local, Codex. EightThirteenFull passed 336, skipped 12 optional and caught one Chinese literal-number pattern. Replaced the two literals with numeric placeholders. Kept arena betting visible when qualified, clear old flags and ladders on phase change, and retain named regulars in the street reserve pool. Retest the new cases and capture page previews.
- 2026-12-25 18:36 local, Codex. EightThirteenArt passed 27/29. At 180 degrees a tiny forward component prevented lateral motion at the stair head. Added a movement tolerance and a Chinese pattern for mixed Free folk. Reviewed the four Field book previews and enlarged Company. Corrected counter labels and widened deserter tags. Added tests for ally recovery and the attacking captain at the inner gate.
- 2026-12-25 18:38 local, Codex. EightThirteenEdges passed 29/30. The attacking test struck through the gate and cleared 16 defenders, leaving 12 still waiting. Updated it to fight all reserves, assert the queue is empty and verify actual victory. Added rendered checks for orders, ramparts and inner gate fallback.
- 2026-12-25 18:39 local, Codex. EightThirteenDetail passed 22/22. Reviewed thirteen-orders, thirteen-rampart and thirteen-inner. ReferenceComparison and Playtesting now document scope and manual checks. Beginning EightThirteenFinal with both preview flags, campaign film, siege probe and charge pairs. Wait for the XML before signing off.
- 2026-12-25 18:41 local, Codex. EightThirteenFinal is still running. Campaign film reached victory at 62.4 seconds with 56 seconds fighting. Reviewed the last frame. Both sets of 12 staged cavalry comparisons finished without timeouts. Removed two duplicate Chinese translation entries introduced in the order menu. Retest language and menus after this Editor exits. No gameplay changes since the expanded run started.
- 2026-12-25 18:45 local, Codex. Expanded EightThirteenFinal passed 354/354 in 326.3 seconds, zero skipped. The seven regular sieges ended in 84 to 114 simulated seconds. Next EightThirteenSecond runs all Thirteen tests, language, menus and the remaining six scenarios with -siegeProbe -second after the translation cleanup.
- 2026-12-25 18:46 local, Codex. EightThirteenSecond passed 23/23 after the duplicate translation cleanup. The six remaining trials ended in 63 to 157 simulated seconds. Both probe sets combined gave eight wins, five losses and no timeouts. Updated STATUS, Playtesting, rules, reference notes, README and shared memory. Released the claim. No implementation tasks remain for this selection. For follow-up, start with the manual checks and preserve the uncommitted work.
- 2026-12-26, Codex. Verified the combined feature sets before publication on `briarwatch-v2`. All 354 tests passed in the expanded Play Mode run (`PrePushFull26`), including the campaign film, both preview sets, the regular siege probe and 24 staged cavalry pairs. The follow-up (`PrePushSecond26`) passed 23 of 23 with the alternate probe, language checks and Thirteen tests. Neither run had failures or skips. The 13 standard scenarios took 63–157 simulated seconds with 8 wins and 5 losses. No player build.

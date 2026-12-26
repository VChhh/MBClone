# Briarwatch playtest guide

## Verification record

**Twelve additions, 26 December 2026.** Codex ran the Unity 6000.3.2f1 Play Mode suite at 1280 × 720 with `-companyPreviews -battlePreviews -siegeProbe -chargePairs`. All 369 passed in `Logs/TwelveFinal.xml`. After strengthening the placement, aid and spear tests, all 39 follow-up tests passed in `Logs/TwelveSecond.xml` with `-companyPreviews -siegeProbe -second` and filter `Twelve;Thirteen;TheNewPages;LanguageTests;KeepsAreDefended;SiegeProbe`. Both had zero failures or skips. No player build.

- All 13 scenarios finished, eight wins and five losses. Standard assaults ended in 84, 88 and 114 simulated seconds. Standard defenses ended in 91, 84, 109 and 101 seconds. Only the evenly matched defense won. The other two assaults took 157 and 63 seconds. Open battles took 70, 85, 88 and 89 seconds. The player lost the riders scenario.
- All 24 staged cavalry pairs finished with the same winners with and without charge morale. In a separate frontal contact test the new brace order put actual carried pikes in both ranks. The charging horse took damage and the rider was staggered. The foot soldiers lost no health or division morale from that impact.
- The campaign recording reached victory at 62.4 seconds. Reviewed field orders, siege terms, bodyguards, company affairs, exchange, ties and service previews, including large English and Chinese pages. The [manual checks](#manual-checks-for-the-twelve) cover longer play and player judgment.

**26 December 2026.** Codex verified the combined feature sets before publication on `briarwatch-v2`. All 354 tests passed in the expanded Play Mode run (`PrePushFull26`), including the campaign film, both preview sets, the regular siege probe and 24 staged cavalry pairs. The follow-up (`PrePushSecond26`) passed 23 of 23 with the alternate probe, language checks and Thirteen tests. Neither run had failures or skips. The 13 standard scenarios took 63–157 simulated seconds with 8 wins and 5 losses. No player build.

**Seven field and siege features, 25 December 2026.** Codex ran Unity 6000.3.2f1 Play Mode with `-screen-width 1280 -screen-height 720 -companyPreviews -battlePreviews -siegeProbe -chargePairs`. All 336 passed with zero failures or skips. `Logs/EightSevenFinal.xml` includes 12 new tests. The [probe results](#probe-results-on-25-december-2026) include both standard battle sets. No player build was made.

**25 December 2026, Codex.** Unity 6000.3.2f1 passed all 324 Play Mode tests in one run with zero failures and zero skips. The report is `Logs/EightTuneFinal.xml`. The run used `-screen-width 1280 -screen-height 720 -companyPreviews -battlePreviews -siegeProbe -chargePairs`. It included the campaign recording, regular siege cases and 24 staged cavalry pairs. The second probe set and active comparisons ran separately. No player build was made.

Codex ran the full Play Mode suite after each of the eight additions on 25 December 2026. The original implementation run, `Logs/EightJ2.xml`, passed 301 of 313 tests with zero failures and 12 optional skips. See [follow-up playtests](#follow-up-playtests-on-25-december-2026) for the timeout investigation, scripted controls, town and cavalry comparisons, save checks and revised results. No player build was made.

### Earlier fifth review

Claude ran the Unity 6000.3.2f1 Play Mode suite on 25 December 2026, after closing gaps A to J of the fifth review. Of 277 tests, 265 passed and the 12 optional ones were skipped. `RulerPreviews` passed in a separate run. The other optional tests were not repeated for these changes. No player build was run. **Nobody has recorded a manual playthrough yet.** Who ran what is in [STATUS.md](Agents/STATUS.md).

**Wars and growth since gaps A to J of the fifth review.** 25 December. Battles themselves were not measured again: only their hour, the season, the starting courage and a bribed gate changed.

* **Wars:** 24 simulated wars of 300 days, by a vassal of Tide who does not fight and does not settle quarrels. The houses ended with 9.6 (Tide), 6.5 (Thorn) and 8.0 (Ash) settlements on average. About two of the 18 lords left a house after a quarrel in each war. An earlier run of 20 wars, before lords who leave went to the weakest house, had about 70 changes of owner, 325 battles, 80 sieges (31 successful) and 9 revolts in each.
* **A house without land:** in six wars in which Thorn lost everything on day 30, it ended for good in three and held 7 to 10 settlements again at some point in the other three.
* **Growth:** with a win every day, 30, 60 and 100 renown came on days 11 to 18, 18 to 25 and 32 to 39.
* **Trade:** 400 crowns became 1,320 and 1,720 in 60 days.

**Battles and wars since gaps A to J of the fourth review.** 24 December, captain idle and healed every step:

| Battle | Your side vs enemy | Won | Average length |
| --- | --- | --- | --- |
| Open field | 12 vs 12 | 2 of 6 | 93 s |
| Open field | 25 vs 25 | 4 of 4 | 80 s |
| Open field | 50 vs 50 | 2 of 2 | 83 s |
| Open field | 100 vs 100 | 1 of 1 | 106 s |
| Open field, your soldiers carry the arms of their people | 25 vs 25 | 2 of 3 | 106 s |
| Open field, your soldiers carry the arms of their people | 50 vs 50 | 2 of 2 | 186 s |
| Banner in enemy hands | 24 vs 23 | 4 of 4 | 36 s |
| Your banner | 24 vs 23 | 0 of 3 | 63 s |
| Your banner | 25 vs 25 | 0 of 4 | 66 s |
| Your banner | 25 vs 19 | 3 of 3 | 83 s |
| Siege | 21 vs 16 | 4 of 4 | 74 s |
| Siege | 96 vs 64 | 1 of 1 | 92 s |
| Keep defence | 19 vs 17 | 2 of 3 | 83 s |
| Keep defence | 82 vs 96 | 0 of 1 | 103 s |

The results match those before the changes, within what so few battles can show. A step of the rules took 3.3 ms on average with 200 people, and 6.9 ms in the slowest twentieth.

Twenty simulated wars of 300 days with 18 lords and 24 settlements, by a vassal of Tide who does not fight: about 67 settlements changed hands in each, with 350 battles, 82 sieges (32 of them successful) and 8 revolts. The houses ended with 10 (Tide), 7 (Thorn) and 7 (Ash) settlements on average. In four wars a house was down to one settlement at some point, and none was eliminated.

**Battles since gaps A to G of the third review.** The older tables below come from smaller fields and faster fights, so do not compare new results with them. All results are from 24 December, with the captain idle and healed every step, and slightly different armies or ground each time:

| Battle | Your side vs enemy | Won | Average length |
| --- | --- | --- | --- |
| Open field | 12 vs 12 | 4 of 8 | 73 s |
| Open field | 25 vs 25 | 12 of 14 | 91 s |
| Open field | 50 vs 50 | 4 of 4 | 120 s |
| Open field | 100 vs 100 | 2 of 2 | 96 s |
| Open field, everybody charges at once | 50 vs 50 | 0 of 3 | 76 s |
| Banner in enemy hands | 24 vs 23 | 5 of 5 | 38 s |
| Your banner | 24 vs 26 | 0 of 5 | 61 s |
| Your banner | 24 vs 19 | 4 of 4 | 84 s |
| Siege | 21 vs 18 | 5 of 5 | 82 s |
| Siege | 96 vs 65 | 2 of 2 | 115 s |
| Keep defence | 19 vs 18 | 5 of 5 | 90 s |
| Keep defence | 82 vs 97 | 0 of 2 | 79 s |

A step of the rules took 3.0 ms on average with 200 people on the field, and 6.3 ms in the slowest twentieth of the steps. Pictures are not included.

The automated checks use temporary save slots and a process-specific preferences profile.

Before the siege rework, a one-off probe ran Rout, Control, Defend and Siege on all three maps, plus a duel, with the captain idle and healed every step. Eleven of the thirteen finished within two minutes. The other two, the duel and Control in the orchard, ran for the full four minutes because nobody fought back. A 50 vs 50 battle averaged 0.9 ms per simulation step on the development PC, which excludes rendering. Measured again on 2026-12-24 after `aa86c48`, with a temporary test: 0.98 ms for 50 a side, 1.98 for 100, 3.50 for 150 and 5.33 for 200 in the open, and 1.64 ms for 50 and 5.09 for 100 in a siege. These are averages over 30 s, while people fall. Drawing one 1920 x 1080 picture took 7 to 14 ms in the same test.

The historical `SiegeProbe` runs healed the idle captain every step. In the following runs only that captain remained in each unfinished battle. Add `-healAlone` to reproduce that healing rule. These results are from 2026-12-24 with the great hall, stones and the old wall.

| Battle | Your side vs enemy | Gate broken | Result | Your side left |
| --- | --- | --- | --- | --- |
| Siege | 6 vs 6 | No | Unfinished after 240 s, four enemies left | The captain only |
| Siege | 21 vs 18 | 46 s | Won in 76 s | 8 |
| Siege | 47 vs 44 | 37 s | Unfinished after 240 s, two enemies left | The captain only |
| Hold | 8 vs 13 | 53 s | Lost in 98 s | The captain only |
| Hold | 19 vs 18 | 46 s | Won in 85 s | 3 |
| Hold | 19 vs 28 | 40 s | Lost in 62 s | The captain only |
| Hold | 37 vs 50 | 38 s | Lost in 60 s | 2 |

"Your side left" counts only those inside the great hall when the fight ended there, eight at most.

Adding `-second` runs sieges without engines, and open battles against the enemy commander:

| Battle | Your side vs enemy | Result | Your side left |
| --- | --- | --- | --- |
| Siege, no engines | 21 vs 18 | Won in 188 s | 8 |
| Siege, no engines | 38 vs 18 | Won in 166 s | 7 |
| Open field | 21 vs 21 | Won in 38 s | 5 |
| Open field, many enemy archers | 21 vs 21 | Unfinished after 240 s, five enemies left | The captain only |
| Open field, many enemy riders | 21 vs 21 | Unfinished after 240 s, three enemies left | The captain only |
| Open field | 50 vs 50 | Won in 51 s | 8 |

One run says little, because changing one or two soldiers can turn a result around. To see whether field equipment had changed the balance, Claude fought the same slightly varied armies with the code of `bcec69d` and with the new code. Battles won, or with your side ahead when time ran out in the open field:

| Battles | Before field equipment | With field equipment |
| --- | --- | --- |
| Open field, four line-ups with seven variations each | 14 of 28 | 13 of 28 |
| Siege, 21 or 25 vs 18 | 12 of 12 | 12 of 12 |
| Hold, 19 vs 18 | 14 of 27 | 10 of 27 |
| Hold, 25 vs 28 | 1 of 5 | 0 of 5 |
| Hold, 37 vs 45 | 5 of 5 | 5 of 5 |

Only the even keep defence may have become harder, and the difference is still within what chance produces.

The same comparison between `58bdb48` and the code that closed the gaps, seven variations of each line-up:

| Battles | `58bdb48` | Now |
| --- | --- | --- |
| Open field, four line-ups | 13 of 28 | 9 of 28 |
| Siege, 21 vs 18 | 7 of 7 | 4 of 7 |
| Hold, 19 vs 18 | 1 of 7 | 4 of 7 |
| Hold, 37 vs 50 | 3 of 7 | 2 of 7 |

Sieges are harder because of the ballista. Without it, the same siege was won 10 times in 10, half of them with a tower. With it, 7 times in 10. Open battles may be slightly harder since enemies carry the arms of their house, but that difference could be chance. The results come from an idle captain who is healed at every step, so an active one should change most of them.

The new weapons and movement did not change these counts: the open field and the three walled battles gave exactly the same wins as `a080716`.

**The great hall, stones and the old wall.** The same armies with the code of `291d8e1` and with the new code, idle captain, healed. Battles won:

| Battles | `291d8e1` | Now |
| --- | --- | --- |
| Siege, 21 vs 18 | 5 of 7 | 7 of 7 |
| Siege, no engines, 21 vs 18 | 2 of 7 | 3 of 7 |
| Hold, 19 vs 18 | 4 of 7 | 6 of 7 |

Even sieges may have become slightly easier on both sides of the wall. The difference is small enough to be chance. With the new code only: a siege of 38 vs 18 without engines was won 3 times in 3, a siege of 47 vs 44 once in 2, and defences of 19 vs 28 and 37 vs 50 were lost all 6 times. The fight in the hall lasts 10 to 25 seconds.

**Fortified camp.** Seven variations of each line-up in the open and in a camp, with an idle captain who is healed. The margin is the average number of soldiers left on your side minus the enemy's.

| Battle | In the open | In a camp | In a camp, lieutenant commands |
| --- | --- | --- | --- |
| 17 vs 17 | 6 of 7, +5.6 | 6 of 7, +5.7 | 5 of 7, +4.6 |
| 26 vs 29 | 1 of 7, -6.0 | 1 of 7, -4.4 | 1 of 7, -2.0 |

A camp helps a little when you are outnumbered, and hardly at all in an even fight. An active captain has not been measured.

**Diplomacy.** Six simulated wars of 300 days each, by a captain who does not fight:

| Captain | Settlements that changed hands | Days at peace with each other house, on average |
| --- | --- | --- |
| A vassal who leaves the council alone | 85 to 108 | 3 to 20% |
| A vassal who asks for peace and alliances whenever possible, and always joins an ally's war | 53 to 70 | 76 to 82% |
| An independent captain | 33 to 75 | 100% |

No house was eliminated. The first row matches the wars measured before diplomacy was added. The second captain had crowns without limit, so a real one should reach less.

Before diplomacy, simulated campaigns gave the same picture as in earlier versions: 93 to 112 settlements changed hands in 300 days and no house was eliminated in eight wars. A captain who wins every fight reached 30, 60 and 100 renown around days 18, 29 and 42. A trader turned 400 crowns into 760 and 1,110 in 60 days.

## Automated checks

Use Unity 6000.3.2f1. Open **Window → General → Test Runner → PlayMode** and run the **Briarwatch.PlayMode** assembly. Each test loads the actual build scene. Save any unrelated scene edits before running the suite.

| Check | Expected behavior |
| --- | --- |
| InputActionsReachThePlayer | A temporary keyboard opens practice, moves forward, switches to the bow and pauses. A mouse click spends one arrow. A rebound key works, and a gamepad gives an order. |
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
| CampaignBattlesSurviveSavingAndReloading | Losses and rewards survive a save and reload. R pauses first, and giving up counts as a defeat. |
| CustomSettingsReturnAfterABattle | Custom battle choices survive a battle. Damaged settings files are repaired or ignored. |
| CampaignCompanyDeploysAsDrilled | The saved campaign formation is used in battle. |
| SettlementsCanBeWalkedAndLeft | In all settlements, villagers walk, every named person can be reached, nobody can be hurt, and leaving returns to the map on the same day. |
| ConversationsOpenFromTheStreet | E opens a conversation, choices are saved, and pause works during a visit. |
| KeepsAreDefendedFromTheWall, BreachedKeepsAreLost | Archers and the captain take the wall, attackers batter the gate, and a held breach loses the keep. |
| CompanionsFightAndRecover | Companions fight, and a fall costs rest instead of a soldier. |
| TournamentsRunThreeRoundsOnFoot, TeamsAndRidersFightInTheLists | Entering from the street leads to three rounds and a master prize. Teams fight four against four, and riders get a lance. |
| TutorialTeachesEveryStep, OptionsAndControlsCanBeChanged | All ten lessons can be finished. Volumes, look speed and keys persist. |
| HundredUnitDeployment | Fifty a side deploy inside the arena and move. |
| WorldTests (four checks) | Food and morale, travel and trade, sieges and diplomacy, and save files with backups. |
| TaleTests (five checks) | The story reaches all three endings. Contracts pay and expire. Saves from before the story still load. |
| RealmTests (ten checks) | Lords, wars, meetings, capture, allegiance, marriage, ranks, gear, crime, old saves, and 25 random campaigns of 500 actions, including envoys and votes. After every 20 actions, the choices on the map must still lead to the next day. |
| EnemyArmiesFollowACommander, WaterWeatherAndNightChangeTheFight, ArrowsAndWeaponsCanBePickedUp | The enemy commander changes plans. Rivers, weather and darkness have their effects. Dropped items can be used. |
| KeepsCanBeStormedWithoutEngines, DifficultyChangesDamageToTheCaptain | Climbers open the gate from inside. Difficulty scales damage to the captain. |
| NewCampaignsAskWhoYouAre, TheGameCanBeShownInAnotherLanguage | A new campaign opens character creation. Every screen and lesson is translated. |
| DominionTests (seven checks) | Closed loopholes, backgrounds and difficulty, every kind of contract, siege camps, ruling, trade, and the direction of sounds. |
| LanguageTests | Plays 40 random campaigns and fails on any phrase without a translation, or a translation that uses a number or name the English lacks. |
| MenusWorkWithAGamepad, OptionsDuringAPauseDoNotResumeTheBattle | A simulated gamepad selects, confirms and goes back. Closing the options leaves the battle paused. |
| TheMapMarchesWhileItIsOpen, MarchingTakesTimeAndRoadsAreQuicker, MarchesSurviveSavingOnTheRoad | Marches run on the open map, follow roads and survive a save. |
| BandsHuntTheWeakAndRunFromTheStrong, EnemyLordsMustBeSeenOrAskedAbout | Raider bands react to the size of the company. Lords out of sight are hidden. |
| TheCompanyFightsOnWithoutTheCaptain, LordsTakeTheField, TheEnemyCommanderWorksAroundWalls | Battles go on after the captain falls. Lords fight in person. Garrisons and storming parties are led. |
| OathsAreAskedForTwice, CrimeAndMercenariesHaveLimits, SoldiersFollowAName | Oaths need confirming and a spouse stays loyal. Theft, mercenaries and company size have limits. |
| TheCompanyCanFightWithoutTheCaptain, HousesUniteAgainstAStrongRuler | Sent battles match their odds. An alliance forms and falls apart. |
| EveryHouseHasAStory, CompanionsHaveStoriesAndCanRide, PlacesOnTheMapCanBeCleared, TheGuideFollowsTheFirstSteps | All stories can be finished. Companions ride. Landmarks and the guide work. |
| SavesFromTheOldMapGainTheNewVillages | A save with nine settlements loads and grows to 15. |
| CasualtiesRecoverWithTheirRankAndKeepDrawingPay, RescueDetachmentOnlyLosesPeopleWhoActuallyWent | Fit troops, wounded ranks, daily wages, deployment eligibility and detachment losses. |
| GuildAndForgeUseTheCampaignSlot, InfirmaryAndLedgerSurviveReloadAndRejectInvalidData | Click through town actions, confirm smelting, march from the price book, reload the isolated slot and reject corrupt records. |
| DepositsEarnOnlyForDaysHeldAndCannotFundAnotherLoan, OverdueInstalmentsStopWhenTheLoanIsClear | Interest accounts for days held. There is no double borrowing, early collection or charge after repayment. |
| QuotesAreLocalDatedAndCannotSeeUnvisitedMarkets, CraftOrdersConsumeMaterialsOnceAndUnlockFineGear, GuildRefusesUnsafeTransactionsAndFullWagons | Dated prices, order rotation, training, ingredient consumption and access limits. |
| WorkshopMakesGoodsOrMoney, WarehousePausesDuringWarAndCannotOverfill | Check all three production recipes, the income tradeoff, storage limits, sale safeguards and wartime access. |
| PointedChargeProtectsTheFlankAndClearsAfterContact, AimRespectsTheGateAndFog, ShieldwallRaisesGuardsUntilTheCharge | Selected divisions, nearby threats, target loss, obscured targets, shield wear and returning to a charge. |
| EarnedWeaponPracticeFollowsTheHitAndPersists, WeaponBonusAppliesOnlyToItsTrack, PracticeIsCappedPerWeaponAndIgnoresQuickBattles | Real sword and bow hits, full blocks, mounts, range bonus, rank cap, save and quick-play isolation. |
| PromotionTests, TrainAlongTheTreeThenDeploy | Check every path for each house, verify exact deductions, reject invalid or wounded sources, save a cross-role promotion and deploy the result. |
| FieldKitTests, KitScreenSavesCaptainCompanionAndSeparateRanks | Check slot limits, ammunition, gear quality, full packs, power thresholds and independent issues for each rank and companion. |
| KitCaptainPowerAndCycleAreEnforcedInBattle, KitInvalidOrLegacyDataCannotUnlockSpells, KitCustomEquipmentPersistsAndDoesNotGrantFreeAmmunition | Check two-spell cycling, insufficient power, old and damaged data, and custom battle settings. |
| KitBackupAndShieldDoNotRefreshResources, KitNonMageCastsOnlyPreparedMagicAndRespectsFireControl, KitArcherUsesLastShotThenClosesForMelee, KitSoldierStandsAndFacesTheTargetForStarbolt | Exercise switching weapons, casting as infantry, hold fire, last shots, melee fallback and preparing Starbolt in the scene. |
| GapTests, EnemiesCarryTheArmsOfTheirHouse, GentleEnemiesKeepBasicArms | Every house arms its soldiers with legal kits that differ from the others. |
| BreakingOffKeepsSurvivorsAndEnemyLosses, NobodyBreaksOffFromTheWalls, LargeHostsSendTheRestLater | Breaking off keeps survivors and enemy losses. It is refused on a wall. A large host sends reinforcements. |
| TownSiegeTests, TheSiegeTowerCarriesSoldiersOverTheWall, TheBallistaDefendsTheGate, TownsWithoutStrongWallsHaveNoBallista | Towns are besieged and villages are not. The tower docks and is climbed. The ballista shoots. |
| RetinueTests | Garrisons of your own soldiers, companions' parties and caravan routes. |
| NobleTests | Independent captains, contracts, oaths, tempers, kept lords and peace offers. |
| RoadTests | Villagers and traders use the roads, lords burn villages, and a chase can start from a settlement. |
| WorkshopTests | Food and its variety, older saves with six goods, weapon parts and orders for arms. |
| SkillTests, BattlePerksChangeTheCaptain | Perks open with skill and exclude each other, and change battles and the campaign. Armor pieces are bought, worn and packed. |
| AftermathTests, ReportsLootAndCopiesCanBeOpened | Bets, the choice of loot, the report's dead and wounded, and saved copies. |
| KicksAndBashesOpenAGuard, DivisionsSplitAndRejoin | Kicks and bashes stun a guard. Detachments follow their own orders and return. |
| TheNewPagesCanBeShownInAnotherLanguage | Walks through every page added with these features, checks the Chinese, and saves and reads the campaign after each step. |
| NewPagePreviews, SiegePreviews | Optional graphics tests. The same walk in English, large text and Chinese, and sieges of a town and a keep. |
| EveryMeleeWeaponCutsTheDummy, EveryRangedWeaponReachesTheDummy, UnusualWeaponsHaveTheirEffects, TheTablesCoverEveryWeapon, TheArmsPageSellsEveryWeapon | Every melee and ranged weapon can be used, and the unusual ones do what the Arms page says. Weapons are bought there, and magic ones only in towns. |
| TheCaptainJumpsAndCrouches, CrouchingMakesASmallerTarget, FirstPersonLooksThroughTheCaptainsEyes | Jumping, crouching under an arrow and behind stakes, and the view through the captain's eyes. |
| AnyFreeHorseCanBeRidden, FloatingCostsManaUntilItRunsOut, FloatingCrossesWallsAndASecondCastEndsIt, OnlyTheCaptainMayFloat | The horse of a fallen rider can be ridden. Float uses mana all the time, crosses walls and ends when the mana is gone. |
| SoldiersFaceWhereTheCaptainLooks, CommandCanBeHandedOverAndTakenBack, ADivisionThatHoldsDefendsItsGround | Facing, handing over command and taking it back, and holding a place. |
| ACampInTheOpenHasStakesAndGaps, StakesShelterTheDefendersAndHurtHorses | The camp costs timber, its stakes protect the defenders and hurt horses. |
| FightingAndCastingTrainTheCaptain, SkillsGrowWithUseUpToALimit, EffortIsSavedAndOldSavesStartAtZero, SavedKeysDoNotCollideWithNewControls | Skills grow with use, with a limit for each battle. Old key settings still load. |
| SorceryTests.cs | Ward, Lightning, Icewall, Blink and Summon do what they say, and refuse to be wasted. The ritual needs enough casters, hits soldiers and engines, and can be broken. The last mages close in. |
| BreachTests.cs (eight checks) | The old wall falls and opens a way in. Engines can be destroyed. Stones hurt attackers below. The last fight moves into the great hall, for either side, and ends. Towns have no hall. |
| EnvoyTests (nine checks) | Regard, gifts, trade pacts, alliances and calls, votes, persuasion, overruling, broken promises, and old saves. |
| SpellPreviews | Optional graphics test. Each new spell and the ritual. |
| WarTests (twelve checks) | Lords fight for hours. The player takes a side, breaks a siege and pays for a wrong step. Lords ride to a relief. Armies are called, sent and dismissed. Companions become lords. Every friendly lord fights, and losses are shared. Saves keep all of it. |
| FieldsGrowWithTheArmies, AHundredASideAreDeployed, HighGroundHelpsArchers | The field fits the armies, 100 a side stand on it, and hills rise above it. |
| SoldiersCarryBannersAndCheer, SoldiersWearEachOtherDownSlowly | Banners, war cries and cheering, and damage between soldiers. |
| TheWarOnTheMapCanBeShownInAnotherLanguage | Every new page of the war on the map is translated. |
| WarPreviews | Optional graphics test. The new campaign pages, and 100 a side on two maps. |
| ArsenalPreviews | Optional graphics test. All weapons, the Arms page, the captain's new movements, first person, orders and a camp. |
| CampaignFilm | Optional. Records a 40 second film, `Logs/Previews/campaign-battle.mp4`, of an ambush on the campaign map and the battle that follows. Needs `-battlePreviews`. |
| SiegeProbe | Optional balance report. Pass `-siegeProbe`, with or without `-second`, and look for `##` lines in the log. |
| RidersChargeThroughAndTurn | Riders go through the enemy, turn and come back, and rarely stand still among them. |
| HorseArchersKeepTheirDistance | Riders with bows shoot from the saddle and stay out of reach. |
| ShieldsGoUpUnderArrows | Enemy foot under fire raises shields, and its commander orders a shieldwall. |
| CaptainsTrainAndLeadTheirDivisions | A companion trains and heads a division, leads it alone when told to, and is missed when they fall. |
| SoldiersFightAsTheirOwnPeople | Recruits from Ash carry the arms of Ash in the company's color. |
| PracticeBoutsAndManhuntsArePlayed | A bout pays and is recorded. An arrest is made with at most three soldiers. |
| CompanyTests | Finding, hiring, offices, opinions and leaving of twelve companions; the peoples in the company; conquest and revolt; mercenary companies; three claimants from plea to throne; books; the record; the larger map, and saves from the smaller one. |
| CompanyWordsTests | Everything the new people say, and every message it leads to, is translated. |
| TheCompanyPagesCanBeShownInAnotherLanguage | The new pages have a translation for every phrase. |
| CompanyPreviews | Optional graphics test. The new pages, captains in front of their divisions, and the practice yard. |
| RulingTests | The hour and season of battles; waiting for night; morale and its reasons; guarding, selling and losing prisoners; freed people; the end of a house; honor, right to rule and heralds; bribes, poison and tunnels; laws that add up; peace with tribute or land; quarrels; demands; messengers; spare horses. |
| BluntWeaponsTakePrisonersAndABribedGateIsOpen | The captain's blunt blows take prisoners and a sword does not. The gate is open when a guard was bribed. |
| PagesForRulersOpenAndCanBeShownInAnotherLanguage | Opens every page that came with these rules and finds a translation for every phrase. |
| RulerPreviews | Optional graphics test. The same pages in English and Chinese, the map in spring, autumn and a winter night, battles in three seasons, and a siege through the open gate at night. |
| PreviewFrontier | Optional graphics test. Captures the open map, help, stories, lords, new town and village menus, weapon practice, promotion trees, field equipment, spell requirements, directed charges and a battle without its captain. |
| Preview | Optional graphics test. Captures the menus, campaign, conversation, settlements, maps, weather, close combat, siege, Chinese text, the largest text size and lower quality. Restores the previous quality tier. |

The graphics tests are skipped during normal runs. To include them, close the editor for this project and run this PowerShell block from the project root. The editor writes the results under Logs. The batch test needs a graphics device for the captures. Use `-screen-width 1280 -screen-height 720 -siegeProbe` alongside `-battlePreviews` to reproduce the full run. Repeat with `-testFilter SiegeProbe -siegeProbe -second` to collect the alternate cases. Use a separate log and XML filename for each run.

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
9. Meet a hostile lord, defend Northwatch from its wall, enter a tournament, raid a village, and raise your own banner. Note whether the war feels alive or too harsh.
10. Change keys, volumes, text size, language, resolution and detail under Options. Finish the tutorial with a keyboard, a gamepad and a touch screen.
11. Listen to every sound and the three music loops. Check their volume against each other, and that sounds come from the right side.
12. Besiege Red Arch: build engines, wait for hunger, and fight off a night attack. Then become marshal, build, set a law and hold a feast.
13. Finish one of each kind of contract. Buy a workshop and send a caravan. Note whether money comes too easily.
14. Fight in rain, snow and fog and at night, on the ford and in the hamlet. Note whether the enemy commander's choices are easy to notice.
15. Start as an independent captain, take a contract, fight for it and break it. Then swear to a house.
16. Storm a town with a siege tower. Kick or bash enemies who guard, split a division, and break off a battle you are losing.
17. Give a companion a party, station soldiers in a fief, keep a lord in a cell, and answer a peace offer.
18. Choose perks and armor pieces, forge a weapon with special parts, share the loot, and load a saved copy.
19. Ask a fluent reader to check the Chinese text.
20. March across the open map. Hunt a band, run from one, follow a lord and visit a landmark. Note whether marches feel too long or are interrupted too often.
21. Fall in a battle and watch the rest. Send the company into a fight without you. Note whether the odds felt fair.
22. Play past day 60. Note whether enemy lords, the size limit and the alliance keep the war interesting.
23. Take casualties with a surgeon. Compare the deployed ranks with Company and rest until the wounded return. Check that weapon ranks survive reloading.
24. Buy a workshop, supply a batch, check the next day's goods and collect them. Try a guild loan and a forge order. Compare price reports after a round trip.
25. Select foot troops, form a shield wall and advance under fire. Aim at archers and order a charge. Open the map to check the gold outlines, then order a charge into empty ground.
26. Train a Levy into a Longbow and then a Tidecaller. In Field equipment compare the recruit and elite, assign a different spell to each and verify the rank shown in battle.
27. Carry a sword, bow, ammunition and shield. Replace the shield with a spare pike and switch weapons repeatedly. Try to prepare Starbolt at power 2, train Focus and check it unlocks at power 3. Verify Tab cycles only the two selected spells.
28. Buy a few of the new weapons, a magic one included, and fight with each. Note which ones feel useless or too strong.
29. Jump, crouch, ride a dead enemy's horse and play a whole battle in first person.
30. Cast Float, cross a wall, shoot from the air, and let the mana run out. Note whether ten seconds feels right.
31. Turn a division with K, hand over command with L, and fight an ambush from a camp. Try the new touch and gamepad controls on a real device.
32. Cast each new spell in a battle. Hold a ritual with three mages, then attack enemy mages who hold one. Note whether a Comet feels too strong.
33. Storm a keep: open the old wall with the mangonel, lose or destroy an engine, and clear the great hall. Then defend a keep and throw stones from the wall.
34. As a vassal, ask the council for a law and for peace, and persuade a lord. Sign a trade pact and an alliance, and answer a call to war. As a ruler, overrule the council. Note whether the lords' votes make sense.
35. Fight 100 against 100 in the open. Note whether the walk to the enemy feels too long, whether half a minute without orders is enough to lose, and whether the game stays smooth.
36. Ride to a battle between two lords and take a side. Break a siege from outside. As marshal, call the lords, send them to a keep and storm it together.
37. Raise your own banner and give a companion land. Note whether the new lord is useful.
38. Watch riders charge through and come back, and fight horse archers. Note whether both are fun to fight and not too strong.
39. Let companions lead divisions, and hand over one division while you command the rest.
40. Take a foreign town and plunder it, then hold it. Note whether revolts feel fair and easy to understand.
41. Hire a mercenary company, and take up a claimant's cause to the end.
42. Travel with companions who quarrel. Note whether their moods change too fast or too slowly.
43. Cross the larger map from Gullhaven to Blackmere. Note whether the way feels too long.
44. Attack at night on purpose, and play into winter. Note whether nights are too dark and winter too slow.
45. Look at *Morale and money* after a defeat, a late payday and a long siege. Note whether the reasons are clear and the level feels fair.
46. Give a division blunt weapons and take prisoners. March with them, sell them and recruit a few. Note whether escapes are annoying.
47. Besiege a town and try a bribe, poison and a tunnel. Note whether a night attack through the open gate is too easy.
48. As a ruler, make several laws, settle a quarrel between two lords, and make peace for land or a tribute. Note whether the other side's demands make sense.
49. Send messengers for a lord and for news, demand food from a village, and buy spare horses. Note whether each is worth its price.
50. Record the platform, screen size, input device, win or loss, battle duration and any point where targeting or controls felt unclear. These checks assess gameplay feel beyond the automated assertions.

## Eight campaign additions

Run the Play Mode suite with `-companyPreviews` and a graphics device at 1280 × 720 for paired English and Chinese screenshots under `Logs/Previews`. Suffix 0 is English and 1 is Chinese. The campaign tests use temporary slots.

1. In woods or hills, check the risk on the Marches page, then lie in wait. Compare a small patrol with a herd in daylight and fog. Let a target go, save another opportunity and fight, then withdraw. The column and command delay should only occur on the surprise attack. Screens are `hide`, `chance` and `column`. WaylayTests also varies 80 campaign seeds and checks a whole day without a passing target.
2. Storm and defend a town. Hold soldiers near the courtyard to watch who falls back, then leave both gaps free and watch the reserves replace casualties. Check rain, spells and camera height in the street. With fewer than twelve ordinary defenders the courtyard alone decides the siege. Screens are `street0` and `street1`. Run `SiegeProbe` with `-siegeProbe -streetPairs` to compare the same town layouts and deployments with the fallback disabled and enabled.

**Town measurements, Codex, 25 December.** EightC1 and EightC2 use 60 steps per second, an idle captain healed after each step, 240 seconds maximum, and stop counting a trial when only the captain remains. All figures show old then new. Each row uses 12 matched pairs. Add `-closePairs` for the last two rows.

| Player's role | Wins | Captain alone | Timed out | Streets reached |
| --- | --- | --- | --- | --- |
| Attack with engines | 12 → 12 | 0 → 0 | 0 → 0 | 12 |
| Defend against a larger army | 0 → 0 | 1 → 11 | 0 → 1 | 12 |
| Attack without engines | 7 → 11 | 3 → 0 | 2 → 1 | 11 |
| Defend against a smaller force | 6 → 9 | 1 → 3 | 0 → 0 | 10 |

Other trials ended in defeat. Both extreme matchups kept their win counts. The second phase favors a continually healed captain in the closer fights. Try a human captain on both sides before changing the 12-person threshold or the 16 places. A solitary captain is an unresolved trial, not a recorded victory.

3. Run `ChargeProbe` with `-chargePairs`, then with `-chargePairs -strongLine`. The 24 pairs per mode are matched by army, target and initial contact. Riders approach an engaged line from behind, with the same impact damage in both versions. Only the division morale rule changes. Play stops at 150 seconds or when only the constantly healed captain remains.

| 12 pairs per row | Player wins before → after | Alone | Timed out | Allied deaths before → after |
| --- | --- | --- | --- | --- |
| Facing four riders | 0 → 0 | 12 | 0 | 159 → 158 |
| Leading four riders | 12 → 12 | 0 | 0 | 17 → 17 |
| Stronger line facing four riders | 12 → 12 | 0 | 0 | 75 → 75 |
| Leading four riders against a stronger line | 3 → 3 | 7 | 2 | 153 → 153 |

EightA1 and EightA2, Codex, 25 December. The 48 charges all triggered with the rule on. No pair changed outcome. Check how often four riders make contact in ordinary play, whether the horn is audible and whether 15 courage matters when morale is already low.

4. Compare Set stakes on a village defense and on the road with a fortified camp. Move a row away from the bows and watch both sides choose a path. Ride into a row yourself. Check `placement` and `stakes` in both languages. StakeTests also checks no timber, a pursuit, withdrawal, a clear shot and an AI rider and infantryman getting around all three rows.
5. Challenge a lord and answer a bold lord's challenge. Try a refusal and watch the morale line. Check `challenge` and `duel` in both languages. Strike with a heavy weapon, try to ride away and let the timer run. A fallen duelist must take part in the ensuing battle, with no kill credit or prisoner awarded for the duel. Save and reload a meeting after refusing and after withdrawing.

EightI3 sampled 100 seeds per temperament with renown 70. Bold lords fought 95 times, initiating 36 of those challenges. Proud lords accepted 88 times, kind lords 49 and greedy lords 18. The test also checks that a less-known captain sees worse odds.

6. Compare Holdings → Militia at an owned village in spring and in autumn. Verify that the projected ration cost matches the service page, the map's company count stays unchanged and soldiers return after eight days. Check the cooldown even after a disastrous loss. Compare the `militia` and `service` screens in both languages.
7. Try each of the Council plots. Switch targets, save with a plot pending and let a target disappear. Check the Council news after three days and the disabled choices for six days. Check `discord` and `plot`. The 50 untrained truce trials in EightH1 produced 19 wars against a displayed 37 percent chance. Plots resolve on campaign days independently of the way battles are led.
8. Open Company → Ambitions. Compare the choices early on, with a prosperous company and with a fief. Promote a veteran on each branch after choosing the elite goal. Reload during progress, then give up and verify the four-day delay. Check that winning a tournament before choosing does not count. Screens are `companyGoals`, `goals`, `goal` and `defer`.

### Regression probes before tuning

Codex ran the original `SiegeProbe` with `-siegeProbe` and again with `-siegeProbe -second` after all eight additions. Both Play Mode tests passed. These trials simulate the original layouts without the staged charges or the town option. Each scenario was run once. They do not support a win rate estimate.

| Probe | Victories and elapsed seconds | Defeats | Unresolved after 240 seconds |
| --- | --- | --- | --- |
| EightCheck1 | Medium siege 79, large siege 114, even keep defense 109 | Small keep defense 91 | Small siege, medium and large keep defense |
| EightCheck2 | Medium siege without engines 146, strong siege without engines 55, even field 70, field against bows 85, large field 89 | None | Field against riders |

In all four unresolved trials, the idle captain was alone and kept healing. The follow-up below isolates that effect.

The tests ran in Unity 6000.3.2f1 with transient save slots. Codex inspected the requested English and Chinese screenshots at 1280 × 720. A manual campaign, a fluent Chinese language review, listening to cues and physical controller testing remain outstanding.

## Follow-up playtests on 25 December 2026

### Why four battles reached the time limit

Codex replayed all four original lineups at 60 steps per second in Unity Play Mode. `EightTuneTrace` used `-testFilter SiegeProbe -siegeProbe -timeoutProbe`. In the first replay, the only change at 240 seconds was to stop restoring the captain's health. The two other replays started with ordinary health and used either no input or scripted movement, light attacks and heavy attacks. These are separate fights. Times are in simulated seconds.

| Original case | Captain alone at | Damage restored in final 15 s | Defeat after healing stopped | Idle from start | Active from start |
| --- | ---: | ---: | ---: | --- | --- |
| Small siege | 83.3 | 738 | 3.52 | Lost 87.74 | Won 66.82 |
| Medium keep defense | 82.4 | 1,789 | 1.35 | Lost 55.80 | Lost 56.25 |
| Large keep defense | 105.2 | 1,888 | 1.49 | Lost 55.75 | Lost 55.72 |
| Field against riders | 74.9 | 3,228 | 0.82 | Lost 74.32 | Lost 59.03 |

The attackers were still landing blows in all four. Both defenses were in the great hall, with eight enemies inside and seven or seventeen waiting. In the active small siege the captain fell and the company won. The standard probe now stops healing when the captain has no other guards, reserves or incoming support. The game has no new time limit or forced result. For direct comparisons with the older tables add `-healAlone`.

### Matched battles with an active captain

Use `-fieldTrials` in addition to the flags below. `FootCaptain` follows a route to the gate, objective or nearest enemy using regular controls. The script fights on foot without spells, blocks or extra health. It cannot judge a human player's timing, tactics or ability to notice cues. These trials log the remaining combatants at 240 and 300 seconds and fail if still running at 360. The game keeps its existing option to settle a battle after the captain falls.

- Towns use `-testFilter SiegeProbe -siegeProbe -streetPairs`. Add `-closePairs` for attacks without engines and defenses against smaller forces.
- Cavalry use `-testFilter ChargeProbe -chargePairs`. Add `-rearRanks` to place the mounted group beyond the enemy line and order a charge. The AI still chooses targets, approaches, braces and lands hits. Without that flag the armies use ordinary starting positions. Neither variant injects a hit.
- Each pair matches the armies and terrain. Only the street or charge morale rule changes. Allied deaths count the captain when down and exclude summons. Log lines beginning with `## play` show individual fights and `## survey` gives totals.

### Town findings

When reviewing the screenshots, check that a breached town says “Secure the courtyard” and a breached keep says “Secure the keep”. A defending town begins with “Hold the town”.

In the initial close sample (`EightTuneBase`), seven attacks and seven defenses bypassed a waiting garrison after the captain fell. `EightTuneStreet` fixed that transition. All 19 captured courtyards with street reserves then led to a street fight. The two fights still running at 240 seconds finished at 241.7 and 269.1. One was already in the street and the other was still contested at the gate in a courtyard-only control.

Taking the first infantry for the street left a gap on one wing. In 12 attacks the company lost 100 soldiers with this reserve and 192 without a street. Taking a cross-section of the same garrison kept more defenders at the gate. This exposed a different problem in `EightTuneMix`. With the gate at 12 percent and no clear shot, the last six ranged troops were all waiting to provide cover at 360 seconds. The corrected orders let idle shooters help when fewer than two assault troops remain outside. In `EightTuneReserves` that attack reached the street at 292.9 seconds and lost at 317.0.

| Lineups, 12 pairs each | Wins without → with street | Allied deaths | Captain down | Entered street | Winners changed |
| --- | --- | --- | --- | --- | --- |
| Attack without engines | 9 → 11 | 192 → 127 | 9 → 3 | 12 | 2 |
| Defend against smaller forces | 8 → 11 | 97 → 105 | 3 → 7 | 5 | 3 |
| Attack with engines | 12 → 12 | 55 → 71 | 3 → 0 | 12 | 0 |
| Defend against larger forces | 1 → 0 | 133 → 219 | 11 → 12 | 12 | 1 |

All 96 battles in `EightTuneReserves` and `EightTuneWide` finished and no captured courtyard bypassed its reserve. The street itself lasted 13.5–61.8 seconds in 41 visits. Wins rose from 30 to 34 over 48 pairs. Five close pairs changed in the player's favor and one larger attack took the town from the player. Two of the three changed close defenses ended at the wall, where the reserve also changes which troops are available. Only one changed close defense reached the street. Against larger attacks the street-enabled lineups lost 86 more allies across 12 fights. Compare retreat options and human-led defense before reducing the 12-soldier threshold or the 16 places.

### Cavalry findings

| 12 pairs each | Player wins without → with morale shock | Allied deaths | Shocks |
| --- | --- | --- | --- |
| Ordinary enemy deployment | 0 → 0 | 305 → 305 | 0 |
| Ordinary allied deployment | 12 → 12 | 27 → 27 | 1 |
| Enemy rear approach | 2 → 2 | 160 → 156 | 4 |
| Allied rear approach | 12 → 12 | 51 → 52 | 12 |

`EightTuneAll` used six to twelve riders against a mixed line with one rider. `EightTuneWheel` used five to eight riders and eight to ten infantry against 15–20 foot soldiers. The different armies make these two samples unsuitable for isolating the effect of starting position. Within each pair the rosters were identical. All 96 battles finished and no winner changed. The side with more riders already won all 24 ordinary deployments with the shock disabled. Test other army compositions, including pikes, before changing cavalry damage.

An earlier rider can draw the attention of the defenders. While their original opponents are still close and visible, the division retains that evidence of a melee for the same two-second window. A targeted test turns the whole front onto the first rider, then repeats after the foot opponents withdraw. Only the ongoing melee qualifies. This correction preserved the same trigger totals in the two matched samples. The four-rider threshold, 15 courage, bracing and 20-second cooldown remain in place. Check the new notice with `charge0` and `charge1` and listen for the horn during a human-led charge.

### Other six features

- **Ambush.** In 100 encounters per setting with a band already on a route into contact, 29 companies were spotted in daylight, 15 at night, 48 with ten spare horses and 17 with scouting three. This measures detection on contact. How often a worthwhile target passes on its own remains a campaign question.
- **Stakes.** Before the placement change, houses shifted three flank choices to within two metres of the center. The same choices now find clear ground 16 metres out on the selected side. Nine rows across three village layouts cleared the houses and the units at deployment. The scripted company lost all three defenses in 30.8–36.1 seconds. The tests also exercise a rider and a foot soldier navigating the rows.
- **Challenge.** Against the same bold lord, the unguarded captain yielded at 5.9, 4.8 and 2.6 seconds starting at 100, 65 and 30 vigor. Guarding before the swing and attempting to counter gave 11.6, 10.5 and 2.4 seconds. The captain lost all six and rejoined at 65, 30 and 20 vigor respectively. Use more equipment and human timing before adjusting the injury or difficulty.
- **Militia, discord and ambitions.** A single campaign in a temporary slot combined a levy of nine, a foreign truce plot and a fief ambition. It reloaded on days three and eight. The plot resolved on day four and the ambition paid once on day eight. The levy ate an extra ration each day for eight days, wages held at five and the fief produced no income while the militia were away. Service ended on day nine. The next plot and call were available from days ten and 21 respectively.

### Standard probes after tuning

In `EightTuneAll` and `EightTuneSecond`, all 13 lineups finished within 240 seconds under the revised healing rule. The eight previous wins and one previous defeat held. Four formerly unfinished trials ended in defeat. No balance conclusion follows from one run of each lineup.

| Trial set | Wins in seconds | Losses in seconds |
| --- | --- | --- |
| Regular | Medium siege 79, large siege 114, even keep defense 109 | Small siege 84, small keep defense 91, medium keep defense 84, large keep defense 107 |
| `-second` | Medium without engines 146, strong without engines 55, even field 70, field against bows 85, large field 89 | Field against riders 77 |

### Campaign recording

The expanded run `EightTuneWide` found a failure in the optional `CampaignFilm` test. A band placed at its own destination chose another route before the company met it. The film now sends the same 29 raiders toward Saltmere along the Eelbank road. Encounter rules and the victory assertion are unchanged. All 12 checks in `EightTuneFilm` passed, including the recorded ambush, town and keep objectives, charge notices and language tests. The silent recording is under `Logs/Previews/campaign-battle.mp4`. It shows a fortified camp battle, separate from the town and charge comparisons.

## Seven field and siege additions

Use the same Unity Editor Play Mode command with `-companyPreviews`. The new tests are in [FieldOrdersTests.cs](../Assets/Skirmish/Tests/FieldOrdersTests.cs). To check only the new behavior, use the following filter together with the preview flag.

```text
-testFilter "SpecialistRanks;SinglePass;VolleyWaits;EngineRaid;RaidFromCampaign;LadderPush;AttackersCanRaise;ApproachReverses;OrdersAndMarch;CaravanIntercept;CaravanDefense;CommandAndRoad;KeepsAreDefended;TheGameCanBeShown;TheNewPagesCanBeShown"
```

The render test writes six 1280 × 720 previews to `Logs/Previews/seven-*.png`. Review the controls, formation filters, tactical map, starting raid, trader conversation and caravan defense. The harness isolates campaign saves and settings. The mechanical checks use simulated inputs, positioned units and controlled damage. They do not measure human reaction time.

### Play by hand

1. Equip veterans with pikes and recruits with shields. Give one cavalry rank bows and ammunition. Select formation filters before deploying, cycle to Vanguard and Reserve, issue different orders and rejoin each group. Repeat after loading a saved campaign.
2. Aim at a visible division and press F7. Move during the approach. Check the withdrawal line behind the captain at recall, repeat, then interrupt with Follow. Press F8 twice to release at a moving cavalry line and H to resume fire. Repeat behind cover and while out of ammunition. Check the orders map with LB plus X and LB plus D-pad down.
3. Set a custom Hold battle with at least 30 attackers. Enable Raid engines. Sabotage the ram three times with E, leave the tower partly damaged, then return to the gate. Repeat after reinforcements arrive and once with the captain down. Verify the town reserve still fights in the street.
4. Walk along the rampart and push a busy ladder. Move away from the centre and descend. As an attacker, wait out the knockdown, raise the ladder and cross before another push. Confirm the tower route still works.
5. Enter the same hill, wood or river crossing from opposite directions. Compare the map hint to deployment, lines of sight and speed in water. Repeat after saving on a road.
6. Hail a threatened friendly trader and leave one wagon exposed. Win and follow the remaining goods to market. Intercept a hostile caravan with a nearly full pack, then try withdrawing. Check the manifest, cargo limit, band, saved game and repeat encounters.

### Probe results on 25 December 2026

Codex ran both standard sets with the new geography and ladder rules. The first set in `EightSevenFinal` and second in `EightSevenFull` finished all 13 fights. The times below are in simulated seconds. Each is one run. The biggest change from the prior sample was 11 seconds more for the medium assault without engines. In the 24 staged cavalry pairs, morale triggered in each enabled case, with no winner changes and no timeouts.

| Set | Wins in seconds | Losses in seconds |
| --- | --- | --- |
| Regular | Medium siege 85, large siege 117, even keep defense 109 | Small siege 84, small keep defense 91, medium keep defense 84, large keep defense 107 |
| Second | Medium without engines 157, strong without engines 63, even field 70, field against bows 85, large field 89 | Field against riders 77 |

The first full run caught an accidental push while trying to descend and a test expecting the old binding count. Both passed after the interaction and controls fixes. The first expanded run passed 335 of 336 tests. The optional campaign recording stopped with seven opponents still fighting across the new ford. It now allows up to 75 seconds in the melee phase and stops at the result. The original 29 raiders, combat inputs and victory requirement are unchanged.

The final expanded run, `EightSevenFinal`, passed 336 of 336. The recording reached victory at 62.4 seconds with 56 seconds of combat. Codex checked its final frame and the controls, deployment, orders, raid, caravan and revised help previews. Physical controller, touch and human balance checks remain manual.

## Thirteen selected additions

Use [the recovery ledger](Agents/Thirteen.md) for scope and interrupted work. The real-scene tests in [ThirteenTests](../Assets/Skirmish/Tests/ThirteenTests.cs) use isolated saves. Run the Play Mode command above with `-testFilter "Thirteen;TheNewPages;LanguageTests;KeepsAreDefended"` and `-companyPreviews` for a quick check. Remove the filter and supply `-companyPreviews -battlePreviews -siegeProbe -chargePairs` for the expanded suite. Never run two Editors against the same project.

### Manual checks for the thirteen

1. Start in Saltmere and open **Company → Field book**. Sign up with Wyla while available. Hold, then charge on the lord's signal. Check issued gear, pay and the return of your original kit. Win three patrols while standing to gain command. Compare the first patrol and the first one as an officer.
2. Check a veteran's name, battles, commander list and kills across a promotion, a wound, a save and a second deployment. Swear in a distinguished soldier, check their original kit and confirm the company size stays the same. Unpaid soldiers should leave as a real party you can hunt.
3. Defeat, capture and release a lord. Repeat with imprisonment. Check the grudge, subsequent road encounter and challenge. Try a truce with a rival nearby. Confirm a truce still takes precedence.
4. Score four or more points across at least two town tournaments in a season. Read the table, enter a final and check the opponents, payout and next season. Also try a loss, then reload.
5. On the field, recover a banner or remain nearby for an ally to pick it up. Ask a mixed division for shields and blunt weapons. Start a covering withdrawal, let archers retreat, try leaving with an enemy nearby and then make a clean break. Repeat with gamepad and touch.
6. On either wall, try a ladder landing, a continuous stair climb, a melee exchange and the end platform. Assign different assault routes, lose an engine and reassign its crew. Defend a town with 24 or more soldiers on the plan, an allied lord close outside the settlement and a reserve. Let relief arrive and choose an early fallback. Try both sides of the inner gate and fight until the last street reserves enter.

### Implementation checks on 25 December 2026

Codex ran the real-scene tests in the Unity Editor. The early suite caught camera facing on the rampart, an ally removing newly formed deserters during the daily sweep and a literal number in a translation. Rendered review also exposed sideways movement at the top stair and a missing mixed-origin translation. These were corrected. The attacking inner-gate test now verifies that all street reserves enter before victory. The focused `EightThirteenDetail` run passed 22 of 22. Its captures include `thirteen-orders`, `thirteen-rampart` and `thirteen-inner` under `Logs/Previews`. The Field book pages use the `page-records`, `page-service`, `page-rivals` and `page-championship` names and the usual large-text and Chinese variants.

### Final verification on 25 December 2026

Codex ran Unity 6000.3.2f1 in Play Mode. `EightThirteenFinal` passed **354 of 354** in 326.3 seconds, including all 18 Thirteen tests, the campaign film, previews, charge pairs and siege probe. No skips or failures. After removing two duplicate Chinese entries, `EightThirteenSecond` passed **23 of 23** in 42.8 seconds with the Thirteen tests, page language tour, translation checks, wall defense and the second probe set. No player build.

The recorded captain won at 62.4 seconds, including 56 seconds in combat. The result screen listed six allied losses, 24 enemy losses and two wounded. Checked the final frame, field orders, wall and gate, and the Field book pages in normal and enlarged layouts, including Chinese. The 24 staged cavalry pairs completed without timeout. The morale effect triggered in all 24 enabled trials and changed no winners. The charging side won each staged fight in both versions.

| Probe group | Outcome and simulated seconds |
| --- | --- |
| Siege, small through large | Lost 84, won 88, won 114 |
| Hold, small, medium, even and large | Lost 91, lost 84, won 109, lost 101 |
| Assault without engines, medium and strong | Won 157, won 63 |
| Open field, even, bows, riders and large | Won 70, won 85, lost 88, won 89 |

All 13 trials ended within 240 seconds. Winners matched the previous seven-feature sample. The mounted field encounter lasted 11 seconds longer. Each result is a single run with the probe captain. The large-town fallback and gate tests separately drive the captain and selected troops through scripted steps. Their success establishes that the phases work. A continuing campaign and human balance checks remain useful, particularly in large defenses.

## Manual checks for the twelve

The [implementation ledger](Agents/Twelve.md) links the feature groups to recovery checkpoints. The focused Play Mode filter is `Twelve;TheNewPages;LanguageTests;KeepsCanBeStarvedOut;TheCaptainChooses`. Use a separate test campaign for manual play.

1. Turn on **Inspect ranks** in Formation before an open rout battle. Walk, turn, select two divisions in succession with G, and place each with E. Confirm the clock and enemy stay still until Attack. Try the placement button on pause too.
2. Give six foot soldiers pikes. Face approaching riders and select **Brace spears** under Field orders. Check both ranks face forward. Repeat with swords and compare a side attack. A normal movement order ends the brace.
3. Defend a keep and a town. Cycle **Defense** separately for foot and bows. Check stair access and tower fire, both ladder assignments, gate, reserve and return to ordinary orders. In a large town check the transition inside.
4. Under **Company → Field book → Company affairs** appoint four elites and try a fifth. Watch a guard intercept a foe. Check that a wounded soldier returns and a fallen veteran appears once in the roll. Assign two companions to commands and check their shared record after victories and losses.
5. Meet lords of different temperaments in open fights against eight or more veteran-difficulty troops. Watch the opening and the change on contact. Use **Request aid** with an available ally nearby. Check the delay, single arrival and permanent losses.
6. Sign on for five battles. Save and reload between sorties, follow the same lord and earn three surviving victories. Check the fine sword at discharge. Leave a second term early and check no reward is issued.
7. Lose a companion to a hostile lord. Open **Prisoner exchange** with soldiers from the same house or a lord in your column. Rescue the companion, check the ledger after reloading, and try defeating the captor in a separate run.
8. At an enemy siege camp, inspect **Siege terms** with too few troops, then sufficient troops and money. Verify the difference between waiting, safe passage and paid evacuation, including the destination garrison and absence of combat loot.
9. Win against cavalry with one riderless surviving horse and a downed horse. Inspect **Pack → Share the spoils**. Test a full pack, taking a real item, saving and selling the rest. Check that arena bouts and service do not issue battlefield loot.

# Project status

Last updated 2026-12-25 by Claude.

## Active work

Claim an area here before editing it; remove the row when done.

| Agent | Area or files | Task | Since |
| --- | --- | --- | --- |
| - | - | - | - |

The [handover](HANDOVER.md) records the previous release. This page covers the latest changes. This repository is the only place to continue the work. Codex's old working copy, `Documents/ChatGPT/MBClone` under the user's home folder, lacks later fixes. Do not copy files from it over this repository.

## Current state

**Playable in the Unity Editor.** Everything is committed on the local branch `briarwatch-v2`, including *Newest changes*. Nothing has been pushed or built.

The user chose to keep the same captain for each campaign. Single-player and magic remain the focus. Art and builds are deferred.

The [reference comparison](../ReferenceComparison.md) traces the changes to the three reference games and lists what still differs.

**Newest changes**, finished on 2026-12-24 and committed on 2026-12-25. They close gaps A to J of the fourth review, all chosen by the user:

- **Soldiers in battle:** riders charge through, turn and charge again. Horse archers and javelin riders circle. Soldiers raise shields under arrows. Commanders and sergeants choose a shieldwall, square or wedge. See `Cavalry.cs`.
- **Captains of divisions:** companions lead, train and rally a division. L with one division selected hands over only that one. See `Captains.cs`.
- **Companions:** twelve, with four offices, opinions, friends and rivals. Unhappy ones leave. See `Retinue.cs`.
- **Recruits** keep the people, arms and strengths of their home. See `Peoples.cs`.
- **After a conquest:** spare, plunder or ruin. Settlements have loyalty, and unhappy ones revolt. See `Unrest.cs`.
- **Mercenary companies and claimants:** three of each. A claimant's cause has its own ending. See `Companies.cs` and `Causes.cs`.
- **Smaller things:** four more kinds of contract, practice bouts, eight books and a record. See `Ledger.cs`.
- **Larger world:** 24 settlements and 18 lords on almost twice the area. Older saves gain the new land and lords.
- **Changed on the way:** the whole map fits in its window. The People, Council, help and encyclopedia pages have room for more lines. A house with little land raises more men.

**Before that, in `6aaec45`:**

- **Battlefield and pace:** open fields of 100 to 152 m with hills and groves, armies that start 36 to 88 m apart, and soldiers who wear each other down slowly. Sergeants lead until the captain's first order. See `Country.cs`.
- **Armies:** up to 100 a side, companies of up to 80, and larger lords' armies, garrisons and raider bands.
- **Allies:** every friendly lord nearby joins, with a second line for those who find no place.
- **War on the map:** battles between lords and sieges last. The player can take a side or break a siege. Lords besiege towns and keeps more often. See `Strife.cs`.
- **Leading an army:** a marshal or ruler calls the lords and sends them out, on a new page. Another marshal may call the player. See `Summons.cs`.
- **Vassals:** companions can become lords under the player's own banner. See `Vassals.cs`.
- **Life in battle:** banner bearers, war cries and cheering, with two new generated sounds. See `Ranks.cs`.
- **Changed on the way:** company mages know Ember instead of Rime by default. The last mages of a battle close in. A ring in the open needs twice as many people as the enemy.

**Earlier, in `aa86c48`:**

- **Spells:** Ward, Lightning, Icewall, Blink and Summon, and Comet, a ritual for three to five casters. Enemy mages use them too. See `Sorcery.cs`.
- **Sieges:** an old stretch of wall that can be breached, engines that can be destroyed, stones thrown from the wall, and a last fight in the great hall of a keep. A mangonel in a siege camp wears the wall down from day to day. See `Breach.cs`.
- **Diplomacy:** regard, gifts, trade pacts, alliances with calls to war, and a council of lords that votes on war, peace, pacts, laws and land. Opened from Council. See `Envoys.cs`.
- **Soldiers:** when only a few are left on both sides, a mage who only knows frost closes in. Such fights could go on forever before.

**Earlier, in `291d8e1`:**

- **Weapons:** 16 melee and 12 ranged weapons, eight of them magic, each with its own trait. They are sold on the new Arms page, opened from Captain. Veterans and elites of every house carry some of them.
- **Movement:** ride any horse without a rider, jump, crouch, and first-person view.
- **Float:** a spell for the captain that uses mana for as long as it lasts, about ten seconds from full.
- **Orders:** face a direction, and hand command to a companion or sergeant. Soldiers on Hold now defend their ground.
- **Fortified camp:** fight from behind stakes when attacked in the open, for one load of timber.
- **Skills** grow with use, up to 10.
- **Film:** the optional test `CampaignFilm` records an ambush and its battle. See [memory/battle-film.md](memory/battle-film.md).
- **Keys:** Space now jumps, and rallying the company moved from Space to T.

**Earlier, in `a080716`:** the 19 gaps from the first review were closed.

- **Start:** character creation offers House Tide or an independent captain, who can take paid contracts from any house.
- **Battles:** enemy soldiers carry the arms of their house. Kicks and shield bashes, breaking off with your survivors, reinforcements, and divisions that can be split.
- **Sieges:** towns have walls. A siege tower can be built, and a ballista guards strong gates.
- **Captain:** 32 perks, armor pieces for head, hands and legs, and forged weapons with special parts.
- **Company:** your own garrisons, companions' parties, chosen caravan routes, four kinds of food, and orders for weapons.
- **Lords:** tempers, captured lords who can be kept, and peace offers.
- **Map:** villagers and traders on the roads, and lords who burn villages.
- **Afterwards:** a battle report, loot you choose, saved copies, tournaments with teams, riders and bets, and an encyclopedia.

**Earlier:**

- **Promotion trees** let every recruit choose between two veteran roles, and every veteran between two elite roles, with names for each house.
- **Field equipment** gives the captain, companions and each division and rank four carried items and two spells. Weapons, shields and ammunition take slots; armor and horses do not. Everyone can learn magic, but each spell needs enough magic power. Soldiers run out of ammunition and then fight hand to hand.
- **Company and Captain** now show wounded regulars, their next return day and seven separate proficiencies earned in battles. Only fit regulars deploy.
- **Market** now includes dated prices and direct marches, town banking, weapon recipes, smithing orders and workshop storage. Use Pack to confirm smelting. Production is optional.
- **Formation orders** now include a shield wall and directed charges. Aim at an enemy when issuing Charge to mark that division for the selected troops.

- **Modes:** story campaign with three save slots, custom battle up to 100 vs 100, quick battle, duel, practice and a ten-step tutorial.
- **Combat:** directional strikes and guards, charged strikes and feints, shields that wear out, armor, hit zones, weapons in four qualities, spells, and three breeds of horse.
- **Troops:** infantry, archers, cavalry and mages in three ranks, with different names and strengths for each house. Group orders, formations, morale, and routes around obstacles. Enemy armies have a commander who flanks, regroups and withdraws.
- **Maps and objectives:** pass, quarry, orchard, ford and hamlet, at four times of day, in clear weather, rain, snow or fog; rout, control, defend, siege, hold (a keep, from its walls) and duel.
- **Campaign:** lords who travel, fight and take land; allegiance, fiefs, marriage and an own banner; loot, capture and prisoners; crime, taverns, smiths and tournaments; the Tide story, contracts, and companions who fight and level up.
- **Campaign, second round:** character creation and difficulty; seven kinds of contract; ambushes; siege camps with engines, hunger and sallies; buildings, governors, laws, land grants, feasts and rebellion; six goods, workshops and caravans; prisoners who can be recruited.
- **Campaign, third round:** an open map with eight landmarks, marching, sight and raider bands; company size tied to renown; lords who grow, gather and ally against a strong ruler; stories for every house, the player's own banner and each companion; a guide and help pages.
- **Battles:** lords fight in person, garrisons and storming parties have a commander, the company fights on when the captain falls, and battles in the open can be fought without playing them.
- **Settlements:** separate layouts for towns, villages and keeps, each with an interior.
- **Options:** volumes, look speed, view angle, text size, English or Simplified Chinese, screen, detail, and rebinding of every key, orders included. Gamepad and touch can give every troop order, and a gamepad can use every menu.
- **Audio:** sounds with direction and distance. 18 sounds and three music loops, 18 of these files generated by `Tools/make_audio.py`.

Rules and values: [Docs/Skirmish.md](../Skirmish.md). User decisions and direction: [memory/product-direction.md](memory/product-direction.md).

`Assets/Scripts/BehaviorTree/BehaviorTreeNode.cs` is an empty stub. Soldier AI lives in `Command.cs` and `Tactics.cs`.

## Verification

| Check | Result | Source |
| --- | --- | --- |
| Play Mode suite | 256 tests: 246 passed, 0 failed, ten optional ones skipped. Run in two halves at the same time, in two copies of the project. Unity 6000.3.2f1. | Verified by Claude on 2026-12-24, on the current code |
| Optional tests | `CompanyPreviews` passed. The others were last run before the newest changes and not repeated | Verified by Claude on 2026-12-24 |
| Battle balance | With an idle captain, even battles in the open are won about a third of the time with 12 a side and nearly always from 25 a side. Sieges are won, small keep defences mostly. See the first table in [Playtesting.md](../Playtesting.md) | Measured by Claude on 2026-12-24 |
| Screen review | The new and changed pages in English, captains in front of their divisions, and the practice yard. The Chinese pages were checked for missing text only | Claude, on 2026-12-24, from screenshots |
| Campaign balance | Simulated only: see *Balance* below | Measured by Claude, 2026-12-24, with temporary probes that are not in the project |
| Windows x64 build, in `Builds/Briarwatch/` | **Out of date.** Built before the current changes. Do not rebuild until the user asks | |
| Sounds and music | Generated and loaded. Nobody has listened to them | |
| Manual playthrough | Not done | |
| Chinese text | Automated screen and randomized campaign checks passed. Fluent human review remains outstanding. | |
| Resolution, full screen, detail and vertical sync options | Shown on the page, but no test covers them and nobody has tried them in a player build | |
| Gamepad and touch controls | A simulated gamepad gives orders and uses the menus. Not tested on devices | |

## Known issues

- Sending everybody forward at once loses even battles of 50 a side. That is intended, but nobody has tried how it feels.
- All three keep defences of 82 against 96 or 97 were lost. Large defences may be too hard.
- Defending your own banner against equal or slightly larger numbers was lost all 12 times with an idle captain. It is won against 19. An active captain has not been measured.
- House Tide ends strongest in most simulated wars, with about 10 of 24 settlements after 300 days. Its corner of the map is easier to hold.
- Going back to `6aaec45` with a save written now has not been tried. Such saves hold 24 settlements, 18 lords and twelve companions, and the old code expects 15, nine and four.
- Trading on the larger map pays about half as much again as before, or more: 400 crowns became 1,430 and 1,930 in 60 days.
- When many companions stand together in battle, their names overlap.
- At the largest text size, buttons with a name and a price wrap onto two lines in the Market.
- Saves written by the new code hold weapons and skill progress that older code does not know. Going back to `a080716` with such a save has not been tried.
- In first person, allies who stand close can fill the view. In the great hall this also happens in third person.
- Rime hardly hurts anyone when a soldier casts it. It mostly slows. Enemy mages of House Tide still use it.
- Saves written now hold regard, pacts and votes that `291d8e1` does not know. Going back with such a save has not been tried.

### Balance

No manual playthrough has been recorded. These are Claude's simulation results from 2026-12-24. All were measured with the current rules.

- **Growth:** a captain who wins a fight every day has 30 renown between days 11 and 18, 60 between days 18 and 27, and 100 between days 26 and 41.
- **War:** in 300 days about 67 settlements change hands, with 350 battles between lords, 82 sieges (32 succeed) and 8 revolts. No house was eliminated in 20 wars.
- **Marches:** 1.8 to 2.5 days for an average journey, longer with a large company.
- **Trade:** 400 crowns become 1,430 to 1,930 in 60 days after wages.
- **Theft** at home for 30 days: 240 crowns become 0, or 600 with high scouting, and renown falls to 0.

Battles against walls depend on small differences; see [memory/siege-balance.md](memory/siege-balance.md).

## Next steps

Suggestions, not yet agreed with the user:

1. Play through the manual checks in [Playtesting.md](../Playtesting.md) and tune the balance. This is now the most useful step.
2. Decide from play whether the ballista should shoot less often, and whether the new pace feels right: `Skirmish.Grind` sets it.
3. The [reference comparison](../ReferenceComparison.md) lists the few gaps left. The user has seen them and has not chosen them. Do not suggest what the user called "too rpg"; see [memory/product-direction.md](memory/product-direction.md).
4. Test a gamepad and a touch screen, and ask a fluent reader to check the Chinese.
5. Build the player, when the user asks.
6. Real art, animation and sound. The user said the art can wait.

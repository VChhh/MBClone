# Project status

Last updated 2026-12-24 by Claude.

## Active work

Claim an area here before editing it; remove the row when done.

| Agent | Area or files | Task | Since |
| --- | --- | --- | --- |
| | | None | |

The [handover](HANDOVER.md) records the previous release. This page covers the latest changes. This repository is the only place to continue the work. Codex's old working copy, `Documents/ChatGPT/MBClone` under the user's home folder, lacks later fixes. Do not copy files from it over this repository.

## Current state

**Playable in the Unity Editor.** Everything is committed on the local branch `briarwatch-v2`, including *Newest changes*. Nothing has been pushed or built.

The user chose to keep the same captain for each campaign. Single-player and magic remain the focus. Art and builds are deferred.

The [reference comparison](../ReferenceComparison.md) traces the changes to the three reference games and lists what still differs.

**Newest changes**, committed on 2026-12-24 after `291d8e1`:

- **Spells:** Ward, Lightning, Icewall, Blink and Summon, and Comet, a ritual for three to five casters. Enemy mages use them too. See `Sorcery.cs`.
- **Sieges:** an old stretch of wall that can be breached, engines that can be destroyed, stones thrown from the wall, and a last fight in the great hall of a keep. A mangonel in a siege camp wears the wall down from day to day. See `Breach.cs`.
- **Diplomacy:** regard, gifts, trade pacts, alliances with calls to war, and a council of lords that votes on war, peace, pacts, laws and land. Opened from Council. See `Envoys.cs`.
- **Soldiers:** when only a few are left on both sides, a mage who only knows frost closes in. Such fights could go on forever before.

**Before that, in `291d8e1`:**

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

- **Modes:** story campaign with three save slots, custom battle up to 50 vs 50, quick battle, duel, practice and a ten-step tutorial.
- **Combat:** directional strikes and guards, charged strikes and feints, shields that wear out, armor, hit zones, weapons in four qualities, spells, and three breeds of horse.
- **Troops:** infantry, archers, cavalry and mages in three ranks, with different names and strengths for each house. Group orders, formations, morale, and routes around obstacles. Enemy armies have a commander who flanks, regroups and withdraws.
- **Maps and objectives:** pass, quarry, orchard, ford and hamlet, at four times of day, in clear weather, rain, snow or fog; rout, control, defend, siege, hold (a keep, from its walls) and duel.
- **Campaign:** nine lords who travel, fight and take land; allegiance, fiefs, marriage and an own banner; loot, capture and prisoners; crime, taverns, smiths and tournaments; the Tide story, contracts, and companions who fight and level up.
- **Campaign, second round:** character creation and difficulty; seven kinds of contract; ambushes; siege camps with engines, hunger and sallies; buildings, governors, laws, land grants, feasts and rebellion; six goods, workshops and caravans; prisoners who can be recruited.
- **Campaign, third round:** an open map with 15 settlements, eight landmarks, marching, sight and raider bands; company size tied to renown; lords who grow, gather and ally against a strong ruler; stories for every house, the player's own banner and each companion; a guide and help pages.
- **Battles:** lords fight in person, garrisons and storming parties have a commander, the company fights on when the captain falls, and battles in the open can be fought without playing them.
- **Settlements:** separate layouts for towns, villages and keeps, each with an interior.
- **Options:** volumes, look speed, view angle, text size, English or Simplified Chinese, screen, detail, and rebinding of every key, orders included. Gamepad and touch can give every troop order, and a gamepad can use every menu.
- **Audio:** sounds with direction and distance. 16 sounds and three music loops, 16 of these files generated by `Tools/make_audio.py`.

Rules and values: [Docs/Skirmish.md](../Skirmish.md). User decisions and direction: [memory/product-direction.md](memory/product-direction.md).

`Assets/Scripts/BehaviorTree/BehaviorTreeNode.cs` is an empty stub. Soldier AI lives in `Command.cs` and `Tactics.cs`.

## Verification

| Check | Result | Source |
| --- | --- | --- |
| Play Mode suite | 215 tests: 207 passed, 0 failed, eight optional ones skipped. Run in two halves, one in this checkout and one in a copy. Unity 6000.3.2f1. | Verified by Claude on 2026-12-24, on the current code |
| Optional tests | `PreviewFrontier`, `NewPagePreviews`, `SiegePreviews`, `SpellPreviews`, and `SiegeProbe` with and without `-second` passed. `Preview`, `ArsenalPreviews` and `CampaignFilm` were not repeated | Verified by Claude on 2026-12-24. `SiegeProbe` ran on the current code, the pictures before a last small change to frost mages |
| Battle balance | Even sieges may be slightly easier on both sides: 7 wins of 7 instead of 5, and 6 instead of 4 in defence. `SiegeProbe` gives the same open battles as before. See [Playtesting.md](../Playtesting.md) | Measured by Claude on 2026-12-24 |
| Screen review | The envoys page in English, large text and Simplified Chinese, the spell chapter, the grid of spells, the old wall, the breach, the great hall, and every new spell | Claude, on 2026-12-24, from screenshots |
| Campaign balance | Simulated only: see *Balance* below | Measured by Claude, 2026-12-24, with temporary probes that are not in the project |
| Windows x64 build, in `Builds/Briarwatch/` | **Out of date.** Built before the current changes. Do not rebuild until the user asks | |
| Sounds and music | Generated and loaded. Nobody has listened to them | |
| Manual playthrough | Not done | |
| Chinese text | Automated screen and randomized campaign checks passed. Fluent human review remains outstanding. | |
| Resolution, full screen, detail and vertical sync options | Shown on the page, but no test covers them and nobody has tried them in a player build | |
| Gamepad and touch controls | A simulated gamepad gives orders and uses the menus. Not tested on devices | |

## Known issues

- Open battles may be slightly harder since enemies carry the arms of their house: 9 wins in 28 instead of 13, with an idle captain. This could be chance.
- At the largest text size, buttons with a name and a price wrap onto two lines in the Market.
- Saves written by the new code hold weapons and skill progress that older code does not know. Going back to `a080716` with such a save has not been tried.
- In first person, allies who stand close can fill the view. In the great hall this also happens in third person.
- Rime hardly hurts anyone in armor when a soldier casts it, about 1 damage. It mostly slows.
- Saves written now hold regard, pacts and votes that `291d8e1` does not know. Going back with such a save has not been tried.
- House Ash often leads around day 100 in simulated wars, with about 8 of 15 settlements. It evens out later.

### Balance

No manual playthrough has been recorded. These are Claude's simulation results from 2026-12-24, with the current rules.

- **Growth:** a captain who wins a fight every day has 30 renown by about day 18, 60 by day 29 and 100 by day 42.
- **War:** about 85 to 110 settlements change hands in 300 days, or 53 to 70 if a vassal always asks the council for peace and alliances, no house is eliminated, and the largest army has 16 to 53 men.
- **Marches:** 1.5 to 2.1 days for an average journey, with an interruption every three to five days.
- **Trade:** 400 crowns become 760 to 1,110 in 60 days after wages.
- **Theft** at home for 30 days: 240 crowns become 0, or 390 with high scouting, and renown falls to 0.

Battles against walls depend on small differences; see [memory/siege-balance.md](memory/siege-balance.md).

## Next steps

Suggestions, not yet agreed with the user:

1. Play through the manual checks in [Playtesting.md](../Playtesting.md) and tune the balance. This is now the most useful step.
2. Decide from play whether the ballista should shoot less often, and whether open battles are too hard.
3. Close the gaps left under *Gaps still open* in the [reference comparison](../ReferenceComparison.md), once the user has chosen. Do not suggest what the user called "too rpg"; see [memory/product-direction.md](memory/product-direction.md).
4. Test a gamepad and a touch screen, and ask a fluent reader to check the Chinese.
5. Build the player, when the user asks.
6. Real art, animation and sound. The user said the art can wait.

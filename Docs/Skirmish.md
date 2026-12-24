# Briarwatch • Design and rules

## Direction
A one-battle, third-person action game in a sunlit mountain pass. Faceted iron helms, pine groves and long pennants make the two companies readable from a distance.

| Role | Swatch |
| --- | --- |
| Pine and shadow | #20343D |
| Meadow | #93A861 |
| Worn path | #C9A56B |
| Guard | #168C95 |
| Raiders | #C24436 |
| Linen and steel | #EDE1BF |
| Gilt and fire | #FFBE54 |

The captain wears a tall plume and mantle. Infantry carry shields. Archers have curved bows. The practice target wears concentric rings and stays out of the victory count.

## Scene and code

The first build scene is [Briarwatch](../Assets/Scenes/Briarwatch.unity). The TerrainLoader object has both the original loader and a Skirmish component. The loader creates the terrain from TestStaticBattlefield. Skirmish starts later and samples the flattest clearing. The local meadow mesh follows the heightfield and the original collider handles movement. The source TerrainData and the two terrain example scenes are unchanged.

| Area | Responsibility |
| --- | --- |
| [Skirmish](../Assets/Skirmish/Skirmish.cs) | Owns the match and its clock: setup, spawning, pause, restart. A partial class, continued in the next three files. |
| [BattleRules](../Assets/Skirmish/BattleRules.cs) | Player control, spells, damage, horse collisions, objectives, victory and defeat. |
| [Command](../Assets/Skirmish/Command.cs) | Deployment, troop orders, soldier decisions and spacing between soldiers. |
| [Campaign](../Assets/Skirmish/Campaign.cs) | Links battles to the campaign and draws its screens. |
| [Marches](../Assets/Skirmish/Marches.cs) | Campaign rules and save files. Plain C#, tested without a scene. |
| [Realm](../Assets/Skirmish/Realm.cs) | Lords and their armies, wars between houses, allegiance, marriage and prisoners. Part of `Marches`. |
| [Stores](../Assets/Skirmish/Stores.cs) | Loot, gear quality, troop ranks, companions' growth, crime, taverns and tournaments. Part of `Marches`. |
| [Tales](../Assets/Skirmish/Tales.cs) | Characters, story chapters, contracts and standing. Part of `Marches`. |
| [Dominion](../Assets/Skirmish/Dominion.cs) | Buildings, governors, land grants, laws, feasts, rebellion, workshops and caravans. Part of `Marches`. |
| [Errands](../Assets/Skirmish/Errands.cs) | Kinds of contract, tasks from lords, ambushes and siege camps. Part of `Marches`. |
| [Origins](../Assets/Skirmish/Origins.cs) | Character creation, difficulty and the save slot page. |
| [Warlord](../Assets/Skirmish/Warlord.cs) | The enemy commander in open battles. |
| [Salvage](../Assets/Skirmish/Salvage.cs) | Ammunition and weapons left on the field. |
| [Words](../Assets/Skirmish/Words.cs) | Translates the interface with the files in `Resources/Languages`. |
| [Visit](../Assets/Skirmish/Visit.cs), [People](../Assets/Skirmish/People.cs) | Walking around a settlement, its three layouts, interiors and villagers, and the tournament ground; the journal, conversation and ending screens. |
| [Siege](../Assets/Skirmish/Siege.cs) | The ram, mangonel, ladders and the soldiers who use them. |
| [Options](../Assets/Skirmish/Options.cs) | Player preferences, the options pages and the tutorial. |
| [Climate](../Assets/Skirmish/Climate.cs) | Ground colors for each region, the light at each hour, weather and the river. |
| [Fighter](../Assets/Skirmish/Fighter.cs) | Health, movement, guarding, shields, attack timing, staggering and death. |
| [Armory](../Assets/Skirmish/Armory.cs) | Weapons, armor, hit zones, melee contact and damage. Weapon values live in [BriarwatchArmory](../Assets/Skirmish/Resources/BriarwatchArmory.asset), which overrides the defaults in the script. |
| [BattlePlan](../Assets/Skirmish/BattlePlan.cs), [Deployment](../Assets/Skirmish/Deployment.cs) | The settings for one battle, and starting formations. |
| [Tactics](../Assets/Skirmish/Tactics.cs) | Formation shapes, target choice and route following. |
| [Fortifications](../Assets/Skirmish/Fortifications.cs) | Obstacles, the siege gate, objectives and the runtime NavMesh. |
| [Projectiles](../Assets/Skirmish/Projectiles.cs) | Traces the aim ray, shoots from the character and sweeps each step against target bounds and scenery. Allies block shots only when friendly fire is on. |
| [BattleInput](../Assets/Skirmish/BattleInput.cs) | Clones the existing Player action map for each encounter, extends it locally and disposes it on exit. Also key rebinding, and troop orders on a gamepad. |
| [ChaseCamera](../Assets/Skirmish/ChaseCamera.cs) | Manually drives a Cinemachine shoulder camera after movement. Zoom with the bow for precision. |
| [BattleHud](../Assets/Skirmish/BattleHud.cs) | Creates the combat HUD. [Camp](../Assets/Skirmish/Camp.cs) adds the menus, results and tactical map. |
| [CombatAudio](../Assets/Skirmish/CombatAudio.cs) | Plays music, and sounds from their direction and distance. [make_audio.py](../Tools/make_audio.py) generates all of them except `Shield`, `Focus` and `Snap`. |
| [Battlefield](../Assets/Skirmish/Battlefield.cs), [Models](../Assets/Skirmish/Models.cs), [FighterView](../Assets/Skirmish/FighterView.cs) and [Steed](../Assets/Skirmish/Steed.cs) | Build and animate the temporary scenery, weapons, uniforms and horse. |

## Rules and tuning

### Combat

| Weapon | Light | Heavy | Reach (m) | Damage type | Shield |
| --- | --- | --- | --- | --- | --- |
| Sword (named Sabre in battle) | 38 | 68 | 2.75 | Cut | Yes |
| Pike | 41 | 72 | 3.65 | Pierce | No |
| Maul | 48 | 82 | 2.4 | Blunt | No |
| Axe | 43 | 74 | 2.48 | Cut | Yes |

* **Damage** rises when closing on the target and with a charged strike, up to 38% more at full charge. A quick return cut adds 6. Soldiers deal 40% of the captain's base weapon damage.
* **Strikes and guards** have four directions: right, left, high and thrust. The pike always thrusts. A matching guard stops all damage. A mismatched shield still absorbs three quarters. Assisted guard matches the incoming direction for you.
* **Shields** start at 90 and wear down with every blocked hit.
* **Hit zones:** head hits deal 1.5 times the damage and leg hits 0.72 times. Armor then subtracts a fixed amount.
* **Health:** captain 180, cavalry 105, infantry 80, mage 60, archer 55, practice target 100, horse 110 (courser 85, destrier 170). A horse that falls cannot be ridden again in that battle.
* **Quality:** worn gear works at 0.9 times normal, fine at 1.1 and master at 1.22. This applies to weapon damage and horse health. Armor stops 2 less, 2 more or 4 more damage instead.
* **Horses:** a courser is 20% faster than a cob, and a destrier 7% slower.
* **Ranged:** bow 48 damage with 18 shots, crossbow 70 with 12, javelin 60 with 8. The Hunter class carries six more. Shots have travel time and drop.
* **Riding:** fast horses knock enemies down. A pike above 7 m/s is couched for a much stronger hit. A braced pike stops a charge.

### Magic

Mana regenerates at six per second from a maximum of 100. Spells share a three-second recovery, except Starbolt.

| Spell | Mana | Effect |
| --- | --- | --- |
| Ember | 35 | 55 fire damage within 3.9 m |
| Rime | 25 | 24 frost damage within 3.9 m, and slows for four seconds |
| Mend | 40 | Heals allies within 9 m by 32 |
| Rally | 30 | Hastens allies within 9 m for seven seconds and restores their courage |
| Starbolt | 50 | 105 damage within 1.25 m. Takes 1.15 s to prepare, five seconds to recover, and breaks if you guard, dodge or are hit |

Damage from enemy and allied mages is halved.

### Field and weather

* **Maps:** pass, quarry, orchard, ford and hamlet. The ford has a river with a bridge; wading cuts speed to 60%.
* **Rain:** bows deal 80% damage and Ember 44 instead of 55.
* **Snow:** everyone moves at 90% speed.
* **Fog and night:** soldiers make out targets within 13 m in fog and 16 m at night, instead of 30 m.
* **Pickups:** a fallen archer leaves five shots, and your own missed shots can be collected, up to the number you started with. Fallen infantry and cavalry leave their weapon, which the captain can swap for the rest of the battle. At most 40 items stay on the ground. Duels have none.

### Enemy commander

In a Rout battle, an enemy side of eight or more has a commander, except at Recruit skill. It opens by riding around the flank (a quarter or more riders), holding and shooting (two fifths or more archers and mages) or advancing in line. It falls back once to regroup when fewer than 45% remain and it is outnumbered 1.4 to 1, which restores 30 courage. It withdraws when outnumbered more than 2.5 to 1 after that.

### Objectives

| Objective | Win | Lose |
| --- | --- | --- |
| Rout | Defeat every enemy, including reserve waves | The captain dies |
| Control | Hold the ring for 15 s | The captain dies |
| Defend | Survive 75 s, or defeat every enemy | Enemies hold the banner for 12 s, or the captain dies |
| Siege | Get past the wall, then hold the keep for 10 s | The captain dies |
| Hold | Defeat every enemy | Enemies hold the keep for 12 s, or the captain dies |
| Duel | Defeat the challenger, or three in a tournament | The captain dies |

If the captain dies on the same step as a win, the battle is lost.

### Sieges

* **Gate:** 1,200 HP. The ram deals 55 every 2.4 s, a mangonel stone 60, the captain 16 or 34 (heavy), and other soldiers 2 per swing.
* **Engines:** in the campaign they must be built first. Custom battles always have both. Without a ram, three quarters of the infantry climb at once.
* **Opening the gate:** two or more attackers inside, who outnumber the defenders beside the gate for 4 s, open it.
* **Ram:** soldiers push it to the gate. It moves faster with up to four beside it, and stops when nobody is.
* **Mangonel:** fires every 9 s at archers on the wall, then at the gate. The captain can stand beside it and press E to aim a shot. Stones deal 60 blunt damage within about 2.4 m. A standing wall shields people on its far side.
* **Ladders:** two, each taking 2.9 s to climb. With a ram, a quarter of the infantry climbs once the gate falls below 40%.
* **Defenders:** up to 16 archers stand on the wall, where they take 30% damage, their arrows deal 1.6 times as much, and melee cannot reach them. The rest wait behind the gate.
* **Holding a keep:** the same battle with the sides swapped. Your archers take the wall. You start inside, and can stand on the wall and walk along it. Half the garrison fights beside you.

### Morale

A death costs nearby comrades up to 14 courage. In an army of more than eight, the cost shrinks in proportion to its size. Soldiers flee below 18.

### Troop ranks

Each house has its own names for recruits, veterans and elites, and favors one kind of troop: Tide archers, Thorn cavalry and Ash mages. Each rank adds 2 power, 3 skill, 1 focus and 12 health, with better armor. Tide adds 5 more health per rank, Thorn 1 more power and Ash 1 more focus. A veteran costs 14 crowns and one training point, an elite 30 crowns and two. Recruits die first when losses are counted.

### Campaign

* **Character:** a name, looks, banner color and one background. Soldier: 1 power and two veterans. Merchant: 120 crowns and 1 trade. Hunter: 2 weapon skill and a crossbow. Scholar: 2 focus. Noble: 10 renown and 1 riding.
* **Difficulty:** can be changed at any time on the Council page. Gentle: you take 60% damage, and enemies are a fifth fewer and unskilled. Fair is the intended balance. Harsh: you take 125% damage, and enemies are a fifth more numerous and always elite.
* **Story:** seven steps, starting with Ilyse in Saltmere and ending with a choice of three endings. It needs one victory, three loads of iron, and the keeps at Red Arch and Starfall. Play can continue afterwards. A side goal is to become marshal, which takes 30 renown and all three keeps.
* **Lords:** three for each house, each with an army. They move on most days, gather men at home, fight each other and take settlements. The towns Saltmere, Ochre Bay and Brasswell never fall to them, and lords on your side leave enemy keeps to you. A beaten lord usually escapes, and otherwise is held for seven days.
* **Meetings:** a hostile lord with more than two thirds of your numbers stops you. Fight, pay 20 crowns plus 4 per man, or try to slip away. After beating a lord, take a 140 crown ransom or release them for 20 favor.
* **Allegiance:** the game starts with Tide. With 20 renown and a truce, swear to another house in one of its settlements. With 30 renown, raise your own banner. The Tide story waits while you serve anyone else, and holding all three keeps then gives a different ending. Conquests become your fiefs as your renown grows, and pay extra.
* **Favor:** grows by 8 per gift of silk (one every six days for each lord), 6 per battle beside a lord and 20 for a release. Lords ride along at 10, join you at 30 if you are a marshal or ruler, and marry you at 40 if you have also done something for them.
* **Truces:** eight days for 70 crowns, plus 45 for each other truce bought from that house recently. One is forgotten every 12 days.
* **People:** one notable in each settlement, and four companions who cost 85 crowns, or nothing at 20 standing in their home. Sela rescues a casualty per battle, Orin improves riding and aim, Bram adds a training point per victory, and Vey adds 3 focus. They fight beside you, gain levels, can wear gear from your pack, and rest four days after falling.
* **Contracts:** up to three at once. Notables ask you to deliver goods (each worth its price plus 10), escort a wagon (60 crowns), win a battle (85), clear a raiders' camp (95) or free a prisoner (120). All but deliveries pay 10 more per level. Camps are attacked at night with your best eight soldiers and prisons with your best four; a prison break also earns a 30 crown bounty. Lords ask for goods, a letter carried (55) or a rival defeated (160 plus 10 per level), and change their request every four days.
* **Contract terms:** Finishing one gives 10 standing and 35 experience. Letting one expire costs 6 standing. Offers change every three days. Every 10 standing lowers prices by 1 crown, up to 3.
* **Visits:** walking around a settlement takes no time, and nobody can be hurt there. Towns, villages and keeps have different layouts and an interior. The innkeeper sells drinks, mercenaries and news. Town smiths improve gear up to fine for 80 crowns.
* **Trade:** six goods, worth 12 (grain), 23 (iron), 34 (silk), 17 (timber), 20 (salt) and 40 (wine) before local changes. Selling a lot in one place lowers its price for a while. Wagons hold 24, plus 1 per two soldiers and 4 per trade skill.
* **Ambushes:** raiders attack 38% of journeys with an escort, and 14% when you carry more than 12 loads. Fight, pay 25 crowns plus 5 per raider, or lose half the goods.
* **Workshops and caravans:** a workshop costs 260 crowns in a friendly town, one in each, and earns 6 plus prosperity a day, with 4 more for the town's best trade. It sells for 130. Up to two caravans, at 220 crowns, trade between friendly towns and pay on arrival. Each has a 14% chance of being lost on every step near an enemy lord.
* **Tournaments:** three rounds in a town, on foot. Each win pays 25 crowns and the champion gets a master piece. Entering takes a day, with four days between entries.
* **Crime:** stealing from a market may earn a 40 crown bounty, and raiding a village always earns 120. At 100 that house treats you as an enemy until you pay.
* **Skills:** power, weapon skill, focus and riding for combat. Leadership adds daily morale, trade improves prices, surgery saves one soldier per battle, and scouting helps with slipping away and stealing.
* **Ruling:** marshals and rulers give orders everywhere on their side, and others only in their own fiefs. Each settlement earns its prosperity times the tax rate, or tax plus 2 in a fief. Prosperity grows by 1 every nine days, up to 4.
    * **Buildings** take five days, one at a time in each place: market (120 crowns, prosperity up to 6), granary (90, 3 crowns a day), barracks (110, six more defenders) and, in keeps, walls (150, a gate 1.3 times as strong). Garrisons grow to 11 in a village, 16 in a town and 22 in a keep.
    * **Reinforcing** costs 45 crowns for four men, up to eight above that number.
    * **A governor** is a companion who stays behind. They add 2 crowns a day, plus 1 per three levels, and double the growth of the garrison.
    * **Granting land** to a lord gives 25 favor and halves its income to you. Your other lords lose 3. The three towns cannot be granted.
    * **Laws** change at most every eight days. Levy: four more defenders, falling standing. Markets: cheaper goods at home. Justice: rising standing, a fifth less income.
    * **Unrest:** under a ruler, lords without land lose 1 favor every six days. They complain at -9, and at -12 they leave with any land they hold.
* **Feasts:** a house holds one for four days, every 15 days in turn. Attending gives 5 favor with its lords. In a town or keep you rule, hosting costs 100 crowns and two loads of wine, at most every 15 days. It gives 8 favor with your lords, 4 renown and 15 morale.
* **Siege camps:** besiege an enemy keep before attacking it. From the second day the garrison loses a ninth of its men daily, at least one. A garrison of six or more has a 16% chance each day to attack your camp. A ram takes two loads of timber and two days, a mangonel three and three. After two days, a garrison of three or fewer, or a fifth of your numbers, surrenders for 5 renown. In the Tide story, Hob's ram travels with you.
* **Defending a keep:** hold the walls against a lord, or ride out and face them in the open with a seventh of their men missing.
* **Prisoners:** ransom them, or recruit one a day for 6 crowns and 3 morale, plus one per leadership.
* **Formation:** set on the Company page. Each companion can lead one division. Troops can use their standard kit and any equipment type the captain has bought.
* **Each day** costs wages and grain. Running short of either loses soldiers. Travel, rest and battles each take a day.
* **Winning** gives crowns, 10 renown, experience, training points and loot. The pack holds 12 pieces. **Losing**, or leaving a battle, costs 40 crowns and returns the company to a friendly settlement. If the captain falls, except when hunting raiders, they are also held for three days and lose a third of their crowns and one fine or master piece. Dead soldiers stay dead, except one that the surgeon rescues per battle.
* **Saves:** custom battle settings are in `Briarwatch-setup.json`. Campaigns have three slots, `Briarwatch-1.json` to `Briarwatch-3.json`, in Unity's persistent data folder, each with a `.bak` of the previous save. The game saves after every campaign action and before each battle.

## Scope

Single-player only, with no firearms. All art is procedural and can be replaced without touching the combat rules. Desktop keyboard and mouse are the primary controls. Touch and gamepad controls still need device testing, though they now cover every troop order.

### Languages

The code contains only English. Every label is a `Caption`, which looks its text up in `Resources/Languages/<code>.txt` when the text is set. Each line there is `English = translation`, with `#` for a number and `@` for a name from the `[names]` section. `#2` or `@2` picks one by position when the order changes. A phrase without a translation stays in English and is added to `Words.Missing`; two tests fail if there are any. To add a language, add a file and an entry in `Words.Languages`. Chinese characters come from a font on the player's computer.

No match state is static, apart from the campaign slot to reopen after a battle. Pause stops the simulation clock and releases the pointer.

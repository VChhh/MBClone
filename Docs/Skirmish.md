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
| [Tales](../Assets/Skirmish/Tales.cs) | Characters, story chapters, contracts and standing. Part of `Marches`. |
| [Visit](../Assets/Skirmish/Visit.cs), [People](../Assets/Skirmish/People.cs) | Walking around a settlement, its buildings and villagers; the journal, conversation and ending screens. |
| [Siege](../Assets/Skirmish/Siege.cs) | The ram, mangonel, ladders and the soldiers who use them. |
| [Climate](../Assets/Skirmish/Climate.cs) | Ground colors for each region, and dawn, noon and dusk light. |
| [Fighter](../Assets/Skirmish/Fighter.cs) | Health, movement, guarding, shields, attack timing, staggering and death. |
| [Armory](../Assets/Skirmish/Armory.cs) | Weapons, armor, hit zones, melee contact and damage. Weapon values live in [BriarwatchArmory](../Assets/Skirmish/Resources/BriarwatchArmory.asset), which overrides the defaults in the script. |
| [BattlePlan](../Assets/Skirmish/BattlePlan.cs), [Deployment](../Assets/Skirmish/Deployment.cs) | The settings for one battle, and starting formations. |
| [Tactics](../Assets/Skirmish/Tactics.cs) | Formation shapes, target choice and route following. |
| [Fortifications](../Assets/Skirmish/Fortifications.cs) | Obstacles, the siege gate, objectives and the runtime NavMesh. |
| [Projectiles](../Assets/Skirmish/Projectiles.cs) | Traces the aim ray, shoots from the character and sweeps each step against target bounds and scenery. Allies block shots only when friendly fire is on. |
| [BattleInput](../Assets/Skirmish/BattleInput.cs) | Clones the existing Player action map for each encounter, extends it locally and disposes it on exit. |
| [ChaseCamera](../Assets/Skirmish/ChaseCamera.cs) | Manually drives a Cinemachine shoulder camera after movement. Zoom with the bow for precision. |
| [BattleHud](../Assets/Skirmish/BattleHud.cs) | Creates the combat HUD. [Camp](../Assets/Skirmish/Camp.cs) adds the menus, results and tactical map. |
| [CombatAudio](../Assets/Skirmish/CombatAudio.cs) | Plays sounds and music. [make_audio.py](../Tools/make_audio.py) generates all of them except `Shield`, `Focus` and `Snap`. |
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
* **Health:** captain 180, cavalry 105, infantry 80, mage 60, archer 55, practice target 100, horse 110. A horse that falls cannot be ridden again in that battle.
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

### Objectives

| Objective | Win | Lose |
| --- | --- | --- |
| Rout | Defeat every enemy, including reserve waves | The captain dies |
| Control | Hold the ring for 15 s | The captain dies |
| Defend | Survive 75 s, or defeat every enemy | Enemies hold the banner for 12 s, or the captain dies |
| Siege | Get past the wall, then hold the keep for 10 s | The captain dies |
| Duel | Defeat the challenger | The captain dies |

If the captain dies on the same step as a win, the battle is lost.

### Sieges

* **Gate:** 1,200 HP. The ram deals 55 every 2.4 s, a mangonel stone 60, the captain 16 or 34 (heavy), and other soldiers 2 per swing.
* **Ram:** soldiers push it to the gate. It moves faster with up to four beside it, and stops when nobody is.
* **Mangonel:** fires every 9 s at archers on the wall, then at the gate. The captain can stand beside it and press E to aim a shot. Stones deal 60 blunt damage within about 2.4 m. A standing wall shields people on its far side.
* **Ladders:** two, each taking 2.9 s to climb. A quarter of the infantry climbs once the gate falls below 40%.
* **Defenders:** up to 16 archers stand on the wall, where they take half damage and melee cannot reach them. The rest wait behind the gate.

### Morale

A death costs nearby comrades up to 14 courage. In an army of more than eight, the cost shrinks in proportion to its size. Soldiers flee below 18.

### Campaign

* **Story:** seven steps, starting with Ilyse in Saltmere and ending with a choice of three endings. It needs one victory, three loads of iron, and the keeps at Red Arch and Starfall. Play can continue afterwards. A side goal is to become marshal, which takes 30 renown and all three keeps.
* **People:** one notable in each settlement, and four companions who cost 85 crowns, or nothing at 20 standing in their home. Sela rescues a casualty per battle, Orin improves riding and aim, Bram adds a training point per victory, and Vey adds 3 focus.
* **Contracts:** deliver goods or win a battle at a neighboring settlement, with up to three at once. Finishing one gives 10 standing and 35 experience. Letting one expire costs 6 standing. Offers change every three days. Every 10 standing lowers prices by 1 crown, up to 3.
* **Visits:** walking around a settlement takes no time, and nobody can be hurt there.
* **Formation:** set on the Company page. Each companion can lead one division. Troops can use their standard kit and any equipment type the captain has bought.
* **Each day** costs wages and grain. Running short of either loses soldiers. Travel, rest and battles each take a day.
* **Winning** gives crowns, 10 renown, experience and training points. **Losing**, or leaving a battle, costs 40 crowns and returns the company to Saltmere. Dead soldiers stay dead, except one that the surgeon rescues per battle.
* **Saves:** custom battle settings are in `Briarwatch-setup.json`. Campaigns have three slots, `Briarwatch-1.json` to `Briarwatch-3.json`, in Unity's persistent data folder, each with a `.bak` of the previous save. The game saves after every campaign action and before each battle.

## Scope

Single-player only, with no firearms. All art is procedural and can be replaced without touching the combat rules. Desktop keyboard and mouse are the primary controls. Touch and gamepad controls still need device testing, and they do not cover every troop order.

No match state is static, apart from the campaign slot to reopen after a battle. Pause stops the simulation clock and releases the pointer.

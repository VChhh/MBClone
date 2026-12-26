# Briarwatch • Design and rules

## Direction
A third-person battle game with a campaign, set in one valley. Faceted iron helms, pine groves and long pennants make the two companies readable from a distance.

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
| [Recovery](../Assets/Skirmish/Recovery.cs) and [WeaponPractice](../Assets/Skirmish/WeaponPractice.cs) | Return wounded soldiers at their previous rank and track individual weapon proficiencies. |
| [Exchange](../Assets/Skirmish/Exchange.cs) and [MarketPages](../Assets/Skirmish/MarketPages.cs) | Guild lending, savings, price history, trade journeys and town menus. |
| [Forge](../Assets/Skirmish/Forge.cs) and [Warehouse](../Assets/Skirmish/Warehouse.cs) | Weapon recipes, orders, workshop stock and production. |
| [Realm](../Assets/Skirmish/Realm.cs) | Lords and their armies, wars between houses, allegiance, marriage and prisoners. Part of `Marches`. |
| [Stores](../Assets/Skirmish/Stores.cs) | Loot, gear quality, troop ranks, companions' growth, crime, taverns and tournaments. Part of `Marches`. |
| [Tales](../Assets/Skirmish/Tales.cs) | Characters, story chapters, contracts and standing. Part of `Marches`. |
| [Dominion](../Assets/Skirmish/Dominion.cs) | Buildings, governors, land grants, laws, feasts, rebellion, workshops and caravans. Part of `Marches`. |
| [Errands](../Assets/Skirmish/Errands.cs) | Kinds of contract, tasks from lords, ambushes and siege camps. Part of `Marches`. |
| [Atlas](../Assets/Skirmish/Atlas.cs) | The open map: country, routes, marching, sight, raider bands, and older saves. Part of `Marches`. |
| [Renown](../Assets/Skirmish/Renown.cs) | Company size, ranks, oaths, the alliance against a strong ruler, fights without the captain, and the campaign guide. Part of `Marches`. |
| [Sagas](../Assets/Skirmish/Sagas.cs), [Wilds](../Assets/Skirmish/Wilds.cs) | Stories of the other houses and the player's banner; landmarks and companions' stories. Part of `Marches`. |
| [MapView](../Assets/Skirmish/MapView.cs) | Draws the campaign map and its help pages, and advances a march in real time. |
| [Origins](../Assets/Skirmish/Origins.cs) | Character creation, difficulty and the save slot page. |
| [Warlord](../Assets/Skirmish/Warlord.cs) | The enemy commander. |
| [Freelance](../Assets/Skirmish/Freelance.cs), [Nobles](../Assets/Skirmish/Nobles.cs), [Travelers](../Assets/Skirmish/Travelers.cs) | Captains without a house and their contracts; lords' tempers, prisoners and peace offers; people on the road and burned villages. Part of `Marches`. |
| [Detached](../Assets/Skirmish/Detached.cs) | Garrisons of your own soldiers, companions' parties, and caravan routes. Part of `Marches`. |
| [Perks](../Assets/Skirmish/Perks.cs), [Smithing](../Assets/Skirmish/Smithing.cs), [Larder](../Assets/Skirmish/Larder.cs) | Perks and armor pieces; weapon parts and orders for arms; food. |
| [Aftermath](../Assets/Skirmish/Aftermath.cs), [Copies](../Assets/Skirmish/Copies.cs), [Contests](../Assets/Skirmish/Contests.cs) | The battle report and loot; saved copies; tournaments and bets. |
| [Almanac](../Assets/Skirmish/Almanac.cs) | The encyclopedia. It reads the rules and the current campaign. |
| [Rounds](../Assets/Skirmish/Rounds.cs), [Detachments](../Assets/Skirmish/Detachments.cs), [Shove](../Assets/Skirmish/Shove.cs) | Breaking off and reinforcements; splitting divisions; kicks and shield bashes. |
| [Weaponry](../Assets/Skirmish/Weaponry.cs), [Workshop](../Assets/Skirmish/Workshop.cs), [ArmsPage](../Assets/Skirmish/ArmsPage.cs) | What sets each weapon apart, their models, and the page that sells them. |
| [Movement](../Assets/Skirmish/Movement.cs), [Deputy](../Assets/Skirmish/Deputy.cs), [Laager](../Assets/Skirmish/Laager.cs) | Free horses and floating; facing, handing over command and skills that grow with use; the fortified camp. |
| [HouseArms](../Assets/Skirmish/HouseArms.cs), [Engines](../Assets/Skirmish/Engines.cs) | What enemy soldiers carry; the siege tower and the ballista. |
| [Fallen](../Assets/Skirmish/Fallen.cs) | Lords on the field, and battles that go on without the captain. |
| [Focus](../Assets/Skirmish/Focus.cs) | Selection in menus with a gamepad or the arrow keys. |
| [Salvage](../Assets/Skirmish/Salvage.cs) | Ammunition and weapons left on the field. |
| [Words](../Assets/Skirmish/Words.cs) | Translates the interface with the files in `Resources/Languages`. |
| [Visit](../Assets/Skirmish/Visit.cs), [People](../Assets/Skirmish/People.cs) | Walking around a settlement, its three layouts, interiors and villagers, and the tournament ground; the journal, conversation and ending screens. |
| [Siege](../Assets/Skirmish/Siege.cs) | The ram, mangonel, ladders and the soldiers who use them. |
| [Breach](../Assets/Skirmish/Breach.cs) | Damage to engines, the old stretch of wall, stones thrown from the wall, and the last fight in the great hall. |
| [Sorcery](../Assets/Skirmish/Sorcery.cs) | Ward, Lightning, Icewall, Blink, Summon and the Comet ritual, and when soldiers cast them. |
| [Envoys](../Assets/Skirmish/Envoys.cs) | Regard, trade pacts, alliances, calls to war and the council. Part of `Marches`, with its page. |
| [Country](../Assets/Skirmish/Country.cs) | The size of the field, its hills and groves, and where people flee to. Part of `Battlefield`. |
| [Ranks](../Assets/Skirmish/Ranks.cs) | Banner bearers, war cries and cheering. |
| [Strife](../Assets/Skirmish/Strife.cs) | Battles and sieges on the map that last, and joining them. Part of `Marches`. |
| [Summons](../Assets/Skirmish/Summons.cs), [Vassals](../Assets/Skirmish/Vassals.cs) | Leading an army of lords, with its page; companions who become lords. Part of `Marches`. |
| [Cavalry](../Assets/Skirmish/Cavalry.cs) | Riders who charge through and turn, horse archers, shields raised under arrows, and the shapes a commander chooses. |
| [Captains](../Assets/Skirmish/Captains.cs) | Companions at the head of a division. |
| [Retinue](../Assets/Skirmish/Retinue.cs) | The twelve companions: where they are found, offices, opinions, and who leads a division. Part of `Marches`. |
| [Peoples](../Assets/Skirmish/Peoples.cs) | Which people the soldiers of the company belong to. Part of `Marches`. |
| [Unrest](../Assets/Skirmish/Unrest.cs) | Loyalty, the choice after a conquest, and revolts. Part of `Marches`. |
| [Companies](../Assets/Skirmish/Companies.cs), [Causes](../Assets/Skirmish/Causes.cs) | Mercenary companies; claimants to a throne. Part of `Marches`. |
| [Ledger](../Assets/Skirmish/Ledger.cs) | The record, books, practice bouts and work without a battle. Part of `Marches`, with its pages. |
| [Seasons](../Assets/Skirmish/Seasons.cs), [Spirits](../Assets/Skirmish/Spirits.cs) | The hour, seasons and weather on the map; what the morale of the company is made of, with the page about morale and money. Part of `Marches`. |
| [Captives](../Assets/Skirmish/Captives.cs) | Common prisoners, on the field and on the road, and people freed from an enemy. |
| [Downfall](../Assets/Skirmish/Downfall.cs), [Honor](../Assets/Skirmish/Honor.cs), [Bonds](../Assets/Skirmish/Bonds.cs) | The end of a house; honor, the right to rule and heralds; friends, rivals and quarrels among lords. Part of `Marches`. |
| [Laws](../Assets/Skirmish/Laws.cs), [Terms](../Assets/Skirmish/Terms.cs) | Laws that stand together; peace for a sum, a tribute, land or prisoners. Part of `Marches`, with their pages. |
| [Schemes](../Assets/Skirmish/Schemes.cs), [Demands](../Assets/Skirmish/Demands.cs), [Messengers](../Assets/Skirmish/Messengers.cs) | Bribes, poison and tunnels in a siege camp; demands in villages, and spare horses; letters to lords. Part of `Marches`, with their pages. |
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

| Weapon | Light | Heavy | Reach (m) | Time for a blow (s) | Damage type | Shield | Price | What it does |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Sword (named Sabre in battle) | 38 | 68 | 2.75 | 0.53 | Cut | Yes | 25 | Quick, with room for a shield. |
| Pike | 41 | 72 | 3.65 | 0.83 | Pierce | No | 40 | Stops horses when braced. Couch it at a gallop. |
| Maul | 48 | 82 | 2.4 | 0.84 | Blunt | No | 55 | Knocks people down, and takes prisoners alive. |
| Axe | 43 | 74 | 2.48 | 0.67 | Cut | Yes | 70 | Slower than a sabre and stronger. |
| Spear | 34 | 58 | 3.15 | 0.64 | Pierce | Yes | 60 | Keeps a shield up behind a long point. Stops horses when braced. |
| Greatsword | 50 | 92 | 3.1 | 0.88 | Cut | No | 110 | Every swing reaches all enemies in front of you. |
| Halberd | 47 | 84 | 3.35 | 0.92 | Cut | No | 105 | Cuts and thrusts from behind the first rank. Stops horses when braced. |
| Dagger | 25 | 46 | 2.05 | 0.34 | Pierce | Yes | 35 | Very quick and short. Double damage from behind. |
| Rapier | 33 | 54 | 2.85 | 0.45 | Pierce | No | 95 | Half as much damage again to an enemy who reels. |
| Mace | 40 | 72 | 2.35 | 0.68 | Blunt | Yes | 75 | Ignores half of the armor. Takes prisoners alive. |
| Flail | 42 | 78 | 2.6 | 0.8 | Blunt | Yes | 90 | The chain swings around a raised guard. |
| Soulscythe | 46 | 84 | 3.1 | 0.9 | Cut | No | 240 | Magic. Sweeps, and returns a fifth of the damage as health. |
| Runestaff | 34 | 60 | 3 | 0.66 | Blunt | No | 190 | Magic. Spells hit 20% harder and mana returns faster while you hold it. |
| Emberblade | 42 | 74 | 2.8 | 0.58 | Cut | Yes | 230 | Magic. The enemy burns for three seconds. |
| Frostaxe | 44 | 78 | 2.5 | 0.68 | Cut | Yes | 210 | Magic. The enemy is slowed for four seconds. |
| Stormhammer | 50 | 88 | 2.5 | 0.88 | Blunt | No | 260 | Magic. Lightning leaps from the enemy you hit to the next one. |

The last five are magic. Only towns sell them, and one piece of loot in seven is magic.

| Weapon | Damage | Shots in a bundle | Time for a shot (s) | Damage type | Price | What it does |
| --- | --- | --- | --- | --- | --- | --- |
| Bow | 48 | 18 | .68 | Pierce | 25 | Loses force in the rain. |
| Crossbow | 70 | 12 | 1.75 | Pierce | 40 | Slow, strong, and rain does not matter. |
| Javelin | 60 | 8 | .82 | Pierce | 55 | Short range. Comes with its first bundle. |
| Warbow | 62 | 14 | 1.05 | Pierce | 85 | Strong and flat. It cannot be used on horseback. Loses force in the rain. |
| Repeater | 30 | 24 | .4 | Pierce | 120 | Looses bolt after bolt. Each one is weak. |
| Sling | 36 | 26 | .6 | Blunt | 30 | Stones are easy to find. Takes prisoners alive. |
| Hatchet | 66 | 6 | .95 | Cut | 70 | Heavy and short. Splits shields. |
| Knife | 30 | 16 | .36 | Pierce | 45 | Fast to throw, for close work. |
| Firepot | 52 | 4 | 1.5 | Fire | 110 | Bursts into flame where it lands. |
| Chakram | 44 | 3 | 1.1 | Cut | 210 | Magic. Cuts through three enemies and flies back to your hand. |
| Frostbow | 42 | 14 | .85 | Frost | 220 | Magic. Slows whoever it hits, and guards do not stop it. |
| Wand | 38 | 20 | .62 | Fire | 230 | Magic. The sparks fly straight, and guards do not stop them. |

The last three are magic. Thrown weapons, slings and wands come with their first bundle. Bows and crossbows need an ammunition slot. The Hunter class carries six more shots. Shots have travel time and drop, except those of the wand and the chakram.

* **Damage** rises when closing on the target and with a charged strike, up to 38% more at full charge. A quick return cut adds 6. Soldiers deal 40% of the captain's base weapon damage.
* **Strikes and guards** have four directions: right, left, high and thrust. The pike and the spear always thrust. A matching guard stops all damage. A mismatched shield still absorbs three quarters. Assisted guard matches the incoming direction for you.
* **Weapon practice** on the Captain page measures actual enemy health lost to each of seven families of weapons in campaign battles: blades, polearms, hammers, axes, bows, crossbows and wands, and thrown weapons. A shot covering 15 metres or more earns another half of that damage rounded down. Hits against shields that do no damage, hits on horses, spells, siege engines, tramples, quick battles and training targets give no points. A couched strike counts for polearms. Ranks at 200, 600, 1,200, 2,000 and 3,000 points add one damage each, before hit zones and armor. General weapon skill is unchanged.
* **Shields** start at 90 and wear down with every blocked hit.
* **Hit zones:** head hits deal 1.5 times the damage and leg hits 0.72 times. Armor then subtracts a fixed amount.
* **Health:** captain 180, cavalry 105, infantry 80, mage 60, archer 55, practice target 100, horse 110 (courser 85, destrier 170). A horse that falls cannot be ridden again in that battle.
* **Quality:** worn gear works at 0.9 times normal, fine at 1.1 and master at 1.22. This applies to weapon damage and horse health. Armor stops 2 less, 2 more or 4 more damage instead.
* **Horses:** a courser is 20% faster than a cob, and a destrier 7% slower.
* **Special weapons:** the flail does 60% of its damage through a matching guard. A hatchet does double damage to shields. The emberblade burns for 8 damage a second for three seconds. The stormhammer's lightning does 40% of the blow to a second enemy within 5 m. The runestaff adds 3 mana a second. Soldiers with a sweeping weapon also hit everyone in the arc.
* **Kick and shield bash:** X, or both triggers on a gamepad. A kick reaches 1.95 m, does 5 damage and stuns for 0.95 s if it meets a raised guard, otherwise 0.35 s. With a shield raised it becomes a bash: 1.75 m, 7 damage, 0.75 s. The captain is stunned for 60% of that time. Enemy soldiers above Recruit skill do it too, each at most every eight seconds, and leave the captain at least six seconds between two. You are open for a moment afterwards.
* **Weapon parts:** a long blade reaches 0.25 m further, with 4% less damage and 6% slower blows. A broad blade does 10% more damage, 10% slower. A quick grip is 8% faster with 4% less damage. A weighted grip adds 12% to heavy blows and is 4% slower. One in three looted melee weapons may have special parts.
* **Armor pieces:** the captain and companions also wear something on the head (leather cap 3, steel helm 6, great helm 10), hands (wraps 0, gloves 1, gauntlets 3) and legs (soft shoes 2, hide boots 4, steel greaves 7). Each takes that much off a hit there. Hands count towards the body. Quality changes the number by one per step. New kinds cost 15, 40 or 65 crowns.
* **Riding:** fast horses knock enemies down. A pike above 7 m/s is couched for a much stronger hit. A braced pike, spear or halberd stops a charge.

### Movement

* **Jump:** Space, 0.9 m high on foot and 1.1 m on a horse.
* **Crouch:** C, on foot. You are 1.3 m tall instead of 1.95 m and walk at 2.4 m/s instead of 5.1. Shots at the height of a standing head pass over you, but archers aim lower at a crouching target. Behind the stakes of a camp, crouching halves the damage again. In close combat it is dangerous, because side blows land on the head.
* **Free horses:** the horse of a fallen rider, friend or enemy, stays on the field. Press E beside any of them to ride it.
* **First person:** P switches between the view over the shoulder and the view through the captain's eyes. Options has the same switch, and the choice is kept.
* **Float:** see *Magic*.

### Field equipment

[FieldKit](../Assets/Skirmish/FieldKit.cs), [KitPage](../Assets/Skirmish/KitPage.cs) and [Promotions](../Assets/Skirmish/Promotions.cs) connect Company, Captain and Custom battle to the deployed soldiers.

* **Four item slots.** The first holds the equipped melee weapon and its quality. The remaining three accept an issued spare melee weapon, the equipped launcher, a shield, ammunition or an empty slot. A fighter can bring one launcher and one shield. Extra bundles stack. Spare melee weapons use plain quality. Only the weapons marked in the table can be used with a shield. Armor, a mount and the 12-piece loot pack are separate.
* **Individual ammunition.** Bows and crossbows need at least one ammunition slot. Each bundle adds the number of shots in the table above. Thrown weapons, slings and wands include the first bundle. A Hunter gets six extra shots once when supplied. Troops spend one shot per launch and close for melee once empty. A dry wall archer descends. The player can retrieve missed shots up to the initial capacity.
* **Switching.** Repeat the melee input to cycle blades, use the ranged input to draw the launcher, or use Weapon on touch to cycle through both. The primary weapon retains its grade. Picking up a melee weapon exchanges the primary for the current battle. Drawing a different weapon preserves shield damage and ammunition.
* **Issue.** The captain and each hired companion have personal equipment. Regular soldiers of the same division and rank share a template. A veteran or elite inherits the division's basic issue until that rank gets its own. Setting equipment does not require a drilled formation. A change of rank or role takes effect on the next deployment. In a campaign you can issue the division's standard types and those the captain bought. Changing a graded personal weapon returns it to the pack if space is available.
* **Enemy soldiers** carry the arms of their house. Tide has more crossbows, and its elite archers more ammunition. Thorn has axes, javelins and riders who throw them. Ash has mauls and stronger spells, and its elites of every kind can cast. Trained infantry of the other houses bring a pike as a second weapon. Some veterans carry spears, flails, maces, hatchets or fire pots, and a few elites have halberds, greatswords, warbows, emberblades or wands. Elite mages hold a runestaff. The same battle always meets the same enemy. On Gentle they keep basic arms.
* **Soldier decisions.** Soldiers favor a weapon that braces against horses or while mounted and a shield-compatible weapon on foot. Hold fire stops shots and spells. Select a spell to enable automatic casting, or toggle Casting separately. Default automatic casting is on for mages, off for other troops. The captain casts manually.

### Magic

Each fighter has two different equipped spells. Tab switches between them. Selecting the other spell in the equipment menu exchanges the slots. Spell requirements apply in the menu, when deploying, and at cast time. Older saves keep a legal opening spell. A spell that exceeds current power falls back to Ember or Rally without duplicating the other slot.

| Magic power required | Spells |
| --- | --- |
| 1 | Ember, Rally, Ward |
| 2 | Rime, Mend, Lightning, Icewall, Float and Blink (both captain only) |
| 3 | Starbolt, Summon, Comet |

**Magic power** equals base aptitude plus Focus. The captain starts at 2, or 3 as a custom Seer. Mages start at 2 and other soldiers at 1. The captain can raise Focus with talents, the Scholar background and campaign bonuses including Vey. Promoted troops gain one Focus per rank, doubled for House Ash. Sela and Vey gain one Focus on each level. Orin and Bram gain one at even levels.

The captain uses mana. Soldiers wait six seconds between spells for mages and fourteen for other roles. They prioritize a prepared Mend near an ally below 45% health, otherwise alternating eligible spells. Starbolt requires 1.15 seconds of uninterrupted preparation, during which they stand still, lower their shield and face the target.

Mana regenerates at six per second from a maximum of 100. Spells share a three-second recovery, except Starbolt and Comet (five seconds) and Blink (one and a half). A spell that cannot work where you aim says why and costs nothing.

| Spell | Mana | Effect |
| --- | --- | --- |
| Ember | 35 | 55 fire damage within 3.9 m |
| Rime | 25 | 24 frost damage within 3.9 m, and slows for four seconds |
| Mend | 40 | Heals allies within 9 m by 32 |
| Rally | 30 | Hastens allies within 9 m for seven seconds and restores their courage |
| Float | 12, then 9 a second | The captain flies until the mana is gone |
| Starbolt | 50 | 105 damage within 1.25 m. Takes 1.15 s to prepare, five seconds to recover, and breaks if you guard, dodge or are hit |
| Ward | 40 | Allies within 9 m take the next 30 damage, plus 4 per focus, less. Lasts 12 s |
| Lightning | 45 | 60 damage to one enemy within 26 m, 72 in rain. It leaps to three more, up to 6 m each time, and loses 30% with every leap |
| Icewall | 35 | A wall of ice blocks people, shots and sight for 15 s |
| Blink | 20 | The captain jumps up to 12 m, past people but not through walls |
| Summon | 55 | A spirit guard fights for 30 s. Two at a time for the captain, one for a soldier. Spirits do not count as kills, losses or soldiers left |
| Comet | 60 | A ritual, described below |

The base damage of spells cast by AI fighters is halved, and soldiers wear each other down more slowly still: see *Pace*. A company mage knows Ember and Mend until you choose otherwise.

**Comet** needs three to five casters: you and at least two mages within 10 m. Everyone stands still for 7 s, or 0.7 s less for each caster beyond three. Then a comet hits a circle of 4.5 m plus 0.5 m per caster for 40 damage plus 20 per caster. It does 90 per caster to engines, 110 to the old wall and 80 to the gate. Striking casters breaks the ritual once fewer than two are left. A side can hold one every 60 s, or 20 s after a broken one. Enemy armies with three or more mages can do it too, for 60% of the damage: a notice warns you, so go for their mages. It does not work in the great hall.

**Float** costs 12 mana to begin and 9 a second in the air, half as much again when you move fast. Mana does not return meanwhile, so a full supply lasts about ten seconds. Space rises and C sinks, up to 9 m above the ground. You move at 6.5 m/s, or 9 with Sprint, over walls, water and enemies. You can shoot and cast other spells in the air, which use the same mana. The spell ends when you cast it again, run out of mana or are hit hard. You then sink without harm. Arrows and spells reach you in the air; melee weapons only below 2.4 m. Soldiers cannot learn it.

### Size and pace

* **Armies:** up to 100 on each side, the captain and lords included.
* **Open fields** grow with the larger army, from 100 to 152 m across. The front lines start 36 to 88 m apart. Walls have 44 m more ground in front of them.
* **Country:** hills and groves stand on open fields. An enemy who waits for you takes a hill if there is one. Archers shoot 27 m in the open, up to 9 m further from above and 5 m less from below, and miss more at long range. Behind walls they shoot 19 m, and so do spells everywhere.
* **Pace:** soldiers do 30% of their damage to each other, and their healing and wards shrink with it. Everything the captain gives or takes counts in full, and so does every blow in the great hall. Measured with an idle captain, half of the people have fallen after about 45 to 55 s, and a battle lasts one and a half to two minutes.
* **Approach:** soldiers run at 3.9 m/s until the enemy is within 16 m.
* **Sergeants:** in an open battle with more than eight people, your sergeants lead until your first order. Sending everybody forward at once loses most even battles.
* **Last ones standing:** when three or fewer are left on both sides, mages close in instead of throwing spells from afar.

### Banners and voices

* **Bearers:** a side of twelve or more soldiers carries a banner in its ranks, and one more for every further 25. Its soldiers within 12 m lose 40% less courage. When a bearer falls, those near lose 8 courage.
* **War cry:** a charge begins with a shout if at least five soldiers can give it, at most every 14 s. The winners cheer.

### Field and weather

* **Maps:** pass, quarry, orchard, ford and hamlet. The ford has a river with a bridge; wading cuts speed to 60%.
* **Rain:** bows deal 80% damage and Ember 44 instead of 55.
* **Snow:** everyone moves at 90% speed.
* **Fog and night:** soldiers make out targets within 13 m in fog and 16 m at night, instead of 60 m on open fields and 30 m elsewhere.
* **Pickups:** infantry, cavalry and archers with ammunition left drop up to five shots. Otherwise they drop a melee weapon. The captain can take it for the rest of the battle. At most 40 items stay on the ground. Duels have none.

### Company orders

* **Directed charge** uses the same Charge input on keyboard, controller and touch. Aim at an enemy within sight to mark their division for your selected troops. The orders map outlines that division in gold. Blocked targets cannot be marked. Soldiers still defend themselves within 2.5 metres. A new movement order, loss of the target division or the captain falling clears the priority. Charge at open ground to resume normal targeting.
* **Shieldwall** locks spacing at 1.1 metres. Dismounted soldiers move in formation at up to 2.5 m/s before terrain modifiers and separation. Shield bearers raise their shields outside melee range while following, holding, advancing or falling back. Charge releases them to attack.

* **Captains of divisions:** in the campaign, a companion chosen on the Formation page leads that division and starts in front of it. How they train it depends on the companion: Protector (14 health plus their level), Striker (2 power, plus 1 per five levels), Rider (3 riding), Marksman (3 weapon skill, plus 1 per four levels) or Adept (2 focus, plus 1 per four levels). Their soldiers lose a quarter less courage while they stand. Once in a battle, when the division's average courage falls to 34, the captain gives everyone 28 back. If the captain falls, the division loses 10.
* **Facing:** K turns the selected troops to where you look. They keep their place and watch that way until the next order. A charging division stops and holds.
* **Handing over command:** L lets a companion, or a sergeant if none is there, lead the company. The lieutenant shoots from a distance while that pays, walks up in line, charges, and closes ranks once when beaten back. Any order you give takes the command back, and so does L. With one division selected, L hands over only that one, to its captain or its sergeants: foot marches up and charges, archers and mages stay behind it, and riders wait at the side until the lines have met.
* **Holding a place:** troops on Hold attack enemies who come within 9 m of them and of their place, 16 m for riders, and then return. A shieldwall and archers who still have ammunition stay put.
* **Splitting a division:** N, or the left shoulder and Select on a gamepad, gives half of the selected division its own orders as the Vanguard or the Reserve. Splitting a detachment sends it back. There can be two at a time.
* **Breaking off:** the pause screen of a campaign battle offers it unless an enemy is within 12 m, or you are defending a wall or a banner, or fighting a duel. You keep your survivors and return to the choice you had on the map, for 6 morale. The enemy keeps its losses. You fight again with the health you had left, at least 20%, until the next day.
* **Reinforcements:** those who find no place among the 100 come once the first line is down to a third, on either side.

### Riders, shields and shapes

* **Charging through:** mounted soldiers in the open gallop through the enemy, ride on for 9 m, turn, and charge again from 10 m. They only stop to fight when they are stuck. A horse turns in a curve and loses a tenth of its speed for each person it runs down. A lance is ready again after one second.
* **Horse archers:** riders with something to shoot circle the enemy, at 19 m with a bow and 11 m with thrown weapons, until their quiver is empty. Then they charge like the others. A galloping horse spoils the aim. Every fourth rider of House Thorn and every third raider on horseback carries a bow. Give your own riders a bow under Field equipment.
* **Shields under arrows:** when a soldier on foot is shot at, everyone within 2.6 m who has a shield raises it for 1.6 s, unless an enemy is within 5 m. Enemies at Recruit skill do not.
* **Shapes:** an enemy commander, and your sergeants, put the foot in a shieldwall when a quarter of the other side can shoot and half of the foot have shields. They wait in a square when a third of the other side is mounted. Riders form a wedge.

### Fortified camp

When raiders or a lord meet you in the open, **Fight from a camp** costs one load of timber. When a garrison attacks your siege camp, you have one for free. Three rows of stakes stand in front with two gaps between them, and wagons cover the sides. Nobody can walk through, but shots and long weapons pass over. Allies behind the stakes take 35% of the damage that comes from the other side. An enemy horse that gallops onto the stakes loses 45 health and throws its rider if it dies. The company starts on Hold and does not leave the stakes for an enemy on the other side.

### Enemy commander

An enemy side of eight or more has a commander, except in duels and at Recruit skill. In a Rout or Defend battle it opens by riding around the flank (a quarter or more riders), holding and shooting (two fifths or more archers and mages) or advancing in line. It falls back once to regroup when fewer than 45% remain and it is outnumbered 1.4 to 1, which restores 30 courage. It withdraws when outnumbered more than 2.5 to 1 after that. It never regroups or withdraws in a Defend battle.

* **Garrison:** when the gate breaks, it closes ranks in front of the banner, attacks after 16 s or on contact, and falls back to the banner once.
* **Storming party:** attacks at once, because archers lose a duel with a wall. It withdraws if the gate still stands, fewer than 30% remain and it is outnumbered 1.8 to 1.
* **Control:** it starts at the ring and waits there until you are within 7 m or a quarter of its soldiers are gone.

### Lords and the captain in battle

* **Lords** fight in person, mounted in the open and on foot at a wall, with 40 more health plus 20 to 60 as the war goes on. A lord's fall costs their side 20 courage, a companion's 6. An enemy army whose lords have all fallen loses its commander.
* **If the captain falls,** the company fights on by itself, except in duels. Strike watches another soldier, and Sprint speeds up time. The pause screen can skip to the end, and after 180 s the result is worked out from who is left. Winning this way earns half the renown.

### Objectives

| Objective | Win | Lose |
| --- | --- | --- |
| Rout | Defeat every enemy, including reserve waves | Everyone on your side is down |
| Control | Hold the ring for 15 s, with at least twice as many people in it as the enemy | Everyone is down |
| Defend | Survive 75 s, plus a second for every 3 m the enemy has to walk, or defeat every enemy | Enemies hold the banner for 12 s, with at least twice as many people there, or everyone is down |
| Siege | Get past the wall and hold the courtyard for 10 s. In a keep, then clear the great hall | Everyone is down |
| Hold | Defeat every enemy, or two thirds of those who reach the great hall | Enemies hold the courtyard for 12 s while fewer than three of you are left, or everyone is down |
| Duel | Defeat the challenger, or three in a tournament | The captain falls |

### Sieges

* **Gate:** 1,200 HP. The ram deals 55 every 2.4 s, a mangonel stone 60, the captain 16 or 34 (heavy), and other soldiers 2 per swing.
* **Towns and keeps** have walls, and villages do not. Only a keep, or a town with the Walls building, has a ballista.
* **Engines:** in the campaign they must be built first. Custom battles have all three. Without a ram, three quarters of the infantry climb at once.
* **Opening the gate:** two or more attackers inside, who outnumber the defenders beside the gate for 4 s, open it.
* **Ram:** soldiers push it to the gate. It moves faster with up to four beside it, and stops when nobody is. If fewer than two of its crew are left, soldiers from the rear bring it back to two.
* **Old wall:** the right-hand stretch with cracks, 5 m wide, with 900 HP. A mangonel stone takes 90. When it falls, whoever stands on it falls too, and everybody can walk in over the rubble, at 70% speed. The gate can still be broken separately.
* **Engines can be destroyed:** ram 500 HP, siege tower 600, mangonel 300, ballista 160. Fire spells, fire pots, lightning, stones, ballista bolts and blades damage the other side's engines. The captain's blow does 16, or 34 when heavy. Soldiers on a siege tower fall with it.
* **Stones:** defenders have 14. Those on the wall throw one at attackers below about every 9 s, or 7 s on Harsh, for 32 damage. As a defending captain, stand on the wall with a melee weapon and strike to throw one up to 7 m, for 50 damage.
* **The great hall:** a keep's garrison leaves a quarter of its people, two to eight, in the hall. When the courtyard falls, the fight moves inside with at most eight a side. The rest come in as places become free. Nobody rides or flees there, and every division starts on Charge. A defending captain with at least two people left makes the same last stand. Towns have no hall.
* **Mangonel:** fires every 9 s at archers on the wall, then at the old wall if a ram is at work, or else at whichever of wall and gate falls sooner. The captain can stand beside it and press E to aim a shot. Stones deal 60 blunt damage within about 2.4 m. A standing wall shields people on its far side.
* **Siege tower:** three soldiers push it to the wall. Then three archers shoot from its top and soldiers climb it like a ladder. An enemy army of 30 or more may bring one.
* **Ballista:** stands on the gatehouse and shoots at whoever is closest to the gate, for 45 damage every 14 s. Somebody must be near to work it. A captain on that part of the wall can aim it.
* **Ladders:** two, each taking 2.9 s to climb. With a ram, a quarter of the infantry climbs once the gate falls below 40%.
* **Defenders:** up to 16 archers stand on the wall, where they take 30% damage, their arrows deal 1.6 times as much, and melee cannot reach them. The rest wait behind the gate.
* **Holding a town or keep:** the same battle with the sides swapped. Your archers take the wall. You start inside, and can stand on the wall and walk along it. Half the garrison fights beside you.

### Morale

A death costs nearby comrades up to 14 courage. In an army of more than eight, the cost shrinks in proportion to its size. Soldiers flee below 18.

### Troop ranks

Open **Company → Promotion tree** for a division. The tree shows fit counts for the current house. Each recruit can train in its own role or the paired one. At this first step, infantry pair with archers and cavalry pair with mages. At the second step a veteran can stay in role or switch between infantry and cavalry, or between archers and mages. A Tide Levy, for instance, can become a Longbow and then a Tidecaller. Each button uses one fit soldier from the node immediately above it. Veterans can advance while recruits remain. A promoted soldier adopts the new division's training, equipment and wage. The cheaper conversion between entry roles only takes recruits.

Each house has its own names for recruits, veterans and elites, and favors one kind of troop: Tide archers, Thorn cavalry and Ash mages. Each rank adds 2 power, 3 skill, 1 focus and 12 health, with better armor. Tide adds 5 more health per rank, Thorn 1 more power and Ash 1 more focus. A veteran costs 14 crowns and one training point, an elite 30 crowns and two. Recruits die first when losses are counted.

### Campaign

* **Character:** a name, looks, banner color, allegiance and one background. Soldier: 1 power and two veterans. Merchant: 120 crowns and 1 trade. Hunter: 2 weapon skill and a crossbow. Scholar: 2 focus. Noble: 10 renown and 1 riding.
* **Difficulty:** can be changed at any time on the Council page. Gentle: you take 60% damage, and enemies are a fifth fewer and unskilled. Fair is the intended balance. Harsh: you take 125% damage, and enemies are a fifth more numerous and always elite.
* **Story:** seven steps, starting with Ilyse in Saltmere and ending with a choice of three endings. It needs one victory, three loads of iron, and the keeps at Red Arch and Starfall. Play can continue afterwards. A side goal is to become marshal, which takes 60 renown and all three keeps.
* **Other stories:** Thorn (five steps from Casimir in Red Arch), Ash (six from Ysolde in Starfall) and your own banner (three from Rowena in Pinecroft, then all three keeps). Thorn and Ash each have two endings, which also make you marshal and give 20 renown. Each house's story can be finished once.
* **Companions' stories:** each of the first four asks for help at a landmark. Finishing one gives that companion a level, 2 power, 2 skill and 2 focus.
* **Map:** 24 settlements (six towns, six keeps, twelve villages), eight of each house, eight landmarks, and open country of 1,580 by 1,400 units. *Whole map* shows all of it. Click a place, a banner or the ground to march there. Time runs at four hours per second while marching and stops when you do.
* **Marching:** 18 map units an hour on a road, less up to 28% for a large company and 12% for a load above three quarters. Two prisoners count as one more person. Riders, scouting, Orin and spare horses make it faster, and winter takes 15% off. Open ground allows 78% of road speed, woods 55%, hills 50%, marsh 42% and the river 30%. The company picks the quickest way.
* **The hour:** a battle has the light of the hour on the map. Dawn and dusk last an hour and a half before and after sunrise (5:00 in summer, 6:00, or 7:30 in winter) and sunset (21:00, 19:00 or 17:00). *Until night* and *Until morning* let time pass until the light changes. Bands dare to attack slightly larger companies at night. After a battle that takes the rest of the day, the clock stands at 8:00.
* **Seasons** last 14 days each, starting with spring. Summer is mostly dry, autumn foggy, and in winter every rain is snow and the ground is white. Food costs 2 less in autumn and 3 more in winter. Villages pay a quarter more in autumn and a quarter less in winter. In winter lords lose a day on the road now and then.
* **Sight:** 120 units, plus 14 per scouting and 30 with Orin. Night leaves 65% of it and fog 75%. Lords of other houses and raiders show only within it. The last known place of a lord fades after ten days, and taverns sell newer reports. Lords on your side are always shown.
* **Raider bands:** up to 9 at first and 18 later, with 4 to 60 men, growing over time. They attack when they have three quarters of your numbers, and run when you have one and a half times theirs. Lords' armies clear smaller ones away.
* **Lords:** six for each house, each with an army of up to 18 men, plus one every five days, up to 80. Every 12 days a house at war gathers the three nearest lords around the strongest one to attack together, and lords who stand together fight together. Strong lords and armies prefer towns and keeps that they can besiege. A house with fewer than seven settlements raises up to three more men a day for each lord at home. They move on most days, gather men at home, fight each other and take settlements. The towns Saltmere, Ochre Bay and Brasswell never fall to them, and lords on your side leave the three old keeps, Northwatch, Red Arch and Starfall, to you. Only these three count as *keeps* in the stories and on the Council page. A lord beaten by another usually escapes, and otherwise is held for seven days.
* **Battles on the map:** lords who meet fight for 10 to 24 hours. Whoever comes near can take a side, if one of them is an enemy and the other is not. A captain without a house may choose freely, for a 60 crown bounty with the other side, and earns 60 crowns by winning.
* **Sieges on the map:** a lord with at least 60% of the defenders' numbers camps before the walls. The garrison shrinks every day. After three days at a keep or two at a town the lord storms it, if strong enough by then, and gives up after twelve. Lords of the same house ride to its relief if they have a chance. Attack the besiegers from outside, and a third of the garrison helps you. When friends besiege a place, you can use the engines they have built.
* **All friendly lords beside you** fight in your battles. Those who find no place among the 100 come later. Losses are shared, and each lord thanks you with 2 to 6 favor.
* **Leading an army:** a marshal or ruler opens *The army* on the Council page and calls the lords for twelve days. Friends and those who respect your renown come. They ride with you, march on a settlement or hold one, then rest for eight days. They besiege keeps, but leave the storming to you.
* **Called to the army:** the strongest lord of your house may expect you when the house gathers. You earn 15 crowns for each day there, and lose favor if you stay away.
* **Companions as lords:** under your own banner, give a companion land on the Holdings page, for 200 crowns. They leave the company, raise an army and vote.
* **Fate:** every new campaign draws a random number, so no two wars run the same way.
* **Company size:** 16, plus 1 per 5 renown, 3 per leadership, 2 per fief and 4 for a ruler, up to 80. A company above the limit keeps its soldiers but cannot hire.
* **Renown:** a win gives 4, plus 1 per five enemies and 4 more against a lord. It is halved if you fell, stayed behind, or had more than twice their numbers.
* **League against you:** when your side holds 14 settlements or all three keeps, the other houses make peace with each other, and truces cost double.
* **Sending the company:** battles in the open can be fought without you. The button shows good, fair or poor odds. It earns 25 experience and half the renown, and usually costs more soldiers.
* **Meetings:** a hostile lord with more than two thirds of your numbers stops you. Fight, pay 20 crowns plus 4 per man, or try to slip away. After beating a lord, take a 140 crown ransom or release them for 20 favor.
* **Independent captains** start at peace with every house, and with no story, fief or law. Swearing to a house takes 15 renown instead of 30, and the Tide story opens for whoever swears to Tide. Lords of any house offer a contract for 14 days: 40 crowns at once, 8 crowns a day plus one per two soldiers and one per eight renown, 5 for each enemy the captain strikes down and 150 for a settlement. The employer's enemies become yours. Finishing it earns 3 favor with its lords, breaking it costs 8. A sworn captain can also leave a house, which costs fiefs, offices and 6 favor.
* **Allegiance:** a new captain serves House Tide or nobody. With 30 renown and a truce, swear to another house in one of its settlements. With 100 renown, raise your own banner. Both must be chosen twice, on the same day. A spouse from your old house comes with you, and a spouse never attacks you. The Tide story waits while you serve anyone else, and holding all three keeps then gives a different ending. Conquests become your fiefs as your renown grows, and pay extra.
* **Honor** runs from -100 to 100. Finished errands (up to 40), mercy, freed prisoners, bread and kept peace raise it by 1 to 4. It falls for a broken truce (3), a broken pact (6), a broken contract (4), a village raided (5), plundered (3) or burned (8), poison (8) and robbery (2 to 5). Every six days kind and proud lords move one point of favor toward it, and it shifts what they ask to join you by up to 12.
* **Right to rule** runs from 0 to 100 and matters under your own banner. It starts at a tenth of your renown and grows with a marshal's office (5), an old keep taken (4), a lord won (3), peace made (3), a feast (2), a quarrel settled (2) and a marriage (10). Breaking your word costs 3 or 4, and burning a settlement 5. Below 20, truces cost half as much again and your lords lose a point of favor every six days. Around 50 it makes no difference to lords who might join you. It asks up to 8 more favor below that and up to 8 less above.
* **Heralds:** from 20 renown, each companion can once spend six days speaking for you, for 5 or more right to rule.
* **Friends and rivals:** every lord starts with some of each, and the encyclopedia lists them. A favor to one pleases the friends and annoys the rivals by a quarter as much. Rivals do not join each other's armies. From day 10 two rivals in your house may quarrel over land for eight days. Take a side (10 favor with one, 10 less with the other) or try to make peace, which works better with leadership, honor and rank. If nobody helps, one of them loses half their men, and in the end one may leave for the house that needs lords most.
* **Favor:** grows by 8 per gift of silk (one every six days for each lord), 6 per battle beside a lord and 20 for a release. Lords ride along at 10, join you at 30 if you are a marshal or ruler, and marry you at 40 if you have also done something for them.
* **Tempers:** each lord is kind, bold, proud or greedy. It decides what a gift is worth (4 to 12 favor), when they befriend you (6 to 16) and change sides (18 to 40 favor, 150 to 260 crowns), whether they attack at bad odds, and what they think of prisoners, burned villages and retreats.
* **Captured lords** can be kept, at 10 favor and 3 with every kind lord. They ride along or sit in a cell in your own town or keep, and their ransom grows from 120 crowns by 6 a day, up to 240. They leave when the cell falls or peace is made.
* **Regard** is what a house thinks of your side, from -100 to 100. It fades slowly. A gift (60 crowns, every five days) gives 10, peace 5, and a released lord 3 or 5. Taking a settlement costs 8, raiding 5 and beating a lord 2, and half of that pleases the houses at war with them. Declaring war costs 15, or 30 with a pact and 50 with an alliance. Breaking a pact also costs 5 renown and an alliance 10, and every other house trusts you 10 less.
* **Trade pact:** 30 days for 60 crowns, with a house you have peace with and at least 0 regard. It pays 2 crowns a day plus one for each of their settlements, and caravans earn a third more there. There is no war while it lasts.
* **Alliance:** 40 days for 120 crowns, at 30 regard, one at a time. Your allies fight your enemies, their lords beside you join your battles, and you may defend their land. An ally at war may call you to join: refusing or not answering within four days ends the alliance, for 15 regard and 2 renown.
* **The council:** open *Envoys and votes* on the Council page. It decides on war, peace (20 days, at the price of a truce), pacts, alliances, laws and land, at most every five days. Each lord has two votes, or three with granted land. You have two, plus one per 40 renown (up to 4), one per fief (up to 3) and 3 as a ruler. Lords vote by temper and situation. Friends lean your way, and 20 to 50 crowns can persuade one. A ruler may overrule the council, for 3 renown and 6 favor with everyone who voted the other way. A vassal can ask for land there.
* **Lords ask too:** from day 15 they bring questions of their own. The council of a vassal decides after four days with or without you. A ruler's council goes home unanswered.
* **Peace offers:** from day 12 a hostile house may send an envoy every four days. A weak one pays 40 to 400 crowns, a much stronger one asks for 60 to 400. Holding its lords makes an offer likelier. The offer may be a sum, a daily tribute or, for a ruler, a village on the border. Peace lasts 20 days.
* **Terms:** a marshal or ruler can propose terms to a house at war, on a page opened from Council: a sum, up to 40 crowns a day for the 20 days, one settlement, and whether captured lords go home. The page says whether they would sign. What they want grows with their strength compared with yours, and falls with their regard and each other war they fight. Land counts for 120 (village), 260 (keep) or 320 (town) crowns, plus 25 per prosperity and 4 per defender. The three towns that never fall, and the three old keeps, cannot be traded. Nobody gives up their last settlement.
* **The end of a house:** a house without land has 15 days to win some back. Then it ends. Lords who like you join your side, proud ones leave the country, and the others go to the houses that are left. If it was yours, you ride for yourself again. Lands that revolt later turn to nobody. A claimant can still bring a fallen house back.
* **Messengers:** from the People page, up to three riders at 10 crowns each. Within one to four days they bring news of any lord, deliver silk, or ask a lord of your side to come and ride with you for six days. A lord who would refuse in person refuses the letter too.
* **Truces:** eight days for 70 crowns, plus 45 for each other truce bought from that house recently. One is forgotten every 12 days.
* **People:** one notable in each settlement, and twelve companions. Four wait at home and cost 85 crowns, or nothing at 20 standing there. Eight move from town to town every 14 days and cost 55 crowns plus 30 per level, from level 1 to 4. The encyclopedia says where each is. Sela rescues a casualty per battle, Orin improves riding and aim, Bram adds a training point per victory, and Vey adds 3 focus. They fight beside you, gain levels, can wear gear from your pack, ride if you give them a horse, and rest four days after falling.
* **Offices:** on the Companions page, make one companion surgeon, scout, quartermaster and engineer. The office gives 1 step of help, 2 if it is the companion's own craft, and 1 more per four levels. For each step a surgeon saves one more soldier, a scout adds 1.5% speed and 8 units of sight, a quartermaster adds 4 loads and takes 2% off wages, and an engineer saves about half a day on an engine and wears a wall down by 3% more a day. Nobody wounded or away counts.
* **Opinions:** each companion likes one kind of deed and hates another, among burning villages, retreats, hunger, late pay, theft, defeats, heavy losses, mercy, beating a stronger enemy and feasts. Every seven days a friend in the company adds 3 to their mood, and a rival costs 5. Moods start at 60 or better and slowly return there. Below 35 they warn you, and below 15 they leave for 20 days, unless they govern a town or lead a party. For 40 crowns, a promise adds 20 and 2 per leadership, once every ten days. You can also send a companion away.
* **People on the road:** villagers bring local goods to the nearest friendly town and traders travel between towns, up to 20 parties. What arrives fills the stalls, lowers prices and may raise prosperity. Raiders rob them. You can buy a load, ask for news, or take the cart, which that house will remember.
* **Demands:** a company with twice as many fit soldiers as a foreign village has defenders can take 3 grain, plus 2 per prosperity, or 2 recruits, plus one per two prosperity, without a fight. It costs 12 standing, 4 regard and 2 honor, and 4 morale for recruits. Unless you are at war with that house, it also earns a 40 crown bounty. Each village gives once in ten days.
* **Burned villages:** a lord who will not take a village may burn it, greedy ones most often and kind ones never. It loses its goods and a step of prosperity, and earns nothing for eight days.
* **Contracts:** up to three at once. Notables ask you to deliver goods (each worth its price plus 10), escort a wagon (60 crowns), win a battle (85), clear a raiders' camp (95) or free a prisoner (120). Garrisons in towns and keeps also order two to four weapons of one kind, plain or better, within 14 days, for 48 to 72 crowns each. Others want their villagers trained (three days there, 80 crowns plus 8 per level, and three more men in the garrison), somebody to ride within 60 units of a settlement and count its soldiers (75 plus 8 per level), or a fugitive arrested with three of your soldiers (100). All but deliveries pay more with your level. Camps are attacked at night with your best eight soldiers and prisons with your best four; a prison break also earns a 30 crown bounty. Lords ask for goods, a letter carried (55, within at least five days, or two more than the journey takes) a rival defeated (160 plus 10 per level) or a debt collected from another lord (90 plus 5 per level). A debtor pays a friend or a famous captain, or a larger company, at the price of 12 favor. Lords change their request every four days.
* **Contract terms:** Finishing one gives 10 standing and 35 experience. Letting one expire costs 6 standing. Offers change every three days. Every 10 standing lowers prices by 1 crown, up to 3.
* **Visits:** walking around a settlement takes no time, and nobody can be hurt there. Towns, villages and keeps have different layouts and an interior. The innkeeper sells drinks, mercenaries and news. Town smiths improve gear up to fine for 80 crowns.
* **Trade:** nine goods, worth 12 (grain), 23 (iron), 34 (silk), 17 (timber), 20 (salt), 40 (wine), 14 (fish), 19 (meat) and 16 (cheese) before local changes. Every two loads sold in one place lower its price by 1 for a while. A place sells its own goods a third cheaper, and at least 5. Wagons hold 24, plus 1 per two soldiers and 4 per trade skill.
* **Price book** on the Market page records all nine local buy prices on arrival, trade and departure. Sales bring two crowns less. It lists visited markets by price with the observation date and a travel estimate. You can order a march from the book outside a settlement visit. Distant quotes can go stale.
* **Guild bank** in friendly towns shares one account. Deposit or withdraw up to 100 crowns per action. Each 700 crown-days pays one crown, with interest limited to the first 1,000 on deposit and a vault cap of 10,000. With an empty vault, borrow 200 once and repay 220 within 14 days. Repayments accept a partial purse. Overdue balances take up to 10 a day after wages. Deposits are closed until the loan clears.
* **Forge** in a friendly town makes one weapon per day. Materials depend on the weapon: a sword costs two iron and one timber, a pike one and two, a greatsword three and one. Magic weapons cannot be made. Each special part costs one more iron or timber. The first four pieces are plain, then fine. Keep the weapon or fill a town order directly for 20 XP, 4 local standing and the base cost of the goods plus 35 crowns for plain work or 55 for fine. Each town posts one order per four-day period starting on day one. Confirm twice in Pack to smelt a spare melee weapon into one iron. Master gear stays exclusive to loot and tournaments.
* **Spare horses** cost 35 crowns and sell for 20, up to 30. Each carries two soldiers on foot in turn. A company with enough of them marches up to 15% faster. They eat as much as half a soldier.
* **Warehouse** in Market holds 12 loads per workshop. Choose Make goods to process one load daily. A smithy uses timber as fuel to produce iron, a weavery uses salt in dyeing silk, and a winery uses timber for barrels of wine. Goods replace cash income on production days. Production stops during hostilities and when materials run out. Empty the warehouse before selling the workshop.
* **Ambushes:** apart from the bands on the map, raiders attack on 38% of days on the road with an escort, and 14% when you carry more than 12 loads. Fight, pay 25 crowns plus 5 per raider, or lose half the goods.
* **Workshops and caravans:** a workshop costs 260 crowns in a friendly town, one in each, and earns 6 plus prosperity a day, with 4 more for the town's best trade. It sells for 130. Up to two caravans, at 220 crowns, trade between two friendly places you choose, and pay on arrival, more for far and wealthy ones. A companion can lead one, which keeps most raiders away. Each has a 14% chance of being lost on every step near an enemy lord.
* **Tournaments:** three rounds in a town. The event changes every second day: three duels on foot, four against four, or three riders with lances, for which the town lends a pike. Each win pays 25 crowns and the champion gets a master piece. You can bet 25, 50 or 100 crowns on yourself, paid 4 to 1 below 30 renown, 3 to 1 below 80, then 2 to 1. Entering takes a day, with four days between entries.
* **Practice bouts:** once a day in each town, against a guardsman (12 crowns), a sergeant (25) or the champion of the yard (45). They take no time and nobody is hurt.
* **Books:** eight, one for each skill, at 160 crowns. A town sells two at a time, and others every twelve days. Reading one takes ten days on the road or at rest and adds a point to its skill.
* **Record:** the Captain page opens a list of what the company has done.
* **Crime:** stealing from a market may earn a 40 crown bounty, and raiding a village always earns 120. At 100 that house treats you as an enemy until you pay. Your own house does not attack you, but its markets, inns and volunteers close and your fiefs there pay nothing. Being caught at home also costs 3 renown and 3 favor with each of its lords. You cannot steal from places you rule.
* **Recruits belong to the people of their home.** The company can mix Tide, Thorn, Ash and free folk, and the Company page shows how many of each. Until you choose equipment for their division they carry the arms of their own people, trained ones get the bonus of their people, and nobody likes to fight against home: 10 courage less. Each division shows the rank names of its largest group. Losses fall on the largest group.
* **Mercenary companies:** three captains wait in towns, with 24 to 30 trained men each: *The Grey Lances* (riders), *The Nine Bells* (foot and archers) and *The Lamplighters* (foot and mages). Ten days cost 8 crowns a man. They ride behind you, feed themselves and take their share of the losses. You can hire one at a time. Houses that gather their lords hire them too.
* **Mercenaries:** 48 crowns for a veteran. A town has three and other places one, with one more every four days.
* **Skills grow with use,** up to 10. The next point needs 120 effort more than the last one did. One third of melee damage counts for power and of ranged damage for weapon skill, half of the mana you spend for focus, every 7 m on horseback for riding, 8 for a battle or 20 for a victory plus one per soldier for leadership, a third of what you sell for trade, 12 for each wounded soldier for surgery, and one per 12 map units marched for scouting. The four combat skills gain at most 150 in one battle, and only in campaign battles. Talents still raise any skill at once. The Captain page shows the progress.
* **Skills:** power, weapon skill, focus and riding for combat. Leadership adds daily morale, trade improves prices, surgery saves one soldier per battle, and scouting helps with slipping away and stealing.
* **Perks:** each of the eight skills opens one of two perks at 3 points and one of another two at 6. A choice is permanent. The Perks page on the Captain page lists all 32 and their effects.
* **Your own garrisons:** where you rule or hold a fief, soldiers of the company can stay behind as part of the garrison, for half pay. If the place falls, survivors return.
* **Companions' parties:** up to two companions can each lead soldiers of their own, for 40 crowns and with at least eight soldiers in the company. They guard a settlement, hunt raiders near it or ride with you, avoid stronger lords, find recruits and send home what they win. If beaten, the companion rests six days.
* **Ruling:** marshals and rulers give orders everywhere on their side, and others only in their own fiefs. Each settlement earns its prosperity times the tax rate, or tax plus 2 in a fief. Prosperity grows by 1 every nine days, up to 4.
    * **Buildings** take five days, one at a time in each place: market (120 crowns, prosperity up to 6), granary (90, 3 crowns a day), barracks (110, six more defenders) and, in towns and keeps, walls (150, a gate 1.3 times as strong). Garrisons grow to 11 in a village, 16 in a town and 22 in a keep, and with the days to 16, 32 and 40.
    * **Reinforcing** costs 45 crowns for four men, up to eight above that number.
    * **A governor** is a companion who stays behind. They add 2 crowns a day, plus 1 per three levels, and double the growth of the garrison.
    * **Granting land** to a lord gives 25 favor and halves its income to you. Your other lords lose 3. The three towns cannot be granted.
    * **Laws:** nine, and any number can stand at once. One can be made or ended every six days. A ruler who does so without a vote loses 1 favor with each lord who dislikes it.

      | Law | Gives | Costs |
      | --- | --- | --- |
      | The levy | Four more defenders everywhere | Falling standing, 8 loyalty |
      | Markets | Goods 3 cheaper at home | 2 crowns a day from each town |
      | Justice | Rising standing, 10 loyalty | A fifth of the income |
      | The tithe | A quarter more income | 6 loyalty, and 1 favor with every lord each 12 days |
      | Old rights | 12 loyalty in conquered places | A quarter of their income |
      | Common muster | Lords gather one more man a day | 6 loyalty |
      | Road wardens | Half as many raids on you and your caravans near your land | 10 crowns a day |
      | Granaries | Food 3 cheaper at home | 1 crown a day from each village |
      | Open council | Lords gain 1 favor every six days, up to 25 | Two of your own votes |
    * **Unrest:** under a ruler, lords without land lose 1 favor every six days. They complain at -9, and at -12 they leave with any land they hold.
* **Loyalty:** every settlement has 0 to 100, starts at 70, and moves by 1 a day toward 75 under its own people or 45 under anyone else. Where you rule or hold a fief, a governor adds 10, a granary 5, laws up to 22 and good standing up to 15. Each step of tax above 1 takes 8, and some laws take 6 or 8. Other rulers have good and bad years. Below 25, a conquered place with a small garrison may rise and return to its own house, except while you are in it.
* **After a conquest** you have until the next day to choose. **Spare** adds 20 loyalty and 8 standing. **Plunder** pays 60 crowns plus 45 per prosperity, half as much again in a town, and costs 15 loyalty, 15 standing and a step of prosperity. **Burn it down** pays half as much again, ends all income for 20 days, destroys the buildings and leaves 5 loyalty. Lords and companions remember it. If you do nothing, nothing happens.
* **Calming a place:** in your own settlements, give bread (4 grain, 12 loyalty, every five days) or punish the ringleaders (8 loyalty and at least 38, for 8 standing, every eight days).
* **Claimants:** from day 15 Aldith (Tide), Rurik (Thorn) and Serane (Ash) live in exile in another house's old town. With 60 renown you can take up one cause. You leave your house, two lords of the claimant's house join you, and the other two houses give you 15 days of peace. Hold that house's old keep and more of its people's land than its ruler does, and the claimant rules: you become marshal, with 20 renown and an ending of its own. Giving up costs 10 renown.
* **Feasts:** a house holds one for four days, every 15 days in turn. Attending gives 5 favor with its lords. In a town or keep you rule, hosting costs 100 crowns and two loads of wine, at most every 15 days. It gives 8 favor with your lords, 4 renown and 15 morale.
* **Siege camps:** besiege an enemy town or keep before attacking it. From the second day the garrison loses a ninth of its men daily, at least one. A garrison of six or more has a 16% chance each day to attack your camp. A ram takes two loads of timber and two days, a mangonel three and three, a siege tower four and four. A mangonel then takes 28% off the old wall every day, or 18% where Walls were built. After two days, a garrison of three or fewer, or a fifth of your numbers, surrenders for 5 renown. Once the wall is open, a third of your numbers is enough. In the Tide story, Hob's ram travels with you.
* **Other ways in:** three schemes in a siege camp, each with its chance shown. After a failure the garrison watches for three days.
    * **Bribe a guard** for 60 crowns plus 6 per defender: 30%, plus 6 per trade skill and 15 where people are unhappy, less 10 at a keep. For two nights the small gate is open. You storm at night, against a fifth fewer defenders.
    * **Poison the well** for 40 crowns: 35%, plus 6 per surgery skill and per step of a surgeon's help. A third of the garrison falls ill. It costs 8 honor, 20 loyalty and 15 standing there.
    * **Undermine the wall** with two loads of timber, in two to four days. Each day there is a 10% chance, less with an engineer, that the tunnel falls in and kills a soldier.
* **Defending a keep:** hold the walls against a lord, or ride out and face them in the open with a seventh of their men missing.
* **Prisoners:** the captain's blunt blows always take enemies alive, and every second one by your soldiers. A company guards 8, plus one per four soldiers, one per leadership and two per step of a quartermaster's help. It keeps the best trained. They eat half a share and slow you down. Every night 4% escape, or 10% when there are more than half as many prisoners as soldiers. A broker in a friendly town pays 12 crowns, plus 8 per rank and 8 for riders and mages. Setting them free earns 1 to 4 honor. You can recruit one a day, plus one per leadership, for 6 crowns plus 10 per rank and 3 morale.
* **Freed people:** lords drag prisoners of their own along. After you beat such a lord, up to twelve of them wait three days and would join you for nothing.
* **Formation:** set on the Company page. Each companion can lead one division; see *Captains of divisions*. Troops can use their standard kit and any equipment type the captain has bought.
* **Each day** costs wages and food. The company eats grain, fish, meat and cheese, from the largest store first. Running short of food or pay loses soldiers. Rest and battles take a day.
* **Morale of the company** moves toward a level each day: up by 4, plus leadership and the kinds of food beyond the first, or down by 3. The page *Morale and money* lists the reasons. An ordinary company stands at 70. Leadership adds 3 per point (up to 24), renown up to 10, each kind of food beyond the first 3, and a friendly town 4. Every three soldiers above 16 take 1. Recent victories add up to 18 and defeats take up to 24, fading by 1 a day. Hunger takes 30, late pay up to 30, a long siege up to 10, and winter in the open 6. Drinks, feasts and victories still raise it at once. Soldiers enter a battle with 15 more courage than the company's morale.
* **First steps:** a guide on the map suggests nine things to do, in order, and can be hidden. **Help** explains the campaign in seventeen topics and opens the encyclopedia, which describes settlements, lords, houses, soldiers, goods, equipment and companions.
* **Winning** gives crowns, renown, experience, training points and loot. Choose one to four pieces from about twice as many; the rest is sold for a fifth of its value. The pack holds 12 pieces. **Battle report** on the result screen lists who fought, fell and struck down enemies, and who is dead or wounded. **Losing**, or giving up a battle, costs 40 crowns and returns the company to a friendly settlement. If the captain falls, except when hunting raiders, they are also held for three days and lose a third of their crowns and one fine or master piece. Every third company casualty survives, plus one per level of Surgery and one with Sela. Wounded troops keep their rank, draw wages, eat and count towards the company limit. They return three days after the battle began, including the battle day. Only fit troops deploy, train or count towards forcing surrender. A small detachment can lose only soldiers it brought.
* **Saves:** custom battle settings are in `Briarwatch-setup.json`. Campaigns have three slots, `Briarwatch-1.json` to `Briarwatch-3.json`, in Unity's persistent data folder, each with a `.bak` of the previous save. Saves from the maps of nine and of 15 settlements still load and gain the new land and lords. The game saves after every campaign action and before each battle. **Saved copies** on the page of save slots keeps six more by hand, one from before the last battle and one from every fifth day, as `Briarwatch-<slot>-<copy>.json`.

## Scope

Single-player only, with no firearms. All art is procedural and can be replaced without touching the combat rules. Desktop keyboard and mouse are the primary controls. Touch and gamepad controls still need device testing, though they now cover every troop order and a gamepad can use every menu.

### Languages

The code contains only English. Every label is a `Caption`, which looks its text up in `Resources/Languages/<code>.txt` when the text is set. Each line there is `English = translation`, with `#` for a number and `@` for a name from the `[names]` section. `#2` or `@2` picks one by position when the order changes. A phrase without a translation stays in English and is added to `Words.Missing`; two tests fail if there are any. To add a language, add a file and an entry in `Words.Languages`. Chinese characters come from a font on the player's computer.

No match state is static, apart from the campaign slot to reopen after a battle. Pause stops the simulation clock and releases the pointer.

## Campaign and battle additions

### Laying an ambush

On the open map in woods or hills, Lie in wait runs the hourly campaign for up to 24 hours. Only a passing hostile free lord or active raiding band within contact distance qualifies. Detection risk is 24 plus half the company size rounded down and two per spare horse, less four per scouting rank, scout help, six for the scout companion, twelve at night and nine in fog. Clamp to 5–95 percent. The page shows current conditions and the roll uses conditions on contact. Once a target passes, wait until tomorrow to hide again.

A spotted company meets the enemy normally. Otherwise the captain can let the enemy pass or lead Operation.Waylay personally. The enemy marches across the field beside the trees and has no commander orders for ten seconds. Individuals still defend themselves. The normal encounter owns all casualties, rewards, prisoners and pursuit. Withdrawal spends surprise and a saved opportunity preserves the original target.

### Support at the gate

In a town or keep, archers and mages normally give covering fire. When fewer than two ordinary assault troops remain outside the closed gate, shooters without a clear target move up and strike the gate. A hold or retreat order still takes priority. This applies whichever side storms the wall.

### Town street

For a walled town with at least 12 ordinary defenders, reserve a quarter rounded down, clamped to 4–12. Keep those fighters alive and away from the courtyard, including when defending a friendly town. Pick evenly spaced entries through the ordinary garrison so the gate keeps a share of its front ranks and veterans. Losing the courtyard moves the survivors to an open street with two lines of barricades and two gaps per line. Even if the entire courtyard guard has fallen, the attackers must face the reserve. If the captain is down, the company fights on and the camera follows a surviving ally. At most 16 per side fight at once. The first vacancies fill after five seconds, then one per side every 2.2 seconds. Defending captains may drive off attackers by reducing a force of six or more to one third. Keeps retain the eight-a-side hall.

`InLastStand` stops work on the walls, fleeing and attempts to contest the courtyard. Only `InHall` restricts magic under a roof and accelerates damage between soldiers. The street retains weather and outdoor damage. The normal campaign casualty list contains the reservists exactly once. The captain leads a siege in person.

### Cavalry and morale

An open-field charge checks the first impact of each run at speed six or higher. At least two fighters in the struck division must already have opponents within five metres. The mean direction to those opponents must be coherent and the approach must be from the side or rear. A braced pike facing the charge within four metres blocks that impact. Four different riders, including a mounted captain, must arrive from a similar direction within two seconds and 15 metres of the final contact.

The division loses 15 courage within 15 metres, scaled by `Firmness` for leaders and banners. Its cooldown lasts 20 seconds. Detachments use their actual order group. If a fighter switches targets to an incoming rider between impacts, the previous opponent can still establish the front for up to two seconds while alive, present, within five metres and in clear view. A horn sounds and the message identifies the cavalry's side and the shaken division. Timed battle notices appear on a dark panel between the health and equipment displays. Individual swings, arrows, spells, and incidental rear hits never call this rule. The ordinary casualty effect is unchanged.

### Stakes before battle

When a lord or band attacks, or when defending a village, choose Set stakes on the map. The three seven-metre rows start in front of the bow sector. Choose left, centre or right for each. Only starting the fight spends a timber. A row checks both directions for the nearest clear ground around a house or tree in one-metre steps. Stakes give no missile protection. Horses on either side moving at speed three or more take 45 damage, stop and stagger for 0.8 seconds. Paths leave extra clearance for a turning horse.

The ordinary fortified camp remains a separate choice. Neither sending the company nor withdrawing buys stakes. A withdrawal spends the original timber and leaves the surviving enemy in the usual state. `attacked` records an incoming lord contact across a save. An old save without that evidence still allows the normal meeting.

### A challenge before battle

Approaching a hostile lord in the open now shows the meeting first. A free, present lord can be challenged once. Bold lords issue their own challenge on 35 percent of rolls. Refusing costs three morale. With enough renown the acceptance chances for bold, proud, kind and greedy lords are 94, 88, 50 and 18 percent. A following of 20 soldiers sets the fame benchmark at 40 renown. Every two points short reduce acceptance by one point, up to 35, with a four percent floor. There is no separate lord renown stat.

Accepting or issuing a challenge commits to leading the field battle. A refusal by the lord starts battle immediately. During a duel only the two leaders move and exchange melee attacks. Stepping beyond eight metres forfeits the duel. At one fifth of starting health a leader yields. At 45 seconds compare remaining health percentages, with a tie favoring the lord. Both leaders survive. The loser returns wounded and the losing side loses 20 courage. A losing lord starts at 65 percent health. A losing captain loses 35 points of daily vigor, down to a floor of 20. Winning earns three renown and two honor.

The meeting remembers a response when saving and withdrawing. Before committing to a duel, the ordinary encounter options remain available after answering an incoming challenge. Neither delegated combat nor withdrawal resolves a duel. The captain can break off once the field battle begins.

### Militia

Visit a fief and open Holdings, then Militia. A marshal or ruler can do the same at any friendly settlement they rule. A settlement sends three recruits plus two per prosperity level for eight days, once in 20 days. The settlement loses four loyalty, or nine during autumn. Losing half the recruits costs another eight once. The survivors return at the end of their service or when their side loses the settlement. The recruits represent civilians and do not increase the returning garrison.

Recruits have 62 health, ordinary local arms and no promotions. They join through `Muster` and share losses as a borrowed roster, including on withdrawal or when sent without the captain. Their projected strength in delegated combat is three quarters of ordinary foot. They eat with the company, without wages or permanent places. While they are away the settlement pays no tax or workshop income. Save repair restores valid rolls and their separate per-settlement cooldowns.

### Sow discord

Council → Sow discord lists eligible targets. One plot runs for three days. The upfront price and the chance shown at payment are fixed. Scouting adds three percentage points per rank and Trade adds two, with a total chance capped at 85 percent. The results appear in Council news. After any result the company waits six days. Discovery costs four honor and ten regard with each targeted house.

- Spend 90 crowns to start a fight between two free rival lords of a hostile house. The chance starts at 43 plus half the magnitude of their rivalry. Their bond falls by 27 in total. Normal rules decide who loses men or leaves the house. This does not clear a quarrel at home.
- Spend 70 to stir a conquered settlement under hostile rule with loyalty below 45. The chance starts at 78 less loyalty. Success subtracts 24 loyalty. Daily unrest still checks garrisons and sieges before allowing revolt.
- Spend 180 to break a current truce between two other surviving houses. The chance starts at 37 percent. Success ends their pact without declaring war on the captain's side.

Recheck eligibility on resolution. If the target is gone, no longer hostile where required or otherwise ineligible, the courier returns empty-handed. No extra penalty applies.

### Company ambitions

On Company or Captain → Record, choose one of three eligible goals. Current fiefs, troop strength, renown, town events and contracts shape the list. When fewer than three eligible goals remain, only the unfinished ones appear. The eight goals are to win while outnumbered, win a tournament, capture a lord, promote ten soldiers to elite, hold at least one fief for seven consecutive days, fulfil three contracts, win four practice bouts or strike down twenty enemies in person.

Selection stores the relevant `Tally` total. Only the increase counts. Promotions on either branch count, and losing the last fief breaks the streak. Outnumbered uses the armies in the plan before casualties, including leaders, heroes and reinforcements. Victories and captures can count when delegated. A withdrawal can add personal takedowns but never a victory. The house stories neither advance nor reset an ambition.

Success earns eight renown and ten morale up to the normal cap. That ambition is retired for the campaign. Giving up costs five morale, clears progress and delays the next choice by four days. These are campaign choices only. The saved tally, baseline, completion mask and cooldown are repaired through `Recorded`.

## Field commands and encounters

### Equipment and orders

Open Formation in the campaign or custom setup. The final column selects one Foot filter and one Riders filter. Shields require a usable shield. Pikemen carry a bracing weapon in any slot. Heavy cavalry have chain or plate and no usable loaded launcher. Horse archers carry a loaded bow or another non-throwing launcher usable on horseback. Applying deployment assigns eligible rank and file to Vanguard and Reserve on open fields, except prepared ambushes. Named leaders stay at their posts. Cycle with G and rejoin with N. The two detachments share the same limit as manual splits.

Aim at a visible division on an open field and press **F7**. Selected mounted divisions make one pass, ride through contact and hold five metres behind the captain's position at recall. The first breakthrough starts a 1.65 second withdrawal countdown. Losing the mark or spending 15 seconds on approach also recalls the division. New movement orders take precedence.

**F8** prepares the selected missile troops and offensive spellcasters. Press it again to release once, together, after at least 1.15 seconds of preparation. Each soldier checks readiness, ammunition or spell cooldown, distance and cover. Close melee takes priority. They hold fire afterwards. Use H to resume. On the orders map, LB with X and LB with D-pad down give the two orders. Touch has One pass and Volley fire on Orders.

### A raid before the assault

Choose Raid engines then defend when an enemy lord comes to friendly walls, or turn on Raid engines in a custom Hold battle. Up to four regulars ride with the captain, borrowing horses as necessary. The enemy posts up to five guards. The rest arrive after 14 seconds. E next to an engine deals 180 damage every 1.5 seconds at most. Melee and destructive spells also work. E back at the gate begins the assault. A fallen captain leaves the survivors to defend. Siege works keep their exact health and destroyed engines stay destroyed. The tower appears against the defending player when at least 30 attackers deploy. Street reserves stay in reserve.

On the rampart, stand within 1.1 metres of an occupied ladder's centre and use E to push. For an empty ladder, stand within 45 centimetres. Move aside before using E to leave the wall. Climbers take 45 base blunt damage and fall for 1.4 seconds. After a second on the ground, keep a soldier by the foot for 2.5 seconds to raise the ladder. Attacking captains can use E there and stay nearby. A defending archer needs 1.5 uninterrupted seconds close to a busy ladder. A raised ladder gets 14 seconds of protection against automatic pushes. The tower has its own access.

### Where the armies meet

In open campaign encounters the last march direction and nearest landmark determine which line holds the main hill, starts by the trees or is closer to the ford and bridges. Roads retain travel speed across woodland and water. The field uses real slopes, cover and wading penalties. Old saves without a bearing can use a nearby hostile lord or band. Sieges and prepared ambushes keep their layouts.

Hail a loaded trader within normal contact range. An enemy caravan brings five guards plus two per load before difficulty adjustments. A friendly caravan can be defended against a real active band within 120 map units. Watch the orange trader markers. These encounters use road traders. The player's workshop and investment routes continue their existing operations.

Wagons and pack animals block movement. Stay within five metres of the wagons. A band uncontested there for six seconds takes a load. During interception unguarded loads start escaping after 35 seconds, one per exposed wagon every six seconds. The tactical map marks exposed carts red. Winning a defense removes the band and the saved goods continue to market with the trader. Losing or withdrawing forfeits them. Interception fills free cargo space with the actual commodity on victory. An escaping merchant keeps the remaining cargo. No caravan can pay twice for the same goods.

## Service, battles and sieges

The [thirteen-feature ledger](Agents/Thirteen.md) tracks acceptance and test runs. These rules extend the existing single-player campaign and custom battles. The same captain remains in play.

### Field book

Open **Company → Field book** outside a visit. The book has four pages.

- **Service records (M, A)**. A soldier keeps a number, date joined, rank, battles, kills, last field kit and the commanders served under. One year is four 14-day seasons. Only actual deployments and enemy takedowns earn personal credit. New identities fill gaps in old saves. Rank changes carry a soldier's history forward. In a personally fought battle a known fallen soldier takes priority within their arm. Unattributed losses still take recruits first. A patient keeps their record and slot.
- Three kills, or at least two kills over at least two deployments, earn a name. Use **Swear in** on a fit, distinguished soldier with field kit. Up to four field companions retain the last issued gear, receive 25 extra health, fight in their old division and recover for three days after falling. Each replaces one regular and still occupies one company place. They stay behind on small lair, rescue and fugitive missions. They are separate from the twelve story companions and their offices.
- **Army service (K)**. A free allied lord with four or more troops can hire the captain for one day. An independent captain without a contract may serve a non-hostile lord in good standing. Meet them in the same settlement or within 42 map units. Their men and issued kit take the field. The company stays behind and continues normal upkeep. The lord rides against a real band within 120 map units when possible, otherwise a local patrol. Hold with the line until the charge at six seconds. The captain earns command after surviving three victories. Foot soldier, veteran and officer pay is 18, 28 and 42 crowns for victory, half on defeat. Re-enlist for another patrol from the same page.
- **Rivalries (L)**. A lord remembers wins, losses, captures, humiliation and mercy. Defeating a lord adds two grudge points. Capture or ransom adds one each. Winning a personal duel or putting a prisoner in chains adds three. Mercy removes five. The range is zero to ten. At three, a hostile rival hunts from 145 map units instead of 85 and risks facing a force less than three times their size. An eligible rival demands a rematch. Resolving or refusing a challenge sets a four-day delay for the special demand. Truces, safe time after battle, siege restrictions and ordinary challenges still apply.
- **Championship (O)**. The best round count in each town contributes up to three points per season. Five returning contenders appear on foot, mounted or as opposing team leaders. Score in at least two towns, collect four points and rank in the top four. Enter the final in a welcoming town from the book or lists. The strongest three opponents fight in ascending order on foot, each with 28 extra health. One attempt per season. Victory pays 240 crowns, 12 renown and 90 experience. Town cooldowns and wagers are separate. The table resets at the start of each season. Titles persist.

### Deserters (N)

Low morale below 24 and unpaid wages can put former soldiers on the map. They leave their actual roster, keep their ranks and field gear, and can join other deserters within 65 map units. They have one day to get away before the daily lord sweep can catch them. Deserters do not gain generic band recruits. Intercept them like raiders. A battle fields the people in the band without multiplying their numbers for difficulty. A retreat preserves surviving opponents. Victory removes the party.

### Orders and standards (B, C, E)

- **Recover banner** with the interact binding (E by default) within two metres of friendly fallen colors. A nearby allied foot soldier can take them after three seconds. The standard restores its existing local morale effect and can fall again.
- Pause and choose **Field orders**. Select a division or all troops. Choose automatic, polearms, shields, sidearms or blunt weapons. A matching item must be carried. A shield needs a compatible weapon and remaining durability. Soldiers without a match keep their normal choices. Armor, mounts and the two magic slots remain separate.
- In an escapable open campaign fight, **Cover withdrawal** holds the selected division at the captain's position. All defaults to infantry. Archers, anyone below half health and other divisions head for safety. The captain can fight with the rearguard. Reach the southern exit within six metres without a nearby enemy to break off. Ordinary withdrawal losses, injuries, enemy attrition, remaining health and the six-point morale cost still apply. Cancel to regroup.

### Siege changes (G, H, I, J)

- Attackers can interact again during the ascent of a side ladder to land on the parapet. Otherwise the climb continues to the yard. Walk along either wall to fight the archers and clear the end platform. The gatehouse and a collapsed section interrupt the walk. Inside, use the stairs near each ladder or interact at the landing. Interact on the wall to descend. Push and ballista prompts still take priority when available.
- **Siege duty** cycles a division between automatic, ram, left or right ladder, tower and covering fire. Assigned crews dismount. A lost engine sends its crew back to automatic duties. Ladder parties clear defenders before descending. The captain can fight alongside them.
- A town with a street reserve and at least 24 defenders on the plan has an inner gate. When the outer gate opens, defending captains can select **Fall back to the inner gate**. The existing last-stand transition brings forward survivors and reserves. The inner gate has 360 health. Soldiers inflict 8 per blow, the attacking captain 22 or 40 with a heavy strike. The final street fight starts once it breaks.
- In a campaign defense, a free allied lord outside the settlement and within 110 map units can appear behind the attackers. Arrival takes nine seconds plus one tenth of the starting distance in seconds. Up to 12 soldiers arrive with the lord subject to space. Count their losses against that lord. A lord already present cannot arrive again.

## Command and campaign additions

See the [twelve-feature ledger](Agents/Twelve.md) for progress and recovery instructions.

- **Inspect ranks** on the formation page opts into an on-foot inspection before ordinary open-field rout battles. The deployment stays on your side. Move and look normally, cycle divisions, use Interact to place the selected division and Attack to begin. Pause → Field orders also offers placement. The clock, enemy and projectiles wait. Surprise attacks, duels, service, camps and convoy missions keep their own starts.
- **Brace spears** in Field orders sets a holding point three metres ahead, dismounts the selection and forms two or more ranks with 1.3 m spacing. Only a carried bracing weapon can stop a horse. Formed pikemen set their points toward incoming horses within 12 m in the forward arc. Release with a movement order. Flank attacks and infantry remain threats.
- **Defense** cycles the selected division through gate, left ladder, right ladder, towers and reserve. Tower troops use the inside stairs. The yard reserve holds farther back with a five-metre engagement radius. Movement orders or a change to a final stand release the posting.
- **Company → Field book → Company affairs** lists bodyguards, the roll of honor, companion ties and prisoner exchanges. Mark up to four fit elites by name. They use their ordinary roster slots and protect the captain against enemies within seven metres. Retreating, climbing or losing the captain supersedes guard duty. The memorial records dead elites, known soldiers and soldiers with five battles. It excludes the wounded.
- Pairs of companions gain one point for victory or lose one for defeat. Joint command adds one to a victory. A fellow officer going down under the other's command costs two instead of the command bonus. The range is −8 to +8. At +3 or higher both gain two mood points after fighting together. At −3 or lower both lose three.
- **Request aid** in paused field orders calls a free allied lord within 160 map units. The nearest eligible army sends the lord and up to twelve soldiers after nine seconds plus one second per ten map units. The existing reserve, side limit, lord's men and battle duration still matter.
- **Army service** lets you toggle one patrol or five battles. In a term you follow the same lord between sorties against nearby bands or local patrol opponents. Leave via the map or field book. Complete five battles with three victories survived in this term for a fine sword, sold at half value if the pack is full. A captured or otherwise unavailable employer can end the term early. Existing wages and lifetime promotion progress carry over.
- **Prisoner exchange** uses two soldiers to recover one captive or four to recover a companion. A carried lord of the captor's house redeems up to five soldiers or one companion. Ordinary captives must belong to that house too. At most one fallen companion is taken in a lost encounter with a lord. Defeat their captor, arrange an exchange or wait eight days from the defeat. Their injury recovers separately.
- **Siege terms** keeps the existing starvation demand. Safe passage needs one day, double strength and another friendly settlement for the defenders. Its garrison fills up to local capacity. Evacuation requires matching their strength and paying 60 crowns plus six per garrison soldier. The garrison disbands. Both use the usual conquest and employer rules without battle loot.
- **Pack → Share the spoils** offers up to nine items from defeated enemies, with existing shares and sale rules. Only living, riderless enemy mounts on the field qualify. Actual carried weapons, their parts, launchers and armor retain their grades. Abstract campaign fights still roll loot.
- In regular open encounters with a commanded enemy host, bold lords press, kind lords hold high ground, proud lords flank, and greedy lords send a wing toward cover before springing a trap. The last group attacks on approach, losses or a time limit. Standard orders remain for small forces, recruits and special missions.

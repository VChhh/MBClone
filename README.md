# MBClone • Briarwatch

An original single-player, third-person battle game for Unity 6000.3.2f1, inspired by *Mount & Blade*, with magic instead of firearms. Fight duels and custom battles of up to 50 vs 50, or lead a company through a campaign.

## Play

### Command and campaign

- On **Formation**, enable **Inspect ranks** before an open battle. Walk the line, select a division with **G**, place it with **E**, then attack to begin. The enemy waits while you deploy.
- Pause and open **Field orders**. Choose **Brace spears** to meet a charge. In a siege defense, cycle **Defense** to post a division at the gate, either ladder, the towers or the reserve. In open campaign battles, **Request aid** appears when a nearby allied lord can send troops.
- **Company → Field book → Company affairs** lets you appoint up to four elite bodyguards, read the roll of honor, check companion ties or exchange prisoners. In **Army service**, toggle **One patrol** to **Five battles** to follow a lord for a term.
- At a siege camp, open **Siege terms** for surrender, safe passage or evacuation. After a battlefield victory, **Pack → Share the spoils** lets you claim equipment and surviving horses.
- Watch the enemy lord. Bold leaders charge, proud leaders flank, kind leaders defend, and greedy leaders may try to lure your company into an ambush.

See the [rules and limits](Docs/Skirmish.md#command-and-campaign-additions) and [manual checks](Docs/Playtesting.md#manual-checks-for-the-twelve).

### Getting started

On **Formation**, cycle the last column for Foot and Riders to split off soldiers by equipment. Apply deployment, then use **G** in battle to select Vanguard or Reserve.

The map shows which line starts near woods, high ground or a bridge. Click a trader on the road to intercept an enemy caravan or help an ally marked **Raiders nearby**. Guard the wagons to save their cargo.

When a lord attacks your walls, choose **Raid engines then defend** to lead a mounted party outside. You can also try **Raid engines** in a custom Hold battle.

Open **Company → Promotion tree** to train fit soldiers. Each recruit has two veteran paths and each veteran has two elite paths. Choose the destination directly, even if recruits remain in the source division.

Choose **Field equipment** on Company, Captain or Custom battle. Select the captain, a companion or a division. In the campaign, use the **Rank** button to customize a division's veterans and elites. Each fighter carries four items and prepares two spells. A typical set is a sword, bow, ammunition and shield. Armor, horses and the pack have separate space. **Spell 1** and **Spell 2** show each spell's power requirement. Raise Focus or promote soldiers to unlock more spells. Choosing a spell enables automatic casting for that troop or companion.

In **Campaign**, check **Company** for fit and wounded troops and **Captain → Weapon practice** for weapon ranks. **Market → Price book** compares prices you have seen and lets you march to a market. In friendly towns, open **Guild bank** to deposit or borrow, or take iron and timber to the **Forge** to outfit the company or fill an order. **Captain → Melee weapons** and **Ranged weapons** list 16 melee and 12 ranged weapons, eight of them magic and sold only in towns. Skills grow as you use them. **Captain → Perks** and **Armor pieces** develop the captain further. If you are attacked in the open, a load of timber lets you **fight from a camp**. **Help → Encyclopedia** describes places, lords, soldiers, goods and equipment. An owned workshop also has a **Warehouse** for supplies and daily production.

Open the project with Unity Hub. Open [Briarwatch](Assets/Scenes/Briarwatch.unity) and press Play. This is also the first enabled build scene. The terrain, characters and interface appear when the scene runs.

| Mode | What it is |
| --- | --- |
| Campaign | Lead a company across an open map with 15 settlements you can walk around, in a war between three houses. Start in House Tide or as an independent captain for hire. Follow the story of the house you serve, or raise your own banner. Lords travel, fight and take land, and raiders roam the country. A guide suggests the first steps. Choose a name, looks, background, banner and difficulty. There is trade, workshops, caravans, contracts, crime, tournaments, marriage, loot, companions and sieges. Houses sign trade pacts and alliances, and a council of lords votes on war, peace, laws and land. Once you rule, there are buildings and feasts. Three save slots, each with saved copies. |
| Custom battle | Choose the objective, map, time of day, weather, armies, enemy skill, reserve waves, formation and captain. Your choices are kept for next time. |
| Quick battle | Six against six. Defeat every enemy and stay alive. |
| Duel | One opponent, on foot. |
| Practice | A stationary target. |
| Tutorial | Ten short lessons on the practice ground. |

**Options**, in the camp and the pause screen, sets the volumes, look speed, view angle, text size, language (English or Simplified Chinese), screen, detail and keys. These are the default keys:

| Action | Keyboard and mouse |
| --- | --- |
| Quick battle or practice, from camp | Enter or T |
| Move and look | WASD and mouse |
| Sprint or gallop | Hold Left Shift |
| Dodge | Left Ctrl |
| Melee or ranged weapon | 1 or 2. Repeat 1 to cycle carried melee weapons. |
| Strike or shoot | Left click |
| Charged strike | Hold left click, move the mouse to choose a direction, release |
| Cancel a charged strike | Right click |
| Guard, or zoom with a ranged weapon | Hold right click; move the mouse to choose the guard direction |
| Heavy strike | F |
| Kick, or bash with a raised shield | X |
| Cast, switch between equipped spells | Q, Tab |
| Mount or dismount | E near your horse, or any horse that has lost its rider |
| Jump, crouch | Space, C |
| Float: rise, sink | Space, C, after casting the spell. Cast again to land. |
| First person, or back over the shoulder | P |
| Climb a ladder or fire the mangonel, in a siege | E beside it |
| Take a weapon from the ground. Arrows are picked up by walking over them. | E beside it |
| Take or leave a place on the wall, when defending a keep | E inside the wall, behind a ladder |
| Speak, trade or go through a door, in a settlement | E beside the person or place |
| All troops follow or charge | T |
| Show the map and orders | M |
| Choose a troop group | G |
| Position troops during inspection | G selects the division, E places it ahead of you, Attack begins battle. |
| Set defense posts, brace spears or summon allies | Pause → Field orders |
| Charge, follow, hold, advance, back, retreat | F1 to F6 |
| Charge through a division once and regroup behind the captain | Aim at an enemy and press F7. |
| Volley with missiles and attack spells | F8 to prepare, F8 again to release. H returns to free fire. |
| Gamepad with orders map open | Hold LB and press X for one pass or D-pad down for volley. |
| Sabotage engines and escape | E next to an engine, then E at the gate. Reinforcements arrive after 14 seconds. |
| Push or raise a wall ladder | E directly over it on the rampart, or E at the foot and stay nearby. |
| Target an enemy division | Aim at a visible enemy and press F1. Aim at open ground and press F1 to clear the target. |
| Hold the point under the crosshair | Z |
| Formation shape, spacing | V, B. Choose Shieldwall with a movement or hold order to raise shields. |
| Hold fire, dismount or remount troops | H, J |
| Split the selected division, or send a detachment back | N |
| Turn the selected troops to where you look | K |
| Let your lieutenant command, or take the command back | L |
| Pause or resume | Escape |
| Leave the battle | R. In a campaign battle the first press pauses. **Break off** keeps your survivors when no enemy is close. **Give up** counts as a defeat. |

On the campaign map, click a place, a banner or open ground to march there. If you fall in a battle, your company fights on: strike watches another soldier, and sprint speeds up time.

In menus, a gamepad or the arrow keys move the selection, A or Enter confirms, and B or Escape goes back.

On a gamepad, hold the left shoulder to give orders: X charge, A follow, B hold, Y advance, RB back, RT retreat. The D-pad sets the division, shape, spacing and fire control, Select splits a division, the left trigger turns it and Start hands over the command. Both triggers together kick or bash. A jumps, B crouches, and the left trigger with D-pad down changes the view. On a touch screen, **Orders** opens the same choices.

### Field book and battle orders

Open **Campaign → Company → Field book** to see service records, swear in distinguished soldiers, join a nearby lord for a day, review personal rivalries and check seasonal tournament standings. Deserters can turn up as hostile bands carrying their old kit.

Pause a battle and choose **Field orders** for weapon preferences, a covering withdrawal or siege assignments. Use **E** near a fallen banner to recover it. Use **E** again while climbing a side ladder to fight on the wall. In larger towns, defenders can fall back to the inner gate after a breach. Friendly lords may attack the besiegers from behind.

## Develop

The [implementation notes](Docs/Skirmish.md) describe the systems and tuning. See the [reference comparison](Docs/ReferenceComparison.md) for remaining gaps and the [playtesting guide](Docs/Playtesting.md) for verification. The original [terrain showcase](Assets/Scenes/TerrainShowcase.unity) and [loader test](Assets/Scenes/TestTerrainLoaderScene.unity) remain separate examples.

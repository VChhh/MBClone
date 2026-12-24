# MBClone • Briarwatch

An original single-player, third-person battle game for Unity 6000.3.2f1, inspired by *Mount & Blade*, with magic instead of firearms. Fight duels and custom battles of up to 50 vs 50, or lead a company through a campaign.

## Play

Open the project with Unity Hub. Open [Briarwatch](Assets/Scenes/Briarwatch.unity) and press Play. This is also the first enabled build scene. The terrain, characters and interface appear when the scene runs.

| Mode | What it is |
| --- | --- |
| Campaign | Lead a company across an open map with 15 settlements you can walk around, in a war between three houses. Follow the story of the house you serve, or raise your own banner. Lords travel, fight and take land, and raiders roam the country. A guide suggests the first steps. Choose a name, looks, background, banner and difficulty. There is trade, workshops, caravans, contracts, crime, tournaments, marriage, loot, companions, sieges and, once you rule, laws, buildings and feasts. Three save slots. |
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
| Melee or ranged weapon | 1 or 2 |
| Strike or shoot | Left click |
| Charged strike | Hold left click, move the mouse to choose a direction, release |
| Cancel a charged strike | Right click |
| Guard, or zoom with a ranged weapon | Hold right click; move the mouse to choose the guard direction |
| Heavy strike | F |
| Cast, change spell | Q, Tab |
| Mount or dismount | E near your horse |
| Climb a ladder or fire the mangonel, in a siege | E beside it |
| Take a weapon from the ground. Arrows are picked up by walking over them. | E beside it |
| Take or leave a place on the wall, when defending a keep | E inside the wall, behind a ladder |
| Speak, trade or go through a door, in a settlement | E beside the person or place |
| All troops follow or charge | Space |
| Show the map and orders | M |
| Choose a troop group | G |
| Charge, follow, hold, advance, back, retreat | F1 to F6 |
| Hold the point under the crosshair | Z |
| Formation shape, spacing | V, B |
| Hold fire, dismount or remount troops | H, J |
| Pause or resume | Escape |
| Leave the battle | R. In a campaign battle the first press pauses, because leaving counts as a defeat. |

On the campaign map, click a place, a banner or open ground to march there. If you fall in a battle, your company fights on: strike watches another soldier, and sprint speeds up time.

In menus, a gamepad or the arrow keys move the selection, A or Enter confirms, and B or Escape goes back.

On a gamepad, hold the left shoulder to give orders: X charge, A follow, B hold, Y advance, RB back, RT retreat. The D-pad sets the division, shape, spacing and fire control. On a touch screen, **Orders** opens the same choices.

## Develop

The [implementation notes](Docs/Skirmish.md) describe the systems, tunable values and tests. The original [terrain showcase](Assets/Scenes/TerrainShowcase.unity) and [loader test](Assets/Scenes/TestTerrainLoaderScene.unity) remain separate examples.

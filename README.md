# MBClone • Briarwatch

An original single-player, third-person battle game for Unity 6000.3.2f1, inspired by *Mount & Blade*, with magic instead of firearms. Fight duels and custom battles of up to 50 vs 50, or lead a company through a campaign.

## Play

Open the project with Unity Hub. Open [Briarwatch](Assets/Scenes/Briarwatch.unity) and press Play. This is also the first enabled build scene. The terrain, characters and interface appear when the scene runs.

| Mode | What it is |
| --- | --- |
| Campaign | A story with three endings across nine settlements you can walk around, with contracts, trade, wages, recruits, companions, truces and sieges. Three save slots. |
| Custom battle | Choose the objective, map, time of day, armies, enemy skill, reserve waves, formation and captain. Your choices are kept for next time. |
| Quick battle | Six against six. Defeat every enemy and stay alive. |
| Duel | One opponent, on foot. |
| Practice | A stationary target. |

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
| Speak or trade, in a settlement | E near a named person |
| All troops follow or charge | Space |
| Show the map and orders | M |
| Choose a troop group | G |
| Charge, follow, hold, advance, back, retreat | F1 to F6 |
| Hold the point under the crosshair | Z |
| Formation shape, spacing | V, B |
| Hold fire, dismount or remount troops | H, J |
| Pause or resume | Escape |
| Leave the battle | R. In a campaign battle the first press pauses, because leaving counts as a defeat. |

## Develop

The [implementation notes](Docs/Skirmish.md) describe the systems, tunable values and tests. The original [terrain showcase](Assets/Scenes/TerrainShowcase.unity) and [loader test](Assets/Scenes/TestTerrainLoaderScene.unity) remain separate examples.

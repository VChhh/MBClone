---
type: reference
updated: 2026-12-25
by: codex
---

# The CampaignFilm test records a video of a campaign battle

[FilmTests.cs](../../../Assets/Skirmish/Tests/FilmTests.cs) plays an ambush and the battle after it, and writes `Logs/Previews/campaign-battle.mp4` (1920×1080, 30 frames a second, no sound) plus a still every 75 frames. Git ignores `Logs`. Run it with `-battlePreviews -testFilter CampaignFilm`. It takes about half a minute and needs a graphics device.

- The ambush requires a live band moving along the Eelbank road toward the company. Setting its destination equal to its starting point tells `Marches.Roam` to call `Wander` on the first tick. That can send the raiders away and stop the film before combat. Preserve the opposing routes when changing the setup.
- It uses Unity's own `UnityEditor.Media.MediaEncoder`, so nothing has to be installed. It only works in the Editor.
- **The battle is the same every time, but any change to combat rules changes how it goes.** With 28 raiders almost nobody was left for the melee part, and 33 raiders beat the company. 29 gives every part something to show. If the test fails with "Expected: Won", try other numbers of raiders before looking for a bug.
- Roads across water now produce a ford. The Eelbank battle can include a chase across the river after the action at the stakes. Check the final stills before changing opponents. The melee recording stops when the game ends, with a 75-second limit to catch a stalled battle.
- The recovery between spells and the draw time of weapons ignore a key pressed too early. Repeat the input until the state changes instead of pressing it once.
- The Cinemachine brain updates once per rendered frame. Code that steps `Simulate` several times and then reads the camera sees the old position; wait with `yield return null` first.

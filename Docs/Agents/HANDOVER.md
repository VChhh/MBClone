# Hand-over to Codex

Written by Claude on 2026-12-24, at the user's request. This is a snapshot: where it disagrees with [STATUS.md](STATUS.md), trust STATUS.md. Delete it once it is out of date.

**Since then**, Codex and Claude have added recovery, banking, smithing, promotion trees, field equipment and more on top of `bcec69d`. That work is committed too, and the test counts below are older. The user's decisions, the traps and the test commands still apply.

You wrote version 1 and most of version 2 of this game. Claude took over on 2026-12-23. This page covers what has changed since, what the user has decided, and what could trip you up.

## Before you touch anything

1. **Work in this folder, on the branch `briarwatch-v2`.** Your old working copy, `Documents/ChatGPT/MBClone` under the user's home folder, lacks later fixes. Do not continue there or copy files from it.
2. **Use `briarwatch-v2` for the game.** The original handover predated the request to publish this branch. On a new clone, check the remote branches and switch to `briarwatch-v2` before working. The default branch still contains the initial setup.
3. Run `git status` before you start. Any uncommitted changes you find were made after this page and may belong to the user or another agent.
4. Read [AGENTS.md](../../AGENTS.md), STATUS.md and the [memory index](memory/INDEX.md), then claim your area in STATUS.md. Claude has no claim, and nothing of Claude's is running.

## What the user has decided

| Decision | Detail |
| --- | --- |
| No builds | "do not build until I tell you to." Running tests is still expected. |
| No art for now | "the art can wait". Do not source or download any, and do not ask again. |
| Git | Commit or push only when asked. |
| Scope | Single-player. Magic, no firearms. Original names, art and data only. |
| Direction | Close the gaps against *Warband*, then keep comparing with *Warband*, *With Fire & Sword* and *Bannerlord*. |
| Autonomy | Make minor decisions yourself, ask about major ones, and pause at hard blocks. Update the docs and test along the way. |

**Still open:** the user has not named your first task. The list under *What to do next* is only a suggestion.

## What has changed since your version

| Commit | Contents |
| --- | --- |
| `7a3ff9d` | Your version 2, finished and merged by Claude, with a fix for shots hitting enemies behind the captain |
| `278bd2e` | Story campaign, settlements you can walk around, siege engines, audio, options, tutorial |
| `583ef18` | Living war between lords, ruling, contracts, siege camps, character creation, enemy commander, weather, Chinese translation |
| The commit after `bcaab44` | Open map with 15 settlements, stories for every house and companion, campaign guide, lords in battle, battles that continue without the captain, gamepad menus, and limits on theft, mercenaries and company size |

Documentation commits and the terrain loader commit (`c65a7e6`) are left out. [Skirmish.md](../Skirmish.md) has the file table, every rule and every balance value, and is up to date with the latest round.

Claude chose the balance values in the latest round, and the user has not reviewed them. The largest changes: becoming marshal takes 60 renown (was 30), an own banner 100 (was 30), and swearing to another house 30 (was 20). Company size now starts at 16 and grows to 50 with renown and leadership. Tune them if play shows a reason to.

## Read this before changing

| Area | Know first |
| --- | --- |
| Campaign, map or saves | [open-map](memory/open-map.md): the company can be in open country, and a new array with one entry per settlement must be added to `Grow()`, or old saves stop loading. New save fields need a default and a check in `Sound()`. |
| Houses and ownership | [campaign-allegiance](memory/campaign-allegiance.md): the player may leave Tide, so use `Marches.side`, and change owners only through `Marches.Change`. |
| Any text on screen | [interface-text](memory/interface-text.md): every phrase needs a line in `zh.txt`. The tests miss rare messages. |
| Sieges, soldier decisions or morale | [siege-balance](memory/siege-balance.md): small changes can reverse the result. Measure with `SiegeProbe`, on several slightly different armies. |
| Obstacles, or fighter size | [obstacle-navigation](memory/obstacle-navigation.md) and [shared-hit-bounds](memory/shared-hit-bounds.md) |
| Campaign actions | Add each new one to `RealmTests.Act`, which plays the random campaigns that check the rules and the translation. |

## Run the tests

Close the Editor for this project first, then run this from the project root. On 2026-12-24 it took 62 seconds: 86 passed, 0 failed, and 3 optional tests were skipped.

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.3.2f1\Editor\Unity.exe'
$root = (Get-Location).Path
New-Item -ItemType Directory -Path Logs -Force | Out-Null
$arguments = '-batchmode -projectPath "' + $root + '" -runTests -testPlatform PlayMode -testResults "' + $root + '\Logs\PlayMode.xml" -logFile "' + $root + '\Logs\PlayMode.log"'
$run = Start-Process -FilePath $editor -ArgumentList $arguments -WindowStyle Hidden -PassThru
$run.WaitForExit()
([xml](Get-Content "$root\Logs\PlayMode.xml")).'test-run' | Select-Object total,passed,failed,skipped
```

- **No result file** usually means a compile error. Search `Logs\PlayMode.log` for `error CS`.
- **Some of the tests:** add `-testFilter "FrontierTests|RealmTests"` to the arguments.
- **Screenshots:** add `-testFilter "Preview" -battlePreviews`. This runs `Preview` and `PreviewFrontier`, needs a graphics device, and writes to `Logs/Previews/`. Health bars and names look too high in these images. From the code, Claude thinks this comes from how the preview resizes the interface, but nobody has confirmed it in the running game.
- **Siege measurements:** add `-testFilter "SiegeProbe" -siegeProbe`, with or without `-second`. The results are the `##` lines in the log. The captain is healed at every step, so "unfinished" means that only the captain was left.
- **Missing translations** are written to `briar-missing.txt` and `briar-missing-screens.txt` in Unity's temporary cache folder.
- **Your sandbox** may stop Unity from starting, because it writes outside the project: licence, preferences and temporary files. If so, ask the user for permission instead of skipping the tests.

Claude's helper scripts and most balance probes were temporary and are not in the repository. Their results are under *Balance* in STATUS.md.

## What nobody has checked

- **Playing it.** There has been no manual playthrough, so feel and balance rest on tests and simulations.
- **Sound.** The files load, but nobody has listened to them.
- **Devices.** Gamepad input was only simulated, and touch has not been tried on a device.
- **Chinese text.** Claude wrote it, and no fluent reader has checked it.
- **Display options.** Resolution, full screen, detail and vertical sync have not been tried in a built game.
- **The build** in `Builds/Briarwatch/` is older than `583ef18` and everything after it. Do not judge the game by it.

## What to do next

Suggestions, not agreed with the user:

1. Use what the user finds while playing to tune the balance. The checklist is under *Manual checks* in [Playtesting.md](../Playtesting.md).
2. Compare again with the three reference games, and show the user the gaps before starting on large ones.
3. Fix the small known issues in STATUS.md.

# Project status

Last updated: 2026-12-23 by Claude.

## Active work

Claim an area here before editing it; remove the row when done.

| Agent | Area or files | Task | Since |
| --- | --- | --- | --- |
| *(none recorded)* | | | |

**Claude has taken over the expansion from Codex, at the user's request. This repository is the only place to continue it.** Codex's old working copy, `Documents/ChatGPT/MBClone` under the user's home folder, lacks later fixes. Do not copy files from it over this repository.

## Current state

**Version 2 is merged here and playable. Nothing since the initial commit has been committed.**

- **Modes:** campaign with three save slots, custom battle up to 50 vs 50, quick battle, duel and practice.
- **Combat:** directional strikes and guards, charged strikes and feints, shields that wear out, armor, hit zones, four melee and three ranged weapons, five spells, and horses that can be killed.
- **Troops:** infantry, archers, cavalry and mages, with group orders, formations, morale, and routes around obstacles.
- **Maps and objectives:** pass, quarry and orchard; rout, control, defend, siege and duel.

Rules and values: [Docs/Skirmish.md](../Skirmish.md). User decisions and direction: [memory/product-direction.md](memory/product-direction.md).

`Assets/Scripts/BehaviorTree/BehaviorTreeNode.cs` is an empty stub. Soldier AI lives in `Command.cs` and `Tactics.cs`.

## Verification

| Check | Result | Source |
| --- | --- | --- |
| Play Mode suite, including Preview | 26 of 26 passed, Unity 6000.3.2f1 | Verified by Claude, 2026-12-23, in this checkout |
| Menu, campaign, map and combat captures | Look correct | Verified by Claude, 2026-12-23 |
| Windows x64 build, in `Builds/Briarwatch/` | Built. Ran 15 seconds in batch mode with no logged errors | Verified by Claude, 2026-12-23 |
| Manual playthrough | Not done | |
| Gamepad and touch controls | Not tested on devices | |

## Known issues

None confirmed. Balance is untested by a person. In automated runs, sieges ended in under 30 seconds, which is probably too easy.

## Next steps

Suggestions, not yet agreed with the user:

1. Commit version 2.
2. Play through the manual checks in [Playtesting.md](../Playtesting.md) and tune the balance.
3. Continue comparing with the three *Mount & Blade* games, as the user asked. Gaps seen so far:
   - Custom battle settings are lost after each battle.
   - Campaign battles cannot use the formation screen.
   - The campaign has little beyond battles: one delivery quest, no characters to talk to, and only a message on winning.
   - Towns and castles are menus, with no places to walk around.
   - Sieges have one gate, with no ladders or siege engines.
   - Only three sounds and no music. All art is placeholder.

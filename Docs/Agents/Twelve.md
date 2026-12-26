# Twelve additions after the first published Briarwatch branch

Requested 26 December 2026. This is a new list A–L. The [previous thirteen](Thirteen.md) are part of the baseline. The user requested documents before gameplay and ongoing progress updates.

## Recovery procedure

1. Use `D:\Unity\MBClone`, branch `briarwatch-v2`, starting from clean `2dd8ec3`. Read AGENTS.md, HANDOVER.md, STATUS.md and the memory index. Check the claim and `git status --short`. Never reset, clean, stash or overwrite pending work.
2. Read the last checkpoint, inspect the source and paired metadata, then resume the first unverified row. Test reports go to Logs and stay out of source control. Check for a live Unity process before starting another. No player builds. The earlier push was a separate request.
3. Preserve single-player, the captain, magic, four carried slots, two spells, and third-person command from the battlefield. Use the simulation clock, the 100-per-side cap, real campaign troops and supplied gear. Keep old saves readable. Include English and Chinese UI and isolated campaign tests.
4. Work in groups, update this table and append findings after each group. Test with the 6000.3.2f1 Editor per [Playtesting](../Playtesting.md). Filter on Twelve while developing. Finish with the full suite including both preview flags, SiegeProbe and charge pairs, then check the second probe set. Baseline 354 passed, 13 scenarios completed and 24 paired charges had no winner changes. Check links, whitespace, metadata, branch, user controls and [mechanics](../Skirmish.md) before releasing the claim.

## Acceptance and progress

| ID | Feature | Player action and check | State |
| --- | --- | --- | --- |
| A | Defensive siege assignments | Post divisions at the gate, left or right ladder, tower positions or a reserve. Keep an ordered defense through contact and release it safely on transition. | Verified |
| B | Spear formations | Form multiple ranks, brace only with carried polearms and stop a frontal charge. Allow normal orders to release the formation. | Verified |
| C | Bodyguards | Choose specific elite soldiers, fight beside the captain, protect against threats and retain normal losses. | Verified |
| D | Reinforcement requests | Call an eligible nearby army during an open battle. Respect distance, existing engagements, capacity and actual casualties. | Verified |
| E | Military campaign service | Follow the same lord through successive engagements. Persist enrollment, wages, ranks and equipment rewards, with a safe way out. | Verified |
| F | Prisoner exchanges | Negotiate exchanges involving captured lords, companions and soldiers. Validate custody and transfer exactly once. | Verified |
| G | Siege negotiations | Demand surrender, offer safe passage or arrange evacuation before fighting. Resolve ownership, defenders and rewards consistently. | Verified |
| H | Battlefield spoils | Recover actual abandoned mounts, weapons and armor after victory within capacity. No duplicate claims or arena rewards. | Verified |
| I | Veteran memorial | Retain distinguished dead with identity, service and place of death. Exclude patients, deserters and living soldiers. | Verified |
| J | Deployment preview | Opt into walking the ranks before combat, reposition divisions directly and start from the inspected layout. | Verified |
| K | Companion relationships | Shared fights and command decisions change friendships and rivalries. Persist them and show practical effects. | Verified |
| L | Enemy commanders | Give leaders persistent tactical inclinations for charges, defenses, flanking and ambushes. Respect terrain and special missions. | Verified |

## Checkpoints

- 2026-12-26 02:04 local, Codex. Confirmed no active claim, recorded this work in STATUS and created the plan before gameplay edits. Start with A, B and J in FieldCommand, Command, Siege and Skirmish. Follow with C, I and K, then D, E and L, then F, G and H. Test and document each group.
- 2026-12-26 02:06 local, Codex. Postings.cs, FieldCommand, Command, Tactics, Deployment, Skirmish, BattleRules, Marches and BattlePlan implement defensive posts, bracing and on-foot deployment. Next test real movement, simulated time, orders, contact and tower routing.
- 2026-12-26 02:07 local, Codex. TwelveTests.cs covers posting through the pause menu, tower movement, two-rank carried pikes, frozen time and moving infantry before contact. Run TwelvePosts with earlier siege tests.
- 2026-12-26 02:08 local, Codex. TwelvePosts passed 26/26, including earlier coverage for ladders, street, wall and field orders. Updated rules. Next C, I, K in ServiceRoll, Recovery, Retinue, Command and new company pages.
- 2026-12-26 02:09 local, Codex. New Household.cs, ServiceRoll, Campaign, Street, Fighter and Command. Company affairs opens guard selection, memorial and relationship pages. Next exercise guard interception, true losses versus injuries, command consequences, UI and persistence.
- 2026-12-26 02:10 local, Codex. Added household, guard and memorial tests, plus four Company affairs pages in the bilingual tour. Next verify TwelveHouse and integrate D, E and L.
- 2026-12-26 02:14 local, Codex. TwelveHouse passed 32 of 33 checks. The escort was still 5.17 m away after 225 ticks, so check arrival for up to eight seconds. Added the allied horn in field orders and lord-specific openers in Warlord. Verify with service and rerun the company tests.
- 2026-12-26 02:15 local, Codex. Army service now toggles between a single patrol and five battles. Enrollment follows a specific lord, ends if unavailable, pays normal wages and awards a fine sword for three surviving victories on completion. Exit via map or field book. Test persistence and no double issue.
- 2026-12-26 02:16 local, Codex. Added real battle checks for all four lord openers and calling, delaying and losing allied troops. The five-day service test reloads the save between battles and checks wages progression, rank and equipment. Run TwelveHost with the previous group and language coverage.
- 2026-12-26 02:18 local, Codex. TwelveHost2 passed 32/34 including C, I, K and L. Home recruitment replaced a fallen reinforcement, so test above the daily recruitment cap. Allow ongoing service under a marshal and isolate term tests from external wars. Parley handles captured companions, automatic release and typed exchanges, pending tests.
- 2026-12-26 02:20 local, Codex. Siege terms builds on Demand and Conquer. Safe passage allows surviving troops to fill a nearby garrison. Paid evacuation disbands them. Both recheck terms at the point of transfer. Fixed the name conflict between the garrison page and the prisoner page. Next exercise the actual exchanges, siege offers, spoils and saved campaigns.
- 2026-12-26 02:20 local, Codex. Salvage takes actual enemy equipment and living stray mounts through the existing loot shares, selling and pack capacity. Map resolution keeps its abstract loot table. No arena, service, allied or summoned gear. Next run focused tests.
- 2026-12-26 02:22 local, Codex. TwelveParley2 passed 16/16 including all ten field and company checks, the new pages, language checks and existing surrender. F–H now have additional checks for terms, real capture and rescue, prisoner exchanges, abandoned mounts, saved gear and a full pack.
- 2026-12-26 02:24 local, Codex. TwelveGoods passed 20 of 21. The nine-piece spoils selection offered three of four mounts. Limit the fixture to one survivor and verify its actual breed and grade. Added the siege terms page to the tour and disabled special companion bonuses during capture. See Skirmish.md for rules.
- 2026-12-26 02:26 local, Codex. TwelveCoverage passed 21 of 21 focused tests including save/reload and the translated page tour. All A–L have targeted coverage. Updated controls, reference comparison, rules, status and manual checks. TwelveFinal is the expanded Play Mode run. Check results before starting the second probe.
- 2026-12-26 02:29 local, Codex. During TwelveFinal the film reached victory at 62.4 seconds. The 24 staged pairs have no timeouts or changed winners. Reviewed large English and Chinese previews of terms, company and service screens. Wait for the full report, then extend the spear test through actual collision and run the alternate suite. No player builds.
- 2026-12-26 02:31 local, Codex. TwelveFinal passed 369/369 with no player build. Seven standard sieges finished in 84–114 seconds. Extend three existing tests through the real Field orders menu and a frontal cavalry collision. Verify these with the second probe set.
- 2026-12-26 02:33 local, Codex. Completed A–L. TwelveSecond passed 39/39 after strengthening reinforcement, placement and frontal spear impact tests. Zero failures or skips in either final report. Across both sets all 13 scenarios resolved, eight wins and five losses. See Playtesting.md for times and manual checks. The current changes are local on briarwatch-v2 above 2dd8ec3. No player build, commit or push for this group. Claim released.

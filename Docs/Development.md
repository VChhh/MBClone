# Briarwatch • development record

## Baseline
Version 1 was a standalone six-a-side battle and a practice target. Version 2 added everything in steps 1 to 3 below. Codex wrote both; Claude finished, tested and merged version 2 on 2026-12-23. The project uses Unity 6000.3.2f1. The original scene, terrain and input assets remain shared with the prototype.

## Implementation sequence
1. Directional preparation, guards, weapon geometry, armor, mounts and a duel.
2. Battle setup, terrain, commands, AI, magic and objectives.
3. Persistent world, party, economy, diplomacy and siege progression.
4. Test the feature set, compare the remaining mechanics with the three reference titles and run another implementation and verification pass.

Use original locations, rules, models and data throughout. Keep quick play independent from campaign saves.

## Decisions and checks

Single-player only. No firearms. Starbolt has a 1.15 second preparation and a five-second recovery. Guarding or a hit can break the cast. The existing bow, throwable and crossbow fill conventional ranged roles.

Navigation uses a local, runtime Unity NavMesh for routing around obstacles, with character movement projected onto the sampled terrain. The open pass uses direct steering.

Campaign saves use three separate JSON slots under the Unity persistent data folder. The game records the previous save as a backup. A quick battle never awards campaign loot. Leaving an expedition counts as a defeat.

## 24 December 2026

The [reference comparison](ReferenceComparison.md) records what changed after the open-map release and which larger gaps remain. The town screens reuse the existing campaign slots and English and Chinese interface. The formation changes use the existing order controls. The player build remains untouched.

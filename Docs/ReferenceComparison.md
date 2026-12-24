# Briarwatch V2 and the three reference games

Reviewed 24 December 2026 against the local `briarwatch-v2` branch, starting at `bcec69d`. This comparison covers single-player mechanics. The project uses original houses, stories, rules and equipment. Magic occupies the high-impact ranged role. Firearms, multiplayer and production art remain outside this pass.

## What changed

| Reference mechanic | Earlier Briarwatch behavior | Implementation in this pass |
| --- | --- | --- |
| Warband distinguishes fit and wounded troops. [Manual, p. 36](https://shared.steamstatic.com/store_item_assets/steam/apps/48700/manuals/PDX5505US_Warband_Manual_US.pdf?t=1728557946#page=36) | Surgery prevented losses and survivors could fight again immediately. | Wounded soldiers draw pay and rations, keep their rank, miss deployments and recover on the campaign clock. Company shows readiness and the next return. |
| Warband develops weapon proficiencies through use. [Manual, p. 21](https://shared.steamstatic.com/store_item_assets/steam/apps/48700/manuals/PDX5505US_Warband_Manual_US.pdf?t=1728557946#page=21) | The captain spent talents on a single weapon skill. | Actual campaign hits also train each of seven weapons. Distance matters for shots. Captain shows individual progress. |
| With Fire & Sword offers loans, deposits and caravans. [TaleWorlds feature overview](https://www.taleworlds.com/en/Games/FireAndSword) | Workshops and caravans paid income. All money travelled with the player. | Friendly towns share a guild bank. Deposits accrue interest with time and a single outstanding loan has a repayment date and collection schedule. |
| Bannerlord gives players market intelligence. [Economy and Trade](https://www.taleworlds.com/en/News/286) | The player could only see local prices. | The price book compares dated observations for each good, shows prices after the selling discount and provides a route to a known market. |
| Bannerlord has free smithing and individual orders. [TaleWorlds e1.6.0](https://www.taleworlds.com/en/News/465) | The town smith improved existing equipment. | Weapons can be made, smelted, equipped or forged to order. Work improves quality and commissions earn town standing. |
| Bannerlord supports material storage and workshop production. [Development update 12](https://www.taleworlds.com/en/News/536) | Workshops provided fixed income only. | Owned workshops can store six goods. Production uses player supplies and yields a product for collection in place of that day's cash. |
| Bannerlord allows targeted orders and shield walls. [Targeting](https://www.taleworlds.com/en/News/547) and [formations](https://www.taleworlds.com/en/News/174) | One selected division could charge generally or form up at a point. | Aimed charges mark an enemy division on the tactical map. Shieldwall packs soldiers closer, slows movement and raises shields before melee. |

## Army update

The Company page now shows house-specific branching promotions. Each recruit can reach four elite roles through a choice of two veteran roles. Field equipment uses four carried slots and a separate pair of power-gated spells. Armor, mounts and the pack remain separate. Spell power is specific to Briarwatch.

## Gaps closed on 24 December, after the army update

Claude listed these against `58bdb48`, and the user asked for all of them. The descriptions of the reference games come from general knowledge, without links. Values are in [Skirmish.md](Skirmish.md).

| Gap | In the reference games | In Briarwatch now |
| --- | --- | --- |
| Enemy equipment | Each faction's soldiers carry different weapons | Each house arms its soldiers in its own way, with more variety at higher ranks |
| Withdrawing | You can leave a battle with your survivors, and a large battle has several rounds | Break off when no enemy is close, and fight again the same day. Large enemy armies send reinforcements |
| Town sieges | Towns have walls. Attackers also use siege towers, and defenders have engines | Towns have walls. There are siege towers and a ballista on the gatehouse |
| Garrisons | You move your own soldiers in and out | Station soldiers where you rule or hold a fief, for half pay |
| Companions' own parties | Companions can lead a party or a caravan (*Bannerlord*) | Up to two companions lead parties, and any can lead a caravan |
| Independent start | You begin unattached and can fight for a lord under contract | Start in House Tide or independent. Contracts for hire with every house |
| Lords' characters | Lords differ in temper, and defeated lords can be kept as prisoners | Four tempers. Captured lords can be kept |
| Peace offers | Factions propose peace, sometimes with tribute | Hostile houses offer or demand crowns for 20 days of peace |
| Life on the map | Villagers and caravans travel, and lords raid villages | Villagers and traders travel and change prices. Lords burn villages |
| Captain's growth | Skills with perks, and separate head, hand and leg armor | 32 perks. Three kinds of piece for the head, hands and legs |
| Melee | Kicks, and shield bashes in *Bannerlord* | Both, for the captain and soldiers |
| Tournaments | Teams, horses and bets | Duels, teams of four and riders with lances, with bets |
| After a battle | A casualty report, and loot you choose | Both |
| Saves | Several saves for one campaign | Six copies by hand and two automatic ones for each campaign |
| Troop groups and formations | Assignable groups in *Warband*, splitting and merging in *Bannerlord* | Half of a division can be split off, twice at a time, and rejoined |
| Equipment contracts | *With Fire & Sword* sells equipment for hired soldiers | Garrisons order weapons from you. Equipment is still issued by division and rank, not by single recruit |
| Food | Many kinds, and variety lifts morale | Grain, fish, meat and cheese, with a morale bonus for variety |
| Weapon parts | Smithing combines researched parts (*Bannerlord*) | Three blades and three grips for each weapon. No research |
| Encyclopedia | Browsable, in *Bannerlord* | Seven chapters, opened from Help |

## Differences that remain

* **Succession is deferred by user choice.** Keep the current captain throughout each campaign. The company can fight on after a defeat in the field. Rescue and capture remain possible. Bannerlord has a different campaign lifecycle with heirs and inheritance. [TaleWorlds clan and party notes](https://www.taleworlds.com/en/News/486)
* **Deferred by the user:** art, animation, multiplayer and player builds. Firearms are replaced by magic.
* **Scale:** 15 settlements, nine lords and 50 soldiers a side. The reference games have many more.
* **Not compared again yet.** No new review has been made since these gaps were closed.

See [rules and tuning](Skirmish.md) for Briarwatch-specific numbers and [test coverage](Playtesting.md) for what has been verified. The numerical values are local design choices.

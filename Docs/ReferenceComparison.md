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

## Remaining gaps

* **Warband** supports additional selection patterns, assignable troop groups and disengaging between phases. Briarwatch has four role-based groups plus All. Leaving a campaign battle still counts as defeat. Food is still based on grain. [Manual, pp. 36 and 52–53](https://shared.steamstatic.com/store_item_assets/steam/apps/48700/manuals/PDX5505US_Warband_Manual_US.pdf?t=1728557946#page=52)
* **With Fire & Sword** provides a useful comparison for mercenary equipment and trade. Briarwatch supports a four-item kit and two spells for each division and rank, plus personal equipment for the captain and companions. Caravans still trade automatically. Further opportunities include equipment contracts for individual recruits and player-selected caravan destinations. [TaleWorlds feature overview](https://www.taleworlds.com/en/Games/FireAndSword)
* **Bannerlord** allows splitting and merging formations, a browsable campaign encyclopedia and weapon component research. Briarwatch has fixed divisions, a help guide, a price book and four complete weapon recipes. [Formations](https://www.taleworlds.com/en/News/174), [encyclopedia](https://www.taleworlds.com/en/Games/Bannerlord/Blog/72) and [crafting](https://www.taleworlds.com/en/News/465)
* **Succession is deferred by user choice.** Keep the current captain throughout each campaign. The company can fight on after a defeat in the field. Rescue and capture remain possible. Bannerlord has a different campaign lifecycle with heirs and inheritance. [TaleWorlds clan and party notes](https://www.taleworlds.com/en/News/486)

See [rules and tuning](Skirmish.md) for Briarwatch-specific numbers and [test coverage](Playtesting.md) for what has been verified. The numerical values are local design choices.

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

## Gaps closed on 24 December, after the second review

The user chose these from the list below, and asked for weapons from beyond the three games and for a spell to float.

| Gap | In Briarwatch now |
| --- | --- |
| Weapon types | 16 melee and 12 ranged weapons, eight of them magic. They include a spear used with a shield, a greatsword, a halberd, a throwing hatchet, a sling, a chakram and a wand |
| Horses and movement | Ride any horse without a rider, jump, crouch, first-person view |
| Float (own idea) | A spell that lets the captain fly for as long as the mana lasts |
| Battle orders | Turn troops to face a direction. Hand the command to a companion or sergeant and take it back |
| Fortified camp | Fight from behind stakes and wagons when attacked in the open, for one load of timber |
| Skills that grow with use | All eight, up to 10. Books that teach are still missing |

## Gaps closed on 24 December, after the third choice

The user chose these three from ten features Claude suggested, so that the game feels more like *Mount & Blade*.

| Gap | In Briarwatch now |
| --- | --- |
| Diplomacy | What each house thinks of you, gifts, trade pacts, alliances and calls to war. The council of lords votes on war, peace, pacts, laws and land. A ruler can overrule it, at a price |
| Depth of sieges | An old stretch of wall can be breached. Engines can be destroyed. Defenders throw stones. The last of a keep's garrison fights on in the great hall |
| Magic (own idea) | Ward, Lightning, Icewall, Blink and Summon, and Comet, a ritual for three to five casters that can be interrupted |

The user called the other seven "too rpg": creatures and undead, dungeons, enchanting and potions, a late-game undead threat, soldiers with names and traits, events on the road, and stealth.

## Gaps closed on 24 December, after the third review

Claude compared the game with the three references again after `aa86c48`, and the user chose all seven gaps. The reference column is general knowledge. Values are in [Skirmish.md](Skirmish.md).

| # | Gap | In the reference games | In Briarwatch before | Now |
| --- | --- | --- | --- | --- |
| A | Battlefield and pace | Armies start far apart. Scouting, ground and the approach matter, and a battle lasts minutes | A circle 58 m across, with front lines 16 m apart. Measured with an idle captain: 77 of 100 people are gone after 30 s | Fields 100 to 152 m across with hills and groves, and lines 36 to 88 m apart. Half of the people are gone after about 50 s |
| B | Size of armies | Hundreds on each side | 50 a side. Measured: 100 a side take 2.0 ms for a step of the rules in the open and 5.1 ms in a siege, so 60 steps a second are possible | 100 a side, and the rest follow |
| C | Allied armies | Several lords and their men fight in one battle | One lord joins, and only if the company leaves room below 50 | Every friendly lord nearby, with a second line for those who find no place |
| D | War on the map | Battles and sieges last. You can join a side or relieve a siege | Lords' fights and assaults are settled at once, one step a day. Nothing to join | Battles last 10 to 24 hours and sieges two days or more. Take a side, break a siege or join one |
| E | Leading an army | A marshal calls lords together and sets a target | Each lord must be found and asked in person. A house stops gathering its lords once the player is marshal | A marshal or ruler calls the lords, and sends them to attack or hold a place. Another marshal may call you |
| F | Your own vassals | Raise companions to lords, with land and an army | Only existing lords can join you | Companions can become lords with land, an army and a vote |
| G | Life in battle | War cries, cheering, banners carried in the ranks | Silent soldiers, and banners only as scenery | Shouts at a charge, cheering winners, and bearers whose banner keeps up courage |

## Gaps still open, second review on 24 December

Claude compared the three games with `a080716`. The right column was checked in the code, not in play. Numbers 2, 3, 4, 5, 7 and 17 have since been closed, and are listed above. The user turned down stealth (part of 1) and events on the road (11), and has not chosen among the rest. Linked statements come from search summaries of those pages; the rest is general knowledge.

| # | Gap | In the reference games | In Briarwatch now |
| --- | --- | --- | --- |
| 1 | Enemy towns and stealth | You need a disguise to enter, and guards can notice you. *Bannerlord* added [stealth](https://wccftech.com/mount-and-blade-ii-bannerlord-1-3-beta-update-stealth-diplomacy/) in 1.3 | Anyone who is not wanted walks into an enemy town openly. Camps and prisons are ordinary fights |
| 6 | Companions | Many to find. They judge your deeds and each other (*Warband*), and take [roles in the party](https://gamepur.com/guides/the-different-clan-roles-and-how-they-work-in-mount-and-blade-ii-bannerlord) (*Bannerlord*) | Four, each with a fixed benefit and no opinions |
| 8 | After a conquest | Spare, plunder or ruin the town. Unhappy towns revolt | No choice. Only lords can turn away from a ruler |
| 9 | Books | Books teach skills (*Warband*) | None. Skills grow with use |
| 10 | Courtship | Visits, poems, rivals and family consent | One question once favor reaches 40 and a favor has been done |
| 12 | Contract variety | Dozens, such as training villagers, spying and hunting fugitives | Eight kinds |
| 13 | Other powers | Mercenary companies, and in *Warband* claimants to a throne | Three houses, the player and raiders |
| 14 | Executions and feuds | Captured lords can be executed, which since 1.5 can start a blood feud | Ransom, release or keep |
| 15 | Town pastimes | Practice bouts for money, and tavern games (*Bannerlord*) | Tournaments only |
| 16 | Start options | Since 1.5, start as a trader, lord or ruler, with modifiers and a seed to share | Allegiance, background and difficulty |
| 18 | Record of a campaign | Kills, battles and days served | Weapon practice, and a report for the last battle only |

Two larger differences need a decision of their own: **boats and naval battles** (*Bannerlord: War Sails*), and a **larger world** with more lords, settlements and soldiers.

## Differences that remain

* **Succession is deferred by user choice.** Keep the current captain throughout each campaign. The company can fight on after a defeat in the field. Rescue and capture remain possible. Bannerlord has a different campaign lifecycle with heirs and inheritance. [TaleWorlds clan and party notes](https://www.taleworlds.com/en/News/486)
* **Deferred by the user:** art, animation, multiplayer and player builds. Firearms are replaced by magic.
* **Scale:** 15 settlements, nine lords (up to 13 with your own) and 100 people a side. The reference games have many more.

See [rules and tuning](Skirmish.md) for Briarwatch-specific numbers and [test coverage](Playtesting.md) for what has been verified. The numerical values are local design choices.

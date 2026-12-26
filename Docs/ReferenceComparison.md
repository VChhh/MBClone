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
| Skills that grow with use | All eight, up to 10 |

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

## Gaps closed on 24 December, after the fourth review

Claude compared the game with the three references again at `6aaec45`, and the user chose all ten gaps. The reference column is general knowledge unless it has a link. Values are in [Skirmish.md](Skirmish.md).

| # | Gap | In the reference games | In Briarwatch before | Now |
| --- | --- | --- | --- | --- |
| A | Cavalry | Riders charge through, turn and charge again | Riders galloped in and stopped. Measured in four battles of 50 a side: after first contact they spent 84 to 93% of the time below 2 m/s | They ride through, turn and come back. The same measurement gives 10 to 17% |
| B | Formations and shields | Soldiers raise shields under arrows. Enemy commanders use shield walls and other formations | Only the player's shieldwall raised shields against arrows. The enemy used lines and squares | Everyone near the target raises a shield. Commanders and sergeants choose a shieldwall, square or wedge |
| C | Horse archers and skirmishers | Fast riders who shoot and keep away | None | Riders with bows or javelins circle the enemy. House Thorn, raiders and your own riders can have them |
| D | Captains of divisions | A companion leads a formation and improves it (*Bannerlord*) | Companions fought beside the captain | A companion leads, trains and rallies a division, and can command it alone |
| E | Recruits from the land | Volunteers belong to the culture of their village | Every volunteer joined the troop tree of your own house | Soldiers keep the people, arms and strengths of their home, and a division shows the rank names of its largest group |
| F | After a conquest | Spare, plunder or ruin a town. Unhappy towns revolt | No choice, and no loyalty | All three choices, loyalty, revolts, and bread or punishment |
| G | Mercenary companies and claimants | Companies that lords or the player hire, and claimants to a throne (*Warband*) | Single mercenaries in taverns | Three companies and three claimants, with an ending for each |
| H | Companions | Many to find, with opinions and roles in the party | Four, each with a fixed benefit | Twelve, with opinions, friends, rivals and four offices |
| I | Smaller things | Many kinds of contract, practice bouts, books, a record of the campaign | Eight kinds of contract, and tournaments only | Twelve kinds, practice bouts, eight books and a record |
| J | Larger world | *Warband* has [twenty vassals for each faction](https://mountandblade.fandom.com/wiki/Calradia) | Nine lords and 15 settlements | 18 lords and 24 settlements on a map with almost twice the area |

Since 1.5, *Bannerlord* also has [battle sites](https://www.gamespress.com/MOUNT-BLADE-II-BANNERLORD-AND-WAR-SAILS-EXPAND-CAMPAIGN-CHOICE-IN-MAJO) to search on the map. They are not in the list because they resemble the events on the road that the user turned down.

**Drawing speed**, measured on the development computer at 1920 x 1080 with 100 a side: about 6 ms for a picture and 4 to 5 ms for a step of the rules. The limit of 100 a side leaves some room.

## Gaps closed on 25 December, after the fifth review

Claude compared the game with the three references again at `ee110f1`, and the user chose all ten gaps. The reference column is general knowledge unless it has a link, and linked statements come from search summaries of those pages. Values are in [Skirmish.md](Skirmish.md).

| # | Gap | In the reference games | In Briarwatch before | Now |
| --- | --- | --- | --- | --- |
| A | Time of day and seasons | A battle has the light of the hour on the map. *Bannerlord* has seasons, and snow slows armies | The light followed the day number. *Measured:* an attack at 22:00 on day 1 was fought at dawn. No seasons | Battles have the light of the hour, and you can wait for night or morning. Four seasons change weather, roads, prices, harvests and the look of the land |
| B | Morale of the company | It settles at a level set by leadership, size of the company, food and recent battles, and a report explains it (*Warband*) | It rose on every day with food until it was 100 | It moves toward a level with reasons, and a page lists them |
| C | Prisoners | Any soldier with a blunt weapon can take prisoners. They have a rank and a price, slow you down and can escape. Captives of a beaten enemy can join you | Only the captain's own blows took prisoners, each worth 15 crowns | All of that |
| D | The end of a house | A faction without land is destroyed, and its lords leave or join others | A house could not be destroyed. *Measured:* it held 4 to 9 settlements again after 150 days | A house without land for 15 days ends, and its lords scatter |
| E | Honor and right to rule | Deeds give honor, and a new king needs a [right to rule](https://www.alteredgamer.com/mount-and-blade-warband/69500-warband-rise-to-the-throne-guide-part-2). Companions can spread the word (*Warband*) | Renown, crowns and favor only | Both, and companions who speak for you |
| F | Taking a town by other means | [Explosives, poison and bribery](https://www.gamebanshee.com/k3r93) in *With Fire & Sword*, depending on skill | Storm, wait, or demand surrender | A bribed guard, a poisoned well or a tunnel under the wall, chosen in the siege camp. No firearms and no stealth mission |
| G | Lords among themselves | Lords have friends and rivals, quarrel over land, and ask you to take a side (*Warband*) | Lords only had an opinion of the player | All of that. A lord may even leave the house after a quarrel |
| H | Laws | Dozens of policies that add up (*Bannerlord*) | Three laws, one at a time | Nine laws, any number at once, each with a price |
| I | Peace with terms | Daily tribute, and land or prisoners as part of a deal (*Bannerlord*) | One payment in crowns for 20 days of peace | A sum, a daily tribute, a settlement and captured lords, proposed by either side |
| J | Smaller things | Force supplies or volunteers from a village. Send a messenger to a lord. Spare horses speed up soldiers on foot. A report on income and costs | Only raiding, which also burns the village. Lords had to be found in person. Income and wages were each one number | All four |

## Ideas from similar games

The player selected all eight ideas below. The original notes describe the gaps before implementation. The implementation record and measurements follow the notes.

On 25 December the user asked for good features of similar games, beyond the three references. Claude searched the web and checked in the code at `a3c7fe7` that each one is missing. Claude read the pages marked with a star. The other links could not be opened, so those statements come from search summaries. Left out: what the user called too much like an RPG, art, multiplayer, firearms, and gaps the user has already passed over.

The user then set a rule: every idea must fit a battle like those in *Mount & Blade*, where you fight in person and soldiers mix in a melee. The list was changed to match. The user then asked for a prompt so that Codex builds all eight.

| # | Idea | In the other game | Before these changes | Original proposal | Size |
| --- | --- | --- | --- | --- | --- |
| A | Cavalry charge from behind | Units lose courage when charged from the side or behind ([*Medieval: Total War*](https://forums.totalwar.org/wiki/index.php/MTW_Morale)) | A charge knocks down and hurts whoever it hits. The rest of the division does not react | Several riders at speed who hit the side or back of a division that is already fighting shake that division once. Single blows from behind never count, because they happen by chance in any melee | Medium |
| B | Laying an ambush | An army hides in the woods and attacks whoever marches past ([*Total War*](https://totalwar.fandom.com/wiki/Ambush)) | Raiders ambush you, but you cannot ambush anybody | A normal battle with another start: the enemy is strung out on the road and you begin beside it | Medium |
| C | Fighting on inside a town | Street fights with barricades ([*Total War: Warhammer III*](https://www.totalwar.com/?p=15524)) | One courtyard decides it. Only keeps have a last fight, in the hall | Once the wall falls, the defenders drop back to a barricaded street for a last fight. No towers to build and no points to collect | Large |
| D | Stakes before a battle | Stakes, barricades and spike traps ([*Total War: Rome II*](https://r2enc.totalwar.com/en/manual/single-player/0077_enc_page_battle_play_phase_deployment)\*) | Only a ready-made camp of wagons and stakes, for one timber | If you wait for the enemy, place a few rows of stakes in front of your archers to stop riders | Small |
| G | Calling up militia | Villages you freed send men, more when they prosper ([*Bellwright*](https://www.pcgamesn.com/bellwright/new-update-steam)\*) | Your land gives crowns, recruits and garrisons, but no men for a short campaign | Weak extra soldiers in your line for a few days. Otherwise only on the map | Small |
| H | Sowing discord | Spies bribe knights, start revolts and set neighbors against each other ([*Knights of Honor II*](https://store.steampowered.com/app/736820/Knights_of_Honor_II__Sovereign/)\*) | Lords have rivals and quarrel, but you cannot stir it up in another house | Only on the map. Battles stay as they are | Small |
| I | Challenging the enemy leader | Generals duel, and the loser's army loses courage ([*Total War: Three Kingdoms*](https://www.gamepressure.com/total-war-three-kingdoms/duels/z2c47d)\*) | Duels only in tournaments, practice and custom battles | Before the battle, not during it, since nobody gets a fair duel in a melee. Both leaders ride out between the lines, and the loser's side starts with less courage | Medium |
| J | Ambitions of the company | You choose the next goal yourself, for renown and morale, and giving up costs morale ([*Battle Brothers*](https://www.moddb.com/news/dev-blog-89-ambitions)) | Stories of the houses, errands and a guide for beginners | Only on the map. Battles stay as they are | Small |

Claude suggests this order: B, C, A, then the smaller ones.

**Dropped because they do not fit:** less courage for each blow from behind, soldiers who tire, commanding from a camera above the battle, supply lines, and building a stronghold of your own.

## Gaps still open

What is left of the second review, made at `a080716`. The user has seen these and has not chosen them. Everything else in that review has been closed or turned down. Linked statements come from search summaries of those pages; the rest is general knowledge.

| # | Gap | In the reference games | In Briarwatch now |
| --- | --- | --- | --- |
| 1 | Enemy towns | You need a disguise to enter, and guards can notice you | Anyone who is not wanted walks into an enemy town openly. The user turned down stealth |
| 10 | Courtship | Visits, poems, rivals and family consent | One question once favor reaches 40 and a favor has been done |
| 14 | Executions and feuds | Captured lords can be executed, which since 1.5 can start a blood feud | Ransom, release or keep |
| 15 | Tavern games | Board games (*Bannerlord*) | None |
| 16 | Start options | Since 1.5, start as a trader, lord or ruler, with modifiers and a seed to share | Allegiance, background and difficulty |

One larger difference needs a decision of its own: **boats and naval battles** (*Bannerlord: War Sails*).

## Differences that remain

* **Succession is deferred by user choice.** Keep the current captain throughout each campaign. The company can fight on after a defeat in the field. Rescue and capture remain possible. Bannerlord has a different campaign lifecycle with heirs and inheritance. [TaleWorlds clan and party notes](https://www.taleworlds.com/en/News/486)
* **Deferred by the user:** art, animation, multiplayer and player builds. Firearms are replaced by magic.
* **Scale:** 24 settlements, 18 lords (and your own vassals) and 100 people a side. The reference games have more.

See [rules and tuning](Skirmish.md) for Briarwatch-specific numbers and [test coverage](Playtesting.md) for what has been verified. The numerical values are local design choices.

### Implementation record

- B. Lie in wait in woodland or hills. Scouting and visibility affect discovery. A surprise attack begins beside a marching column and requires the captain in person.
- C. Town defenders can fall back to a barricaded street, including on the player's side. A surviving company fights for the street even after the captain falls. Keeps still use their hall. See the matched SiegeProbe comparisons in [Playtesting.md](Playtesting.md).
- A. A coordinated mounted charge against an occupied flank can shake nearby members of that division. The notice names the shaken division. Ordinary blows have no directional morale effect.
- D. Set stakes lets a defending captain move three rows independently. Each side must avoid them. The fortified wagon camp retains its own cover rule.
- I. A lord and captain may fight on foot before the armies meet. The result changes health and courage. The original battle and its rewards still follow.
- G. Settlements can send their own recruits for a short campaign. Calling them interrupts local earnings and risks loyalty during the harvest and after heavy casualties.
- H. Choose a rival pair, conquered settlement or foreign truce in Council. Payment, delay, risk of discovery and cooling-off time apply. Local political rules determine the consequences.
- J. The Company page offers ambitions based on current opportunities. Progress begins on selection and completed goals retire. The house stories remain separate.

In the first tests, Codex compared 48 town pairs and 48 cavalry pairs in the Editor. The street increased player victories from 25 to 32 across the town sample. The charge changed no battle outcomes and one allied loss across the cavalry sample. The idle captain is healed in these comparisons.

Follow-up tests used a captain with normal health and scripted controls. All four historical timeouts ended within four seconds of turning off artificial healing. The tuned street rule changed six of 48 winners and raised player wins from 30 to 34. The cavalry rule triggered in one of 24 ordinary deployments and 16 of 24 rear approaches, with no winners changed. See [Playtesting.md](Playtesting.md) for the town results, the gate fix and the distinction between scripted and human play.

## Seven selected field and siege features, 25 December 2026

This selection uses a fresh set of letters. The captain commands and fights from the field in each case.

| Selection | What the player can now do |
| --- | --- |
| A | Use actual kit to form a Vanguard and Reserve before deployment. |
| B | Pick an enemy formation for one mounted pass, then commit the riders again after they reform. |
| C | Prepare and release one ranged volley, including power-qualified magic. |
| F | Ride out before the assault and destroy siege works with lasting effects on that fight. |
| G | Push ladders from the rampart and raise them from below. |
| H | Choose the approach to put high ground, cover or a crossing near a line. |
| J | Fight over a road trader's finite cargo and preserve or capture it for the campaign economy. |

These additions use the existing detachment limit, campaign traders and siege phases. See [rules and controls](Skirmish.md#field-commands-and-encounters).

## Thirteen selected additions, 25 December 2026

The [second selection](Agents/Thirteen.md) uses a separate letter list from the seven above. See the [mechanical rules](Skirmish.md#service-battles-and-sieges).

| Selection | Briarwatch implementation |
| --- | --- |
| A and M | Individual service histories and battlefield recognition. Promote up to four distinguished soldiers to persistent field companions. |
| B, C and E | Recover fallen standards, favor weapons actually carried, and cover a fighting withdrawal. |
| G and H | Walk the walls and stairs, clear wall archers and give each division an assault assignment. |
| I and J | Fall back through the inner gate of a large town. Nearby allied lords can strike the besiegers from behind. |
| K and L | Fight a day's patrol in a lord's ranks. Former opponents remember defeat, captivity, public humiliation and mercy. |
| N | Soldiers who desert can return as opponents with the ranks and equipment they left with. |
| O | Best finishes across towns determine qualification for a seasonal championship. |

The rivalry system leaves the existing ransom, release and prison choices intact. Family succession, executions, general map reinforcements and a separate pursuit phase remain outside this selection.

## Twelve command and campaign additions, 26 December 2026

This selection expands single-player command, service and battlefield consequences. It uses the existing Briarwatch troops, houses and magic. The letters below belong to the [new selection](Agents/Twelve.md).

| Selection | What to try |
| --- | --- |
| A, B, J | Walk the deployment and position divisions. Brace formed spears against a charge. Assign the defense at a gate, ladders, towers and in reserve. |
| C, I, K | Select named elite guards, follow the fortunes of veteran soldiers and see companions form friendships and rivalries in shared battles. |
| D, L | Call one nearby allied army into an open battle. Read an enemy lord's tactical opening and adapt as the fight develops. |
| E | Serve one lord across five engagements, earn wages, survive victories, earn command and bring home a sword. |
| F, G | Trade real captives for soldiers or companions. Choose between demanding surrender, allowing safe passage or paying for evacuation. |
| H | Choose from equipment and unclaimed live mounts on the field after victory. |

The request for aid uses one eligible nearby host. Other armies still resolve their map encounters independently. Extended service covers the lord's patrols and nearby bands. The captain keeps the same identity throughout.

---
type: decision
updated: 2026-12-25
by: codex, claude
---

# The goal is a single-player, Mount & Blade-style game with magic instead of firearms

Source: the user's messages to Codex on 2026-12-23, read from its session history.

**What the user decided**

- Implement all the gaps Codex listed against *Warband*. Once tests pass, keep comparing with *Warband*, *With Fire & Sword* and *Bannerlord*, and implement what is missing.
- Agents make minor decisions themselves, ask the user about major ones, and pause at hard blocks.
- Single-player only for now.
- Magic only, no firearms. Ranged magic can borrow from how firearms work in *With Fire & Sword*.
- Placeholder art is fine. Update the docs and test along the way.

On 2026-12-23 the user deferred player builds and art. On 2026-12-24 they reconfirmed no builds and chose to keep the same captain throughout each campaign for now. Preserve the existing defeat, capture and rescue rules. Leave succession, aging and permanent player death out.

On 2026-12-24 the user requested branching promotions, four carried items and two equipped spells per character and troop. Weapons, shields and ammunition take carried slots. Armor and horses are separate. Everyone can learn magic, subject to each spell's minimum magic power. The numerical thresholds and initial casting preferences are tuning choices.

On 2026-12-24 the user asked for all the gaps in [ReferenceComparison.md](../../ReferenceComparison.md) to be closed, and decided how a campaign starts: character creation offers House Tide or an independent captain. A Tide start plays as before. An independent captain takes paid contracts from any house, and the Tide story opens if they swear to Tide.

On 2026-12-24 the user asked for more weapon types and said they need not be limited to *Mount & Blade*: other medieval and magic weapons are welcome. They also asked for a spell that lets the captain float anywhere while it constantly uses mana, so that it cannot be permanent. Keep the drain.

On 2026-12-24 Claude suggested ten features. The user chose more spells, deeper sieges and diplomacy, and said the others are "too rpg": the game should feel more like *Mount & Blade*. Turned down: creatures and undead, dungeons to explore, enchanting and potions, a late-game undead threat, soldiers with names and traits, story events on the road, and stealth. Do not suggest them again. Prefer systems about armies, sieges and houses, and make new magic a tool for the battlefield.

On 2026-12-24 the user chose all ten gaps of the fourth review: cavalry, shields and formations, horse archers, captains of divisions, recruits by people, conquest and loyalty, mercenaries and claimants, more companions, smaller things, and a larger world. Systems of this kind are what they want. They have seen the few gaps that are left and did not pick them.

On 2026-12-25 the user chose all ten gaps of the fifth review (time and seasons, morale, prisoners, the end of a house, honor, siege schemes, lords among themselves, laws, peace terms, smaller things). They then asked for good features from other similar games, beyond the three references.

On 2026-12-25 the user set a rule for those suggestions: all of them must fit a battle like those in *Mount & Blade*. Soldiers mix in a melee and are often hit from behind by chance, so do not suggest rules made for the closed units of strategy games, such as less courage for each blow from behind. Before suggesting a feature from another game, say how it would play in a third-person battle with loose divisions.

The user then gave Codex eight ideas that fit: ambushes, a last fight in a town's street, a shock from cavalry charges into the side or back of a division, stakes, militia, sowing discord, challenges before a battle, and ambitions of the company. Dropped: less courage for each blow from behind, soldiers who tire, commanding from above, supply lines, and a stronghold of one's own.

**Codex's order of work**

1. Directional combat, armor, mounts and a duel.
2. Battle setup, terrain, commands, AI, magic and objectives.
3. Campaign: world, party, economy, diplomacy and sieges.
4. Test, compare with the three games again, and repeat.

Codex also chose to use only original names, places, art and data, and to keep quick battles separate from campaign saves.

Codex implemented these eight choices on 2026-12-25. [Eight additions](eight-additions.md) links the rules, tests and save fields. A single rear hit never triggers the new morale effect. The company still fights under the same captain.

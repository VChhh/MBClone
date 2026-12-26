---
type: gotcha
updated: 2026-12-25
by: codex
---

# Wounded soldiers keep their company slots

[`Marches.troops`](../../../Assets/Skirmish/Recovery.cs) contains fit regulars only. Use it to build a deployment or grant training. `ReadyCount` includes the captain. Use `Size` for hiring limits, pay and supplies. A wounded soldier already occupies a company slot and comes back at the same rank without being hired.

On a rescue mission or camp raid, call the same detachment selector for losses as for deployment. The best soldiers went on the mission. Removing the lowest ranks from the whole company can kill recruits who stayed home. A lord's troops and settlement defenders also need their share of casualties before applying surgery.

The campaign keeps the current captain throughout, per the user's 24 December decision. Battle incapacitation and the rescue or capture outcome remain separate from regular troop recovery.

[Service records](../../../Assets/Skirmish/ServiceRoll.cs) travel with regular soldiers. Swearing one in consumes the regular but keeps the company slot occupied. Changes to aggregate rosters must preserve the person's rank, post and return date. On a live loss, mark the actual casualty before resolving the roster. On a simulated loss keep using the recruits-first fallback. Moving a deserter into a band requires removing the corresponding record and its roster slot exactly once. A newly spawned band needs to survive the settlement's daily lord sweep on the same tick.

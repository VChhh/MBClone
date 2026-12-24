---
type: gotcha
updated: 2026-12-24
by: codex
---

# Wounded soldiers keep their company slots

[`Marches.troops`](../../../Assets/Skirmish/Recovery.cs) contains fit regulars only. Use it to build a deployment or grant training. `ReadyCount` includes the captain. Use `Size` for hiring limits, pay and supplies. A wounded soldier already occupies a company slot and comes back at the same rank without being hired.

On a rescue mission or camp raid, call the same detachment selector for losses as for deployment. The best soldiers went on the mission. Removing the lowest ranks from the whole company can kill recruits who stayed home. A lord's troops and settlement defenders also need their share of casualties before applying surgery.

The campaign keeps the current captain throughout, per the user's 24 December decision. Battle incapacitation and the rescue or capture outcome remain separate from regular troop recovery.

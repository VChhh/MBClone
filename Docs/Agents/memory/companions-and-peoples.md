---
type: gotcha
updated: 2026-12-24
by: claude
---

# Companions and soldiers have an origin and a post, so change both through their methods

- `Has(i)` says whether a companion is in the company, and `Fit(i)` whether they can work today. The first four still use their own save fields (`healer`, `scout`, `warden`, `sage`), the others the bits of `joined`. Add or remove one only with `Enroll`, which also clears their office and division.
- A division stores who leads it (`CompanySetup.leader`, companion plus one) and how it is trained (`captain`). Saves from before named leaders have only the second. `Befriended` picks a leader for them.
- `roots` counts how many soldiers of each kind belong to each people, the wounded and posted ones included. Whatever changes the number of soldiers may ignore it: `Blend(people)` repairs the counts afterwards. Call it with the right people directly after hiring, or newcomers count as people of the player's own house.
- In battle `Fighter.Folk` is the people of a soldier. It decides arms, names and courage. `Fighter.Team` and `Plan.allied` decide the side and the color. Do not mix them up: a Thorn soldier can fight for Tide against Thorn.
- A mood changes through `Feel(Act, weight)`, so that a new kind of deed only has to say what it is. Companions who are away, or govern a town, never leave.

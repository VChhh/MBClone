# Memory index

One line per entry. How to add one: [../README.md](../README.md).

- [Product direction](product-direction.md): single-player magic, one captain, branching promotions, four carried items, two spells gated by magic power, deferred art and builds; it should feel like Mount & Blade, not an RPG
- [Build side effects](build-side-effects.md): a Windows build rewrites five settings files; build from a copy, or restore them
- [SampleScene renamed](sample-scene-renamed.md): the git "deletion" is a rename to TerrainShowcase; commit both sides together
- [Terrain start order](terrain-start-order.md): Skirmish needs TerrainLoader to run first
- [Shared hit bounds](shared-hit-bounds.md): projectiles use hand-built bounds; keep them in step with fighter size
- [Obstacle navigation](obstacle-navigation.md): use the walls list and `Bake` for obstacles. The street and hall share `InLastStand` but only the hall has a ceiling
- [Siege balance](siege-balance.md) covers historical healing, timeouts, comparable armies, engine raids and ladder interactions.
- [Battle pace](battle-pace.md): why even battles were lost on large fields, and what slow fights break
- [War on the map](war-on-the-map.md): how lasting battles and sieges are stored, and what to check when lords move
- [Holding soldiers](holding-soldiers.md): why Hold and the fortified camp first made battles worse, and the rules that fixed it
- [Battle film](battle-film.md): how to record a video of a campaign battle, and why it can fail after a balance change
- [Campaign allegiance](campaign-allegiance.md): the player may leave Tide; use `Marches.side` and `Change`, and give new save fields defaults
- [Open map](open-map.md) covers open country, old settlements, road terrain, approach and trader manifests.
- [Companions and peoples](companions-and-peoples.md): how companions, divisions and the origin of soldiers are stored, and which methods keep them right
- [Interface text](interface-text.md): every new phrase needs a line in `Resources/Languages/zh.txt`, or tests fail
- [Parallel test runs](parallel-test-runs.md): project copies share PlayerPrefs, and Windows may delete parts of copies kept in Temp
- [Campaign state in tests](test-campaign-state.md): changing the day or other fields by hand can make a save unreadable; extend the page tour for new pages
- [Campaign readiness](readiness.md) covers company size, service records, actual casualties, field companions, captivity and same-day recruitment and desertion.
- [Eight additions](eight-additions.md) covers meeting state, street reserves, scripted steering, matched charges and campaign save repair.

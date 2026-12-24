---
type: gotcha
updated: 2026-12-24
by: claude
---

# New interface text needs a line in every language file, or the tests fail

Write English in the code as usual. Then add it to `Assets/Skirmish/Resources/Languages/zh.txt`. The format is under *Languages* in [Skirmish.md](../../Skirmish.md). The failing test lists the missing phrases in the form the file expects.

- The tests only see phrases that appear while they run. On 2026-12-24 a scan of the code found about 20 messages they had never reached, among them "The campaign could not be saved." Check rare messages by hand.
- `Words.Missing` is emptied whenever the scene reloads. A test must collect it before each reload; the screen test once checked only its last screen.
- Chinese has no spaces, so Unity shrinks long lines instead of wrapping them. `Caption.Fold` breaks them to fit a box.
- Create labels with `Caption`, not `Text`, or they are never translated.
- Text is split at two or more spaces, at `  /  ` and at line breaks. Each piece is looked up separately, so keep a sentence together with single spaces.
- Names match whole words with the same capitals. An English word that is also a name, such as "Iron", becomes `@` in the key.
- A word with two meanings needs two English words. "Release" was already the translation for letting go of a key, and "Kind" for a lord's temper, so the prisoner button says "Set free" and the encyclopedia "Type". No test can notice this; look at the screenshots of `NewPagePreviews`.
- Claude wrote the Chinese text. No fluent reader has checked it.

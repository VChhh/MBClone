---
type: gotcha
updated: 2026-12-24
by: claude
---

# A test that changes campaign fields by hand can create a save the game refuses to read

`Chronicle.Read` rejects a campaign whose parts contradict each other. Then `game.World` is null after a reload, and the test fails somewhere else.

- Moving `day` by hand breaks wounded soldiers (`returns` must be after today) and dated prices (never after today). Use `Rest()`, or clear `wounded` first and only move forward.
- `BattleTests.Tour` in `PageTests.cs` saves and reads the campaign after every page and names the step that broke it. Extend it when you add a page.
- `Page` buttons are found by the start of their name, in no fixed order. `Press` prefers an exact match, so give it the full name when another button starts the same way.
- The war runs on after a test's own event. A lord who was just released may be captured again a few days later, so wait for a state instead of checking it on a fixed day.

---
type: gotcha
updated: 2026-12-24
by: claude
---

# Copies of the project share PlayerPrefs, so tests must use their own settings profile

Unity stores PlayerPrefs by company and product name, not by folder. Two test runs at once, in this folder and a copy, once read each other's key bindings, and a preview showed swapped keys.

`BattleTests.IsolateSaves` now gives each process its own `Options.Profile` and `Chronicle.Folder`. Read and write settings through `Options`, never through a fixed PlayerPrefs key. New test classes that touch settings or saves need the same setup.

With two copies, the suite can be split between them with `-testFilter` to halve the wait. A negative filter that matches the class name, such as `(?!SomeTest)`, still runs the whole class; write `BattleTests\.(?!SomeTest)`.

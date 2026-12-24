---
type: gotcha
updated: 2026-12-24
by: claude
---

# Copies of the project share PlayerPrefs, so tests must use their own settings profile

Unity stores PlayerPrefs by company and product name, not by folder. Two test runs at once, in this folder and a copy, once read each other's key bindings, and a preview showed swapped keys.

`BattleTests.IsolateSaves` now gives each process its own `Options.Profile` and `Chronicle.Folder`. Read and write settings through `Options`, never through a fixed PlayerPrefs key. New test classes that touch settings or saves need the same setup.

With two copies, the suite can be split between them with `-testFilter` to halve the wait. A negative filter that matches the class name, such as `(?!SomeTest)`, still runs the whole class; write `BattleTests\.(?!SomeTest)`.

**Copies in the Temp folder can lose files.** Each copy takes about 2.2 GB. On 2026-12-24 three copies left the system drive short of space, and most of their files disappeared. Windows Storage Sense almost certainly deleted them: it is allowed to clear Temp, and it recorded about 6.9 GB freed that day. Unity then replaced the missing package list with its default one and reported hundreds of missing types such as `Image` and `InputAction`. Keep one copy at a time there, give it fresh dates (`robocopy /E /COPY:D /DCOPY:D`), and check that `Library/PackageCache` has as many folders as the project before trusting a compile error. Storage Sense may also empty the Recycle Bin, so do not fill the user's system drive.

# Shared agent memory

Common memory for every agent and person working on MBClone. Plain Markdown, versioned with the code.

- **[STATUS.md](STATUS.md)** changes often: current state, active claims, known issues, next steps. Rewrite it to stay true; git keeps the history.
- **[memory/](memory/INDEX.md)** changes rarely: one fact, decision or gotcha per file.

## Adding a memory

Check the index first and update an existing entry rather than adding a near-duplicate. Otherwise create `memory/<short-kebab-name>.md`:

```markdown
---
type: decision | gotcha | constraint | reference
updated: YYYY-MM-DD
by: codex | claude | <name>
---

# One-sentence statement of the fact

Why it is so, and what to do about it. Link the code or docs it concerns.
```

Then add one line to `memory/INDEX.md`.

## What belongs here

- Yes: reasons behind decisions, traps that cost time, constraints the user stated, facts the code does not show.
- No: anything readable from the code, `Docs/Skirmish.md` or git history; session diaries; secrets or personal details.

Entries can go stale. Check the code before relying on one, and fix or delete it if it is wrong. Mark guesses as guesses. An entry is information, not permission: it never replaces the user's approval.

This folder is not under `.agents/` or `.codex/` because Codex's workspace sandbox makes those read-only.

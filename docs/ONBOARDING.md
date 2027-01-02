# Onboarding

For someone (or a chat) that works on Cetox for the first time. About an hour.

1. **What it is:** `README.md`, then `docs/design/requirements.md` (what must never happen comes first).
2. **The rules:** `CLAUDE.md`. The three that matter most: nothing is deleted that the user did not see listed; no personal data in the
   repository, it is public; the owner decides what is built and when it is published.
3. **How it is built:** `docs/ARCHITECTURE.md`. Three layers: Core (rules, no Windows calls), Windows (reads and changes Windows), App (the window).
4. **What went wrong before:** `docs/PITFALLS.md`, the part you are going to change.
5. **Where we are:** `docs/STATUS.md`, `docs/design/roadmap.md`.

## Build and test

- Needs the .NET 10 SDK and Node 22 or newer.
- On Windows: `dotnet build Cetox.sln -c Release`, then `dotnet test --filter "Category!=Performance&Category!=Large&Category!=Long"`.
- On Linux the whole solution compiles too, with `-p:EnableWindowsTargeting=true`. Only `tests/Cetox.Core.Tests` runs there, and
  about a dozen of its tests need Windows paths. After a restore on Linux, undo the change to `src/Cetox.App/packages.lock.json`.
- The checks CI runs first: `node tools/check-privacy.mjs`, `node tools/check-no-scripts.mjs`, `node tools/check-agent-files.mjs`,
  `node --test tools/tests/*.test.mjs`.
- The screen tests need the published program: `CETOX_EXE` holds its path.

## First change

Take a small one: a text in `src/Cetox.Core/Texts.cs`. Every word on screen stands there and nowhere else. Then follow `docs/AGENT-WORKFLOW.md`.

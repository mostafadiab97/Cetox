# Cetox PC

An honest Windows PC health tool: it finds what makes a PC heavy or broken, explains it in plain words, and fixes
only what you approve, after you have seen the list.

| Question | Answer |
| --- | --- |
| What does it look at? | Free space and what fills a drive; temporary files and caches; duplicates, big old files and leftovers of removed programs; startup apps (Store apps and scheduled tasks too) and running programs; Windows' own status (updates, security, disks, battery, recorded problems) |
| What can it change? | Remove the files you ticked; turn startup apps off and on; ask an app to close; switch two Windows settings (animations, tips). For the rest it opens Windows' own page |
| How do I undo it? | Files kept in the holding area (on a second drive) or the Recycle Bin can be put back; startup apps and the two settings have **Undo**. **"Delete for good" cannot be undone**, and neither can removing Windows' own files or old drivers |
| What does it never do? | It sends nothing about you or your PC, cleans no registry, updates no drivers, and removes nothing you have not seen in a list and approved |
| When does Windows ask for administrator rights? | Only for Windows' own files, leftovers in Program Files, old drivers, and startup apps of all users. Everything else works without |
| Which Windows? | Windows 11, and Windows 10 from version 1809, 64-bit |

- **Download:** the newest version is on the [Releases page](../../releases/latest): `Cetox-win-Setup.exe` installs it for you
  alone, `Cetox-win-Portable.zip` runs from a folder without installing.
- **What Windows will show:** Cetox is not signed (a signing certificate costs money every year), so Windows does not
  know who made it. SmartScreen shows "Windows protected your PC": **More info** → **Run anyway**. Where Smart App
  Control is on, or a company allows only approved programs, Windows blocks Cetox and there is no such button; please
  do not switch that protection off for Cetox. Download it only from the Releases page.
- **What it does and what it never does:** the project website (linked in the About box of this page) and
  `docs/SECURITY.md`.

## For developers

Working name (pun: a detox for the C drive).

- **Status:** `docs/STATUS.md` (current version and next step).
- **Plan:** `docs/design/roadmap.md` — every scan and report feature first, every action afterwards.
- **Why and what:** `docs/design/analysis.md` (study of 200 tools), `docs/design/requirements.md`.
- **For whoever continues:** `CLAUDE.md`, then `docs/README.md`.

Source available under the PolyForm Shield License 1.0.0 (`LICENSE.md`): you may read, use, change and share the
code, but not to build a product that competes with Cetox. Cetox is not open source. The libraries it uses keep their
own (permissive) licences.

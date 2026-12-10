# Idea for later: an animated coconut (Brand & Marketing, 2026-12-10)

**Not planned yet.** The owner sent the logo as separate parts "for when we decide to create an animation": the
straw and umbrella move a little inside the coconut, with a sound of glasses clinking. This note keeps the idea and
the parts together, so the work can start quickly once he decides. The 0.4.0 look is built with "no motion"
(that refers to the background), so an animation needs its own decision.

## The parts (ready in `../assets/parts/`)

| Part | Glow style (dark backgrounds) | Blue style (light backgrounds) |
| --- | --- | --- |
| Coconut without straw and umbrella | `coconut-glow.png` | `coconut-blue.png` |
| Straw | `straw-glow.png` | `straw-blue.png` |
| Umbrella | `umbrella-glow.png` | `umbrella-blue.png` |

Transparent PNGs at the owner's full size. Each piece carries only its own glow. `layout.json` gives each piece's
place in the owner's original picture (`../assets/source/owner-coconut-parts.png`).
A quick test: with the straw and umbrella drawn *behind* the coconut, they seem to come out of the opening,
because the rim is see-through glass. So a simple three-layer animation works without redrawing anything.

## Update: layered pieces (2026-12-10)

The owner then sent the coconut in two halves: a back half with the full rim, and a front half with the back of the
rim cut away. Built in the order back half → straw and umbrella → front half, the straw and umbrella really sit
inside the opening, and their lower ends hide behind the near rim. Files: `../assets/parts-layered/`, with exact
positions in `assembly-*.json`.
- The front half was drawn about 8–9 % smaller than the back half. I enlarged it to fit (on the lower body the two
  then differ by about 2 % in colour) and softened its cut edge over 7 px, so the steps at the opening's sides
  hardly show. At full zoom a faint trace is left; at the sizes the app uses it isn't visible.
- The lower ends of the straw and umbrella are placed inside the measured opening, so an animation can tilt them a
  few degrees around that point and they stay in the hole.

## Points to settle when the time comes

- **Where it plays:** for example once when the About page opens, on the first start, or when a scan finishes.
  For a calm tool, once and short (under about one second) fits best. A loop on screen all the time would not.
- **Motion setting:** Windows has a setting to turn off animations ("Animation effects"). The coconut should stay
  still when it's off (accessibility).
- **Sound:** Windows apps rarely make sounds, and a sound at the wrong moment can startle or annoy. Options: off by
  default with a switch; only on a moment the user started (for example clicking the coconut); or no sound. The
  sound file needs a licence that allows use (for example CC0) or must be recorded ourselves.
- **Size:** the parts are about 200–440 px, enough for the About banner (190 px). The app icon itself can't move
  (Windows icons are still pictures).

## Needs the owner (later, not now)

When he wants to go ahead: where it plays, and whether there's sound (with the options above).

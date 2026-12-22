# Sound

How MarsTown sounds and how its sound control looks. Built by spec 015; the mockup is `docs/mockups/2026-12-21/Sound.html`. The sounds are generated in code (simple tones and noise, mono, 16-bit, 22050 Hz); there is no sound file.

## When a sound plays

- Only for an event that is new while the game runs: never for the history shown when a project opens, never for past states, and never twice for one event.
- At most three sounds at a time, one per kind; the same kind waits at least 250 ms. Extra sounds are dropped, never queued.
- Sound is off when the game is first run. The choice and the volume are kept for the next run.
- Sounds also play while the window is in the background.
- With no working audio device the game runs as before and the text log says once "Sound is unavailable."

## The sounds

| Event | Character |
|---|---|
| An agent starts work | soft short blip, mid pitch |
| A feature task completes | bright two-note "ding", going up |
| A feature reaches done | short rising three-note fanfare |
| An alien (bug) is found | warbling alarm blip |
| An alien dies | quick falling zap and a pop |
| A decision request appears | gentle two-tone doorbell |
| A test goes red | low falling buzz |
| A test goes green | high rising chirp |
| A sol rolls over | soft low chime, about a second long |

Red falls and green rises, so the two differ by direction, not only by pitch. Every sound fades in and out, so none clicks, and each is at most half a second (the sol chime at most a second and a half). Marking a spec Planned, trash, Watney declining and a house built or gone have sounds that are off.

## The control

- A box 132 px wide at the right end of the text log strip, as tall as the strip (68 px). The text log stops before it; a long line is cut with "...".
- A white speaker. Sound on: one to three wave arcs beside it (one up to 30 percent, two up to 70, three above; none at 0) and the words "Sound on". Sound off: a cross beside it and the words "Sound off".
- Under them, "Volume N%" in the percent color, also while off.
- Hover: a second border 4 px inside the edge and the tooltip "M or click: sound on/off. Wheel: volume" above the box.
- A click on the box or the key M turns sound on or off; the mouse wheel over the box changes the volume by 10 percent a step, from 0 to 100. While the project dialog or the beacon panel is open the control takes no input.
- It is drawn only in the game window; rendered pictures and the golden images do not show it.

## Not by color alone

On and off differ by a shape (arcs or a cross) and by a word; hover differs by a second border.

# Beacons

How the things waiting on the developer look on the map. Concept mockup, awaiting the developer's approval: [beacons.png](../mockups/2026-12-16/beacons.png) (board `Beacons.dc.html`). Not golden images yet; each image still needs the developer's approval.

Developer decision, 2026-12-16: the desk screen goes away. A beacon floats over the place it belongs to, and clicking it is where the developer starts an action. The colony center is drawn next to Watney's data core on the map ([map.md](map.md), spec 004); it carries no beacon of its own.

## Where a beacon floats

| Beacon | Floats over | Shape |
|---|---|---|
| Xavier's suggestions | the review office, tile (8, 2) | pentagon |
| Scrooge's findings (all open findings) | the audit office, tile (4, 2) | triangle |
| Draft specs awaiting Planned | Watney's data core, tile (0, 0) | diamond |
| Questions from agents | Watney's data core | circle |
| Merge decisions | Watney's data core | hexagon |
| Carol's list | Watney's data core | the fallback square until a mockup gives it a shape |

Tiles are in Watney coordinates. Every other kind a later feature registers floats over Watney's data core unless it names its own place. A beacon whose place is not drawn (for example the audit office when no known agent lists its type) floats over Watney's data core; its tooltip names the place it belongs to (guess G3 on the board).

## What a beacon is

- A shape with the exact count inside (state, so it stays at rest), about 30 px across, about 60 px over the place's roof, with a dotted stem down to the roof. It moves with pan and zoom and keeps its size (guess G1).
- Several beacons at one place stand in a row, centered over the place, in registration order, 42 px apart. Kinds are never merged; the shape tells them apart (guess G6). A count of three or more digits widens the shape.
- No beacon is drawn for a kind with no waiting items. With nothing waiting anywhere, none is drawn.
- Drawn last: above buildings, figures and tags, below the hover label and the list panel.
- Not by color alone: a shape per kind, a count, and the name on hover.

## Hover, focus and click

- The name label ("Scrooge findings") shows only while the mouse is over the beacon, like every map label ([map.md](map.md), hover rule). A tooltip chip beside it gives detail ("3 open, 1 needs a decision. Click to open the list").
- Click on a beacon: the list panel opens with that beacon's kind selected. The hit area is the shape plus 6 px and wins over a figure under it. A drag of more than 4 px is a pan, never a click.
- Click on the colony center: the panel opens with the first kind that has items; with none it says "Nothing is waiting".
- Keyboard: B focuses the next beacon, Shift+B the previous, Enter opens, Escape closes the panel (decision D2 on the board). A focused beacon wears a dashed white ring.

## The list panel

An overlay over the dimmed map (decision D1 on the board). A strip at the top repeats every beacon with its count and boxes the selected kind. Below it the list names each item, who raised it and when, with the action buttons the item allows. An action asks for a confirmation that names what will change, as the desk did; Confirm records it and Cancel changes nothing. The wording, order and buttons are those of the approved desk images (`desk-open-list`, `desk-confirmation`, `desk-empty`).

## Retired

The desk screen (the cutaway room with Picard at the desk, three wall screens, the beacons above the desk and the label "Colony center - the developer's desk") and the D key are retired once the developer approves the new images. The [desk mockup](../mockups/2026-12-16/desk.png) stays as the record of the approved list and confirmation look.

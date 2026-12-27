# Case study: Inkscape, for the title block designer

Researched December 2026. The question: how does a mature free vector editor handle the work our title block designer
does, and what should we take from it?

## The project

Inkscape started in 2003 as a fork of Sodipodi, itself built since 1999 on Raph Levien's Gill
([Sodipodi](https://en.wikipedia.org/wiki/Sodipodi), [project history](https://wiki.inkscape.org/wiki/InkscapeHistory)).
Its stated aims included a redesigned interface and closer compliance with SVG, and it moved from C to C++ with GTK.
It is GPL software: we can learn from how it behaves, but copying its code would bring that licence with it.

## How it works where we overlap

| Task | Inkscape | ARTO Sheets today |
| --- | --- | --- |
| Choose several | Shift+click toggles; a box drawn from empty canvas; Shift forces a box over an object | Ctrl or Shift+click toggles; a box from empty canvas; Ctrl+A |
| What a box takes | What lies inside it; Shift+Alt+drag takes what it touches | What it touches |
| Choose what is underneath | Alt+click | Not possible |
| Order | Home and End to top and bottom; Page Up and Page Down one step | Bring to front, Send to back |
| Align | Relative to first or last chosen, biggest, smallest, page, drawing or selection | The outermost of the selection; one item alone to the block |
| Distribute | Edges, centres and gaps | Equal gaps, across or down |
| Guides | Dragged off a ruler; showing them also turns snapping on | Dragged off a ruler, dragged back to remove |
| Snapping | A bar of switches for each kind of target, and one key for all of it | Always on: guides, frame and edges |

Sources: [keyboard reference](https://inkscape.org/doc/keys.html),
[align and distribute](https://inkscape-manuals.readthedocs.io/en/1.1/align-and-distribute.html),
[snap controls](https://inkscape-ltlnx.readthedocs.io/en/latest/interface/snap-controls.html). Much of the table comes
from search summaries of these and of forum pages, not from reading each in full; check a row before relying on it.

## What users complain about

From review sites and forum posts, not from a usability study (none turned up):

- A steep learning curve, above all for people coming from Illustrator
  ([G2](https://www.g2.com/products/inkscape/reviews?qs=pros-and-cons)).
- Behaviour learned in one place not carrying to another ([Hacker News](https://news.ycombinator.com/item?id=22855798)).
- "Relative to" causing trouble: a report that it goes back to Page in 1.4, and an old one that Distribute ignored it
  ([bug 767822](https://bugs.launchpad.net/bugs/767822), 2011).
- Slowness with large files.

## What to take

In order of value for a title block, which has tens of items, not thousands. The first four were added after this
study; the table above shows the designer as it was.

1. **Undo and redo.** The designer has neither. A wrong align or delete can only be discarded with all other changes.
2. **Arrow keys nudge** the selection: 1 mm, and 10 mm with Shift.
3. **Ctrl holds a drag** to across or up and down, and **Esc** chooses nothing.
4. **Align relative to** the selection, the item chosen first, or the block, as one visible choice that stays put.
5. **One key to turn snapping off**, for the placing that snapping fights.
6. **One step forward and back** in the order, and Alt+click for what is underneath.
7. **Grouping**, so that a logo and its words move together.

## What to leave

Node editing, path operations, gradients, filters, extensions and a switch for every kind of snap. They serve drawing
in general; a title block is boxes, rules, words and a logo. Keeping the set small, with one way to do each thing, is
the answer to the learning curve above. A picture file placed by hand and text set freely are worth considering later.

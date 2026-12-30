# 0007: Finding walls, doors and windows by rules

**Rules, no model.** `FINDWALLS` tells walls by geometry: the user sets the units and scale first, so a wall is two
parallel lines a known distance apart. There is nothing to train, it runs offline, and it can say why a line was taken.
A trained classifier can come later if real drawings show what the rules miss.

**Native sizes.** The main wall is 230 mm in metric and 9" in imperial. Neither is converted to the other. The same holds
for components and blocks: 25 mm stands for one inch, so 300 mm is 12".

**Layers first.** IMPORT asks the user to match the file's layers to the standard ones. A matched layer is believed over
the geometry.

**No wall tool.** Users draw lines and turn them into walls with the Run button (`RUN`), `WALLWAND`, `FINDWALLS` or `TRACEWALLS`. `WALL` is kept
for scripts and the AI agent (`ScriptOnly`), which build walls from coordinates, and is not offered to the user.

**Doors and windows are components.** The library's door and window plans are no longer offered as blocks. They are kinds
of `DOOR` and `WINDOW`, which cut the wall and are counted in schedules. Door and window blocks in an imported plan are
replaced by components when `FINDWALLS` is told to. A wall drawn with a gap for the opening is
run through it, or up to the wall that crosses at its other side, since a wall is measured whole and its openings taken off.
Walls of different types on the two sides stay two. `LIBRARY` by name still places the old symbols, so scripts keep working.

**PDF.** Read with PdfPig (Apache-2.0), lines only. Scans are refused: tracing pictures needs a different method.

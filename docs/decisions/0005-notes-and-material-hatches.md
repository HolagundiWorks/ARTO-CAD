# 0005: Notes with the drawing, material hatches and placing imports

**Notes.** Notes and legends are part of the drawing, saved as one value (`draft.notes`, JSON) in the DXF's extended
data, so undo and versions cover them. They are not drawn in the plan; ARTO Sheets places them as sheet items of kind
`Note`, naming the drawing and the note's title. Renaming a note leaves a sheet that shows it saying it is gone.

**Material hatches.** They are ordinary `HATCH` objects with the key `MAT`, made again after each change that moves or
resizes a wall or column, so that plots, DXF readers and sheets need nothing new. Erasing one does not last; turn them
off with `MATHATCH`, or draw a hatch by hand in its place. Sizes are on the building, not on the paper.

**Imports.** IMPORT puts everything on `SK-CONC`, keeping each object's own layer as its source. `TOLEVEL` is the step
from concept to working drawing: it moves objects, assigns the floor and maps the source layers.

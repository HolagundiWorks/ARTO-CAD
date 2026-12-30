# ARTO Model

Each time an Architecture or Structural plan with walls is saved, ARTO Draft writes `<name>-Model.json` beside it.
ARTO Model raises the building from that file: **File > Import > ARTO Draft building**, and **File > Sync with ARTO
Draft** after the plans change.

| Drawn in ARTO Draft | Raised in ARTO Model |
| --- | --- |
| Walls made with `WALLWAND`, `FINDWALLS`, `TRACEWALLS` or by a script | Walls of each floor, to the next floor's slab; parapets and compound walls at their own height |
| `DOOR` and `WINDOW` in those walls | Openings, with a frame and a leaf or pane |
| Closed outlines on `-COLS` and `S-BEAM` layers | Columns and beams |
| Levels | Floor heights, a floor slab under each, a roof over the top |

- Walls drawn as plain lines, such as those of an imported DWG, are not raised.
- A sync replaces the groups it made. Geometry modelled by hand stays; edits inside the made groups are lost, except
  a repaint of a whole group.
- A room open to the sky still gets a floor and roof if walls surround it.

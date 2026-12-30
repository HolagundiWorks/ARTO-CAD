# 0008: The ARTO CAD Kit in ARTO Draft

The ARTO CAD Kit is a plug-in for AutoCAD, BricsCAD and ZWCAD. What it does is now in ARTO Draft too, written again to fit it
and not copied command by command.

**Drawn from sizes.** A staircase, lift, escalator or balustrade is a `Design`: its inputs, its views and how each is drawn. The
form, the command bar, scripts and the quantities all read the same inputs. The sizes are kept on the first object of each
view, in the DXF, so a design can be changed after the file is opened again.

**One standard set of layers.** A new drawing has all of them, and `PURGE` leaves them. Permit layers are only in the copy
that `PERMIT` saves.

**Worked out, not stored.** Schedules, loads and circuits are counted from the drawing each time. A placed table changes only
with `SCHEDULE Update`, so nothing on a sheet moves by itself.

**The waist** is measured from the inner corner of the steps. The kit's section measured it from the nosings, which left the
slab thinner than its own quantities.

| In the kit | In ARTO Draft |
| --- | --- |
| `AECSTAIR`, `AECSTAIREDIT`, `AECSTAIRQTY` | `STAIR`, `STAIREDIT`, `SCHEDULE Stairs` and `Bars` |
| `HCWLIFT`, `HCWESCALATOR`, `HCWBALUSTRADE`, `HCWRAIL` | `LIFT`, `ESCALATOR`, `BALUSTRADE`, `RAILING` |
| `HCWAXIS`, `HCWAXISADD`, `HCWAXISDEL` | `GRID`, `GRID Columns`, `GRID Add`, `GRID Remove` |
| `HCWCOLUMN`, `HCWCOLSCHED`, `HCWCOLQTY` | `COLUMN`, `SCHEDULE Columns` and `Structure` |
| `HCWLAYERS`, `HCWLAYERSTATE`, `HCWPERMITLAYERS`, `BPLTLAYERS` | `LAYERSET`, `LAYERSTATE`, `PERMIT` |
| `INCARRAY`, `INCCOPY`, `AUTOLABEL` | `NUMBERCOPY`, `AUTONUMBER` |
| `ELBLOCKS`, `ELNUM`, `ELCONNECT`, `ELSCHEDULE`, `ELUPDATE` | `ELECTRICAL`, `SCHEDULE Boards` to `Switches` |
| `AUTODIM`, `AUTODIMROOM`, `AUTODIMWALL`, `AUTODIMCLEAR` | `AUTODIM` with a word after it |
| `HCWOPENHEIGHT`, `HCWOPENSLIDE`, `HCWOPENREPLACE` | `OPENINGEDIT` |
| `HCWWALLADOPT`, `HCWWALLJOIN`, `HCWOPENCONVERT` | `FINDWALLS`, `LINEWALLS`, `WALLJOIN` |
| `TXTALIGN`, `FIXTXT`, `ROOMTEXTFIT`, `TXTDUP` | `TEXTALIGN`, `TEXTSPREAD`, `TEXTFIT`, `OVERKILL` |
| `POLYAREA`, `AREALABEL`, `HCWAREASTMT` | `AREATABLE`, `SCHEDULE Areas`, `BUILTUP Exempt` |
| `MEXPORT`, `HCWLEVELSCHED`, `DGRID` | `SCHEDULE Export`, `SCHEDULE Levels`, `LINEGRID` |
| Take-off marks (`MLIN` to `MSLAB`) | `TAKEOFF`, and counting from walls, openings and slabs |

**Left out.** Sheet sets and layout numbering, since ARTO Draft has no paper space layouts. The bridge files, since the sync
with ARTO does that work. The ribbon, host settings and diagnostics. Dimensions that follow a wall by themselves: run `AUTODIM`
again.

# Changelog

## Unreleased

- First ARTO CAD repository: the C# app moved out of the ARTO source tree. MynaCAD features will be brought over one at a time.
- A copy of unsaved work is kept every 30 seconds, and `RECOVER` opens it after a crash.
- Each save keeps a dated backup of the earlier version.
- Layers have line types (dashed, hidden, centre, phantom, dot), with `LTSCALE`.
- Layers have line weights, used in plots and on screen with `LWDISPLAY`. The layer panel sets line type and weight.
- Multi-line text with `MTEXT`, wrapped to a width. Paragraphs from DXF and DWG keep their lines.
- Leaders with `LEADER`: an arrow and a note of one or more lines.
- Ellipses with `ELLIPSE`, kept as ellipses through DXF and DWG, with exact area in the takeoff.
- Radius, diameter and angle dimensions: `DIMRADIUS`, `DIMDIAMETER`, `DIMANGULAR`.
- Object snap settings with `OSNAP`, with perpendicular and nearest snaps; the choice is kept.
- A standard layer set and `LAYMAP`, which moves the layers of other drawings onto it after showing its suggestions.
- Walls with `WALL`; `DOOR` and `WINDOW` cut an opening in the wall and place its block.
- Column grids with `GRID` and columns with `COLUMN`, one at a time or at every grid intersection.
- A wall drawn into or across another opens the faces where they meet.
- Levels with `LEVEL` (new, set, copy, trace) and level marks with `LEVELMARK`.
- Straight and dog-leg stairs with `STAIR`, rising to the next level.
- Furniture, plumbing, electrical, HVAC and interior symbols with `LIBRARY` and the Library menu (CC0, see ATTRIBUTION.md). Grid bubbles have their own layer, so they are not dashed.
- The canvas is white, every layer colour has at least 4.5:1 contrast on it, the title bar stays light and the window shows the ARTO icon.
- Side panes hold properties, hatch and building elements on the left and layers and blocks on the right. Walls, columns and beams can be resized, with a new BEAM command, vehicle and landscape symbols, icons, drafting and unit toggles in the bottom bar and tighter spacing.
- The side panes collapse to a strip, open over the drawing on hover and can be pinned open.
- Each side pane stacks its sections with their icons on a strip; blocks are sections under the layers, and the pins are gone.
- The sections of a side pane work as tabs, one open at a time, with the open one marked on the strip.
- Project, client, sheet and firm details are kept with the drawing and plotted as a title plate; the firm's details carry to new drawings. Selecting an object opens its properties.
- Project details open in a window with Previous and Next steps, read only until Edit once entered, and the firm's logo goes on the title plate.
- 134 CC0 doors, windows and bathroom fixtures from dxfBlocks, with Doors and Windows sections. The current layer is shown in bold blue instead of a radio button, and text follows the shared sizes.
- DWG dynamic blocks keep their visibility states and flips, chosen in Properties or with BSTATE, and hidden states are no longer drawn over each other.
- Block sections show pictures of the blocks, and Landscape gains 100 plant symbols drawn for ARTO CAD: trees, conifers and palms, shrubs and hedges, and groundcover.
- Tabs show one discipline's layers, the bottom tabs switch floors, sections and elevations set in Project details, and sections and elevations carry the floor lines.
- Symbols of one kind are one block to choose from and change later, and there are 84 more drawn for ARTO CAD, including people and elevation blocks.
- A Structural tab, LINTEL over doors and windows, and a Trace button that shows another floor or discipline faded underneath.
- Ultra-compact 24 px controls and 12 px text (docs/sizing.md). Ground, Section and Elevation tabs show from the start, and Edit levels opens ready for naming.
- Choosing Section-A or North-Elevation on a new drawing keeps all three level tabs.
- The level tabs sit directly under the drawing, above the command area.
- The level tabs hang from the drawing's lower edge.
- The level tab in view is the colour of the drawing and curves into it, on a quiet strip.
- Trace turns on and off, its floor and discipline are chosen with a right-click on the drawing, and the discipline tabs match the level tabs.

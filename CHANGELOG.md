# Changelog

## Unreleased

- Extract tagged slab bays and straight mats in Quantities. Save working copies for unsupported DXF objects. Building and Structure share menu and pane commands.

- Draft supports circular column reinforcement, straight DXF leaders and simple solid polyline hatches.

- What the ARTO CAD Kit did in AutoCAD is now in ARTO Draft, in the new Tools menu and as commands:
  - STAIR asks for the sizes in a form with a picture, then draws the plan and the section: straight, dog-leg, L- and U-shaped,
    with landings or winders. LIFT, ESCALATOR and BALUSTRADE work the same way, and STAIREDIT changes any of them later.
  - AUTONUMBER numbers objects in order, and NUMBERCOPY makes copies whose numbers go up.
  - GRID Columns draws the grid through the columns you select. GRID Add and Remove change one line. COLUMN Round is new.
  - New drawings have the standard layers of every discipline. LAYERSET restores them, LAYERSTATE keeps settings by name, and
    PERMIT saves a copy on building permit layers.
  - ELECTRICAL numbers points and checks their wiring, with schedules of boards, points, load, circuits, cables and switches.
  - SCHEDULE has columns, structure, stairs, bars, levels and layers too. It brings placed tables up to date and exports to
    Excel and CSV.
  - AUTODIM dimensions rooms, walls, grid and columns. LINEWALLS, OPENINGEDIT, TEXTALIGN, TEXTSPREAD, TEXTFIT, AREATABLE and
    LINEGRID are new. BUILTUP Exempt is left out of the FSI.
- Text files and images can be given to the AI: the paperclip beside the command line, `ATTACH`, Ctrl+V or a drop on the
  drawing. `DETACH` removes them.
- `AGENT` chooses the AI of the command bar, Claude, Codex (ChatGPT) or Gemini, and gives the setup text to connect other
  AI apps to the open drawing.
- Fixed: furniture drawn as lines or polylines was taken off the area of a room picked inside walls.
- Fixed: zoom extents and the picture for the AI cut off the words of leaders and dimensions, and long names in a schedule
  table ran over the next column.
- The AI's answer is shown as plain text, without Markdown marks.
- FINDWALLS finds the walls, doors and windows of a plain plan by rules, and makes components of them or only sorts them
  onto their layers. WALLWAND does it for the walls joined to one picked line.
- IMPORT reads PDF line drawings, asks for the units or plot scale, and has you match the file's layers to the standard
  ones. CALIBRATE sets the size from a length you know.
- The tool that draws walls is gone: draw lines, then press Run in the bottom bar (RUN) to make walls, doors and windows
  of them. The quantities are shown at once, and TAKEOFF List now shows what is counted from the drawing. WALL still works in scripts and for the AI agent.
- A wall drawn with a gap for a door or window becomes one wall that runs through it, so the wall over the opening is in
  the quantities, the hatch and the model.
- Doors and windows are components in the left pane and no longer blocks. Pocket and garage doors are new kinds.
- More column and beam sizes, and slab thicknesses, in metric and trade inch sizes, saying which meet IS 13920 and IS 456.
  Blocks are named and drawn in the project's own system: 12" in one is 300 mm in the other.
- Fixed: a drawing with many dense hatches could be saved and then not opened. Far larger drawings now open, and one too
  large to open again is not saved over the file.
- Fixed: a second dialog opened over another closed the app.
- Fixed: UNDO and REDO typed as commands now step one change at a time; PEDIT Join no longer loses an object picked
  twice; NOTE ? lists the notes; a wall drawn beside a lone line on a wall layer no longer fails.
- Fixed: a very deep counter could make a drawing that would not open again; exports refuse Windows device names.
- Fixed: title block rows given a place no longer land on the rows already there.
- Faster: drawings with hundreds of walls, doors and windows save several times quicker, and rooms are found sooner.
- ZOOM Extents keeps the drawing clear of the command bar and its history.
- `SHEETS` opens ARTO Sheets on the folder of the saved drawing.
- A project is kept as a file for each floor and discipline, the site and each section and elevation, named for it.
  DRAWING Split does the same to a single drawing.
- PLOT asks for the area first and turns the paper to suit it, at the largest standard scale that fits.
- A title block designer (TITLEBLOCK), moved from ARTO Sheets; PLOT draws the designed block.

- ARTO receives one line for each wall type, the face area less openings, so a wall is not priced twice. The running
  length is no longer sent; mark it with TAKEOFF Length where it is wanted. A length line already in an ARTO estimate
  is removed at the next sync.

- ARTO Sheets moved to its own repository, ARTO-Sheets.

- ARTO Sheets lists every floor plan, layout, section and elevation to drag on, zooms and pans, and has cut, copy,
  paste, duplicate, delete and undo. TOLEVEL and TRACEWALLS make walls of imported face lines.
- Sheets can be landscape or portrait.
- ARTO Sheets has a title block designer for a strip at the right or foot, or free boxes, with rulers, reference lines,
  shapes, multiple selection, ordering, alignment, distribution, nudging and undo. Its layouts are saved as templates.
- ARTO Sheets has a menu bar, a tab for each open sheet and for the designer, and floating side panes as in ARTO Draft.
- Imports come onto the Concept tab, and TOLEVEL places a chosen part on a floor and the standard layers. Cut walls,
  columns and beams are hatched by material. Notes and legends are kept with the drawing and dragged onto sheets in
  ARTO Sheets.
- Faster: hatching round furniture, moving the pointer and autosave no longer slow down large drawings.
- A damaged DWG no longer freezes the app, and sizes too large to save are refused.
- Concept tab for rough design, and VERSION: save tabs as versions, compare with now, and restore or keep current.
- ARTO receives counts of openings and fixtures and room floor areas; ARTO Sheets makes a full sheet set in one step.
- OVERKILL removes duplicates and overlapping lines, WIPEOUT blanks what is beneath it, and ROOMDIM dimensions a room clear inside.
- Floor hatches stop at furniture and fixtures, and the MCP link opens a window only when a tool is used.
- A line starting with / goes to the AI, which also works with only the Claude desktop app installed. LIBRARY ?, PROJECT ? and VISIBILITY ? list their names again, and MCP exports work on an opened drawing.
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
- Each discipline tab shows only its own block sections and layers in the right pane.
- ANNOTATE places 22 kinds of drawing symbols, from view marks and north points to notes and roof slopes; the app icon is black on white.
- An open side pane no longer covers the level tabs.
- The app icon is the black mark alone, with no background.
- XLINE draws construction lines, SIZING sizes text and dimensions for printing (Compact, Cozy, Regular), and the discipline tabs have a row under the menu.
- A rounded frame holds the drawing, its tabs and the side panes, and corners are 8 px across the app.
- The command bar and its history float, half clear, over the foot of the drawing.
- The side panes float on the drawing like the command bar, and the app icon is Carbon blue.
- Buttons, tabs and section headings in use are bold and blue with no blue fill; Trace is in the bottom bar.
- The Layers tab sets current, visibility and lock; Edit layers opens a window for name, colour, line type, weight, adding and deleting.
- Annotation symbols have pictures, are placed by picking points alone, and their text is changed in Properties.
- A side pane shows only the section chosen on its strip.
- IMPORT asks for the file's units, shows its size, and can bring it in as one block.
- Doors and windows get a type code (D1, W1) and a floor number (GF-D03) when placed; RENUMBER closes gaps.
- A north arrow at the top right of the drawing sets north (also NORTH); the title plate and North symbols follow it.
- Blocks imported from a file in other units keep their scale instead of being converted twice.
- Pick box and drag-to-select; RECTANG takes length,width, Dimensions, Area and Rotation.
- Edit menu with cut, copy, paste, paste in place, erase and select all.
- OSNAP opens a settings window; -OSNAP types the modes.
- Grips, hover highlight, polar and snap tracking, length and angle at the pointer, double-click text editing.
- POLYGON, SPLINE, DONUT, REVCLOUD, BREAK, LENGTHEN, ALIGN, PEDIT, DIVIDE, groups, QSELECT, FIND, PURGE, continued and baseline dimensions, DIMSTYLE, block editing.
- WALL draws typed wall objects with live joins and openings; WALLTYPE; ROOM with number, area and finishes.
- Project standards for walls, doors, windows, columns and beams; typed placing; .artoproject import, export and SYNC.
- Fixed a startup crash; wall types keep a specification; clearer kind columns.
- A project folder holds the .artoproject file and the drawings; ARTO CAD finds it and SYNC reads it.
- Slab, floor opening, shaft, duct, roof, parapet, ramp, railing, counter, cabinets, parking, compound wall, gate, plot and built-up outlines.
- TAG, SPEC, SPECLIST, SCHEDULE and area statement. Fixed: standards, wall types and the ARTO file link were lost on reopening a drawing.
- SECTION, ELEVATION and XREF. TAG in a doorway or window gap now tags the opening.
- SYNC keeps a .artodb beside the drawing in step with ARTO, both ways. It replaces the .artoproject file and CSV export.
- Metric or imperial set with the project and then fixed; true inch standard sizes; the unit selector sets what a typed number means.
- Fuller MCP server with guides, checks, views and exports; draws on each discipline's tab and layer. New AUTODIM. Fixed: rooms and building parts landed on the current layer; W in WINDOW chose type W1 instead of Width.
- ARTO CAD is now ARTO Draft (ArtoDraft.exe). Settings come across; drawings are unchanged. Claude setups need the new program path.
- New app ARTO Sheets places drawings, schedules and specifications on sheets with name plates, keeps the drawing tree and issues PDF sets by revision into the project folder. ARTO Draft opens it with SHEETS.

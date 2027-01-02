# Roadmap

Since 2027-01-02 the drawing app is part of ARTO, and its roadmap is kept under
[Combined ARTO workspace](https://github.com/HolagundiWorks/ARTO-Desktop/blob/main/docs/roadmap.md#combined-arto-workspace).
The lists below record what this repository has. Still open here: moving ARTO Sheets and ArtoDef MCP to one copy of the
engine (item M2 there).

## Have now

- Tagged rectangular slab extraction, straight mats and pending takeoff. Imported frame and foundation schedules still need manual interpretation.

- Linked BARSECTION placements, BARSET edits, member sections, longitudinal zones, footing profiles, bar schedules and ARTO takeoff exchange. Tested DXF reopen, re-editing and schedule refresh. Separate verification of each project-specific footing arrangement remains necessary. See [Reinforcement sections](commands.md#reinforcement-sections).

Draw and change commands, layers and layer panel, blocks, linear, aligned, radius, diameter and angle dimensions, hatching by pick or object, room
tags, layer line types and lineweights, multi-line text, leaders, ellipses, takeoff with CSV export, DXF read and write, DWG import, import of PDF line drawings, finding walls, doors and windows in a plain plan, PDF plot, autosave with `RECOVER`, MCP server and
command-line agent.

The synthetic 2BHK project opened through Launcher in Draft and ARTO. In Draft, Building → Circulation opened the staircase designer. The project tree exposed two floors, two sections, four elevations and a stair detail. Keyboard navigation opened a filtered elevation. Quantities produced the takeoff and BOQ, including six D1 doors, two D2 doors, slab and stair concrete.

## Not yet checked

Typing and mouse drawing by a person, the file dialogs, drawings made in AutoCAD, an agent run with Claude Code, Codex or Gemini signed in, attaching files in the window,
accessibility, display scaling. `FINDWALLS`, `WALLWAND` and PDF import on plans from real projects: they have been tested
only on plans made for the tests. Excel and permit files saved from the window.

## From MynaCAD, in order

The order is a proposal. The MynaCAD source is kept outside this repository; its `docs/status.md` says what it had and how far each part was tested.

1. **Do not lose work:** done (autosave, recovery, dated backups).
2. **Drawing basics:** done.
3. **Layer set and layer mapper** for drawings from others: done.
4. **Architecture:** walls, doors, windows, wall junctions and column grid, levels, stairs, rooms, sections and elevations: done.
5. **Block libraries:** furniture, interior, electrical, plumbing and HVAC symbols: done with `LIBRARY`. Structural detail
   drawings are left for item 7.
6. **Schedules:** done. Still to come: takeoff by phase.
7. **Structural details:** RCC column, beam, footing and slab details with IS 456 checks. They need an engineer's review
   before use.
8. **Version history** and referenced drawings (Xref): done. The revision register is in ARTO Sheets.
9. **Installer.**

## Left out

MynaHub and MynaOps links, `.osp` project files, the local language model, the Pomodoro timer, and the macOS, Linux and
web builds. PDF underlay is left out.

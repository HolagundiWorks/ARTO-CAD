# Roadmap

## Have now

Draw and change commands, layers and layer panel, blocks, linear, aligned, radius, diameter and angle dimensions, hatching by pick or object, room
tags, layer line types and lineweights, multi-line text, leaders, ellipses, takeoff with CSV export, DXF read and write, DWG open and import, import of PDF line drawings, finding walls, doors and windows in a plain plan, PDF plot, autosave with `RECOVER`, MCP server and
command-line agent.

## Not yet checked

Typing and mouse drawing by a person, the file dialogs, drawings made in AutoCAD, an agent run with Claude Code, Codex or Gemini signed in, attaching files in the window,
accessibility, display scaling. `FINDWALLS`, `WALLWAND` and PDF import on plans from real projects: they have been tested
only on plans made for the tests. The size form of `STAIR`, the Tools menu, and the Excel and permit files saved from the window.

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

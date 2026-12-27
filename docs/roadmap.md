# Roadmap

## Have now

Draw and change commands, layers and layer panel, blocks, linear, aligned, radius, diameter and angle dimensions, hatching by pick or object, room
tags, layer line types and lineweights, multi-line text, leaders, ellipses, takeoff with CSV export, DXF read and write, DWG open and import, PDF plot, autosave with `RECOVER`, MCP server and
command-line agent.

## Not yet checked

Typing and mouse drawing by a person, the file dialogs, drawings made in AutoCAD, an agent run with Claude Code,
accessibility, display scaling.

## From MynaCAD, in order

The order is a proposal. The MynaCAD source is kept outside this repository; its `docs/status.md` says what it had and how far each part was tested.

1. **Do not lose work:** done (autosave, recovery, dated backups).
2. **Drawing basics:** done except splines and polar tracking.
3. **Layer set and layer mapper** for drawings from others: done.
4. **Architecture:** walls, doors, windows, wall junctions and column grid, levels and stairs: done. Still to come: rooms, section and elevation views.
5. **Block libraries:** furniture, interior, electrical, plumbing and HVAC symbols: done with `LIBRARY`. Structural detail
   drawings are left for item 7.
6. **Schedules** (door, window, room) and takeoff by phase.
7. **Structural details:** RCC column, beam, footing and slab details with IS 456 checks. They need an engineer's review
   before use.
8. **Version history and revision register**, floor files (Xref).
9. **Installer.**

## Left out

MynaHub and MynaOps links, `.osp` project files, the local language model, the Pomodoro timer, and the macOS, Linux and
web builds. PDF underlay and import are left out because ARTO does not take quantities from PDF drawings.

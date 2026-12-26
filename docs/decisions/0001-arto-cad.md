# 0001 · ARTO CAD

## Context

The owner asked for a native desktop 2D CAD app for architects: AutoCAD command input, the commands architects use,
layers, hatching, plotting, a built-in takeoff, no tool bars, and a command line that also takes a request for an AI agent.
The owner then asked for it to open and import DWG files.

## Decision

- **ARTO CAD** is a separate WinUI 3 app (`src/Arto.Cad`) over a UI-free library (`src/Arto.Cad.Core`). It is not the
  ARTO CAD Kit, which runs inside AutoCAD, BricsCAD or ZWCAD.
- DXF is its drawing format. It saves R12 and keeps a `.bak` of the file it replaces. Takeoff marks are XDATA, and the
  takeoff exports ARTO's CAD takeoff CSV.
- ARTO CAD opens and imports DWG because the owner asked for it, although the other ARTO apps do not. It never writes
  DWG.
- DWG is read with [ACadSharp](https://github.com/DomCR/ACadSharp) 3.8.67 (MIT).
- A request typed in the command line goes to a command-line agent, Claude Code by default. The agent works on the open
  drawing through an MCP server on a named pipe for the current Windows user. It can read, draw, look and undo, and has no
  tool that opens or saves a file. It is off until the user turns it on. Nothing listens on the network.
- A script from an agent either runs whole or changes nothing, and is one undo step.
- A menu bar with File, Layers, Hatch and View, and a layer panel, sit beside the command line. There are no tool bars.

## Consequences

- The app works offline. Only the AI request needs the agent and its online service, which receives what the agent reads
  from the drawing. The app shows this before the user turns it on.
- A DWG is converted on reading. Objects and line types that ARTO CAD does not have are left out or simplified, so the
  original file stays the record.
- DWG reading has been tested only with files made by the same library. Test with drawings from AutoCAD before release.
- The installer does not include ARTO CAD yet.

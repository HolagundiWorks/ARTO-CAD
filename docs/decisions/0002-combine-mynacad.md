# 0002 · One ARTO CAD, combined with MynaCAD

## Context

The owner had two CAD programs: MynaCAD, a Rust 2D CAD app (a fork of cadcraft), and ARTO CAD, a small C# app. On
2026-12-26 the owner asked to combine them into ARTO CAD and chose the C# app as the base.

## Decision

- This repository is the one ARTO CAD. ARTO CAD moved here out of the ARTO source tree, with its own copy of the drawing
  view types, theme file, fonts and icon.
- MynaCAD's features are brought over one at a time, rewritten in C#. MynaCAD's code is not included here.
- MynaCAD stays as it is, as the reference. Its `docs/` describe the behaviour to match. Its repository was removed on 2026-12-27; the owner keeps a copy of the source outside this repository.
- MynaCAD's suite links (MynaHub, MynaOps, `.osp` project files) are not carried over. ARTO takes quantities through the
  takeoff CSV.

## Consequences

Most of MynaCAD's drafting and architecture features are not in ARTO CAD until they are rewritten; the
[roadmap](../roadmap.md) lists them. The theme file is a copy of ARTO's, so a design token change there has to be copied here.

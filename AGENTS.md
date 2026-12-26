# ARTO Draft development rules

- Native Windows, WinUI 3, offline first, no account. The only network use is the AI agent the user turns on.
- Command first: every action is a command the command line, the menu, a script and the agent share. No tool bars.
- `src/Arto.Cad.Core` holds the drawing, commands and files and has no UI. `src/Arto.Cad` is the window.
- Never lose a drawing: saves keep a `.bak`, and a script changes everything it asks for or nothing.
- DXF is the drawing format. DWG is read, never written.
- Light theme only, Carbon colours from `assets/theme`, Noto Sans, compact sizes (28 buttons, 13 text). The drawing area is dark.
- An agent gets no tool that opens or saves a file.
- Keep user drawings and client data out of tests and commits.
- Claim a feature works only when it has been run. Update `docs/` with the change.
- When taking a feature from MynaCAD, rewrite it in C# to fit these rules. Keep its copyright notice with copied text or assets.

# Drawing with Claude

ARTO Draft is an MCP server. Claude, or another MCP client, drafts, details and presents on the drawing open in the
window. You see every change and undo it with `U`. If no window is open, one is opened.

The program to point the client at is `ArtoDraft.exe --mcp`; type `AGENT` in ARTO Draft for its full path. The command
bar uses the `claude` on the PC, or the one inside the Claude desktop app when there is none.

## Claude Code

```powershell
claude mcp add artodraft -- "C:\path\to\ArtoDraft.exe" --mcp
```

## Claude Desktop

Add this to `claude_desktop_config.json` (Settings, Developer, Edit Config) and restart Claude:

```json
{ "mcpServers": { "artodraft": { "command": "C:\\path\\to\\ArtoDraft.exe", "args": ["--mcp"] } } }
```

## Ask for

- "Draft a 2 bedroom flat 9 m by 12 m, entrance on the south."
- "Detail this plan: dimensions, door and window schedule, specifications."
- "Make a presentation plan with room colours and export it as an A3 PDF at 1:100."

The server also offers the prompts `drafting`, `detailing` and `presentation`.

## Tools

| Tool | What it does |
| --- | --- |
| `get_drawing`, `get_standards`, `list_entities`, `get_schedules` | Read the drawing, project sizes and schedules |
| `get_guide` | How to draft, detail, present, and which tab and layer each thing belongs to |
| `run_commands` | Draw with command lines, as one undo step; `tab`, `layer` and `level` say where |
| `check_drawing` | Open wall ends, rooms without names or doors, missing dimensions, things on the wall layer |
| `view_drawing` | A picture of all or part, of one level or tab, in screen, colour or mono, with room colours |
| `export_drawing` | PNG or PDF into a `Presentation` folder beside the saved drawing |
| `undo`, `redo` | |

It cannot open or save drawings. The only files it writes are exports, and it never overwrites one.
The client's online service receives what it reads from your drawing.

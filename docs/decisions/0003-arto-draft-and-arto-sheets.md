# 3. ARTO Draft and ARTO Sheets

Date: 2026-12-26. Status: accepted.

## Decision

- ARTO CAD is renamed **ARTO Draft**. File formats do not change: the DXF application name stays `ARTOCAD`, and the
  drawing database keeps its identifiers. Settings are copied once from the old folder.
- A second app, **ARTO Sheets**, lives in this repository so that it draws plans with the same engine. It arranges
  drawings, name plates, schedules and specification tables on sheets, keeps the drawing tree and its revisions, and exports
  PDF sets for sharing.
- **ARTO** keeps the tables, specifications and estimates. It shows the drawing tree and opens the issued files where
  they are in the project folder; it does not change or store them.
- The three meet in the project folder, through the live `.artodb` database.

Internal namespaces keep `Arto.Cad`.

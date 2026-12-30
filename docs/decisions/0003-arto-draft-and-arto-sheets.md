# 3. ARTO Draft and ARTO Sheets

Date: 2026-12-26. Status: accepted.

## Decision

- ARTO CAD is renamed **ARTO Draft**. File formats do not change: the DXF application name stays `ARTOCAD`, and the
  drawing database keeps its identifiers. Settings are copied once from the old folder.
- A second app, **ARTO Sheets**, lives in this repository so that it draws plans with the same engine. It arranges
  drawings, name plates, schedules and specification tables on sheets, keeps the drawing tree and its revisions, and exports
  PDF sets for sharing.
- **ARTO** keeps the tables, specifications and estimates. It shows the drawing tree and opens the issued files where
  they are in the project folder, without changing them. Drawings are shared from ARTO: it sends issued PDFs with a logged
  transmittal.
- The three meet in the project folder, through the live `.artodb` database.

Internal namespaces keep `Arto.Cad`.

## Later

On 2026-12-27 ARTO Sheets moved to its own repository, [ARTO-Sheets](https://github.com/HolagundiWorks/ARTO-Sheets). It links this one for the
drawing engine.

On 2026-12-28 ARTO Sheets was dropped from the suite. Title blocks are designed and plots made in ARTO Draft.

On 2026-12-29 it was put back: besides sheets of drawings it now places views of the ARTO Model, and `SHEETS` opens it.

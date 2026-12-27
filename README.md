# ARTO Draft

A native Windows 2D drawing app for architects. You type commands as in AutoCAD, and the same command line takes a request
for an AI agent. No tool bars.

- Draw and change: the commands architects use most, with layers, blocks, dimensions and hatching.
- Takeoff: mark objects with items and export the quantities to [ARTO](https://github.com/HolagundiWorks/ARTO-Desktop).
- Files: DXF (read and write), DWG (open and import), PDF plot.
- AI: an optional agent works on the open drawing through MCP. The app works offline without it.

## Build and run

Needs Windows 10 or 11 and the .NET 10 SDK.

```powershell
dotnet build ArtoCad.slnx
```

```powershell
.\src\Arto.Cad\bin\Debug\net10.0-windows10.0.19041.0\win-x64\ArtoDraft.exe
```

```powershell
dotnet test ArtoCad.slnx
```

## Documentation

- [Commands and use](docs/commands.md)
- [Decisions](docs/decisions/README.md)
- [Roadmap](docs/roadmap.md), including what comes from MynaCAD
- [Rules for developers and coding agents](AGENTS.md)

## Licence

[Apache-2.0](LICENSE). See [NOTICE](NOTICE). Third-party notices are in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## ARTO Sheets

Sheet sets, title blocks, revisions and PDF issues for ARTO Draft drawings are a separate app in
[ARTO-Sheets](https://github.com/HolagundiWorks/ARTO-Sheets).

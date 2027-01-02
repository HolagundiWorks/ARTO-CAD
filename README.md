# ARTO Draft

> **ARTO Draft is now part of [ARTO](https://github.com/HolagundiWorks/ARTO-Desktop)** (2027-01-02,
> [ADR 0065](https://github.com/HolagundiWorks/ARTO-Desktop/blob/main/docs/decisions/0065-integrated-draft.md)). Drawing is
> done in ARTO's project window, and the suite setup no longer installs a separate ARTO Draft. This repository still holds
> the engine that ARTO Sheets and ArtoDef MCP build on, and the DWG and PDF import that ARTO does not carry.

A native Windows 2D drawing app for architects. You type commands as in AutoCAD, and the same command line takes a request
for an AI agent. No tool bars.

- Draw and change: the commands architects use most, with layers, blocks, dimensions and hatching.
- Imported plans: rules find the walls, doors and windows and make building components of them.
- Takeoff: mark objects with items and export the quantities to [ARTO](https://github.com/HolagundiWorks/ARTO-Desktop).
- Files: DXF (read and write), DWG (open and import), PDF line drawings (import), PDF plot.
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
- [Building a model in ARTO Model](docs/arto-model.md)

## Licence

[Apache-2.0](LICENSE). See [NOTICE](NOTICE). Third-party notices are in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

Developed by Holagundi Works · [office@hcworks.in](mailto:office@hcworks.in) · Made in Hosapete 🇮🇳

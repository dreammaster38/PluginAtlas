# Project conventions

## Architecture

- Use Vertical Slice Architecture: organize by use case under
  `src/PluginAtlas.App/Features/<UseCase>/`.
- Keep each slice's WinUI page, handler, requests/results and feature-specific
  types together. `AnalyzeFolders` owns the library UI and batch orchestration;
  `ScanLibrary` owns discovery and `InspectPlugin` owns native inspection.
- `App` and `MainWindow` form the application shell and compose the features.
- Add shared code only when actual cross-feature reuse requires it. Do not
  introduce generic Services/Repositories/Core layers or a mediator by default.
- Native plugin inspection lives in `native/Features/InspectPlugin` and runs in a
  separate process. Its .NET integration and versioned protocol belong to the
  `InspectPlugin` slice. Keep crash/timeout/cancellation integration tests passing.
- Preserve the distinction between an installed module and its plugin classes:
  a single module can contain several plugins.

## Validation

- Build: `dotnet build PluginAtlas.slnx -p:Platform=x64 -m:1`.
- For refactors, verify scanner behavior with synthetic bundles and test that
  shell navigation still creates the feature page and its bindings correctly.
- Follow the app-specific `src/PluginAtlas.App/AGENTS.md` for WinUI tooling.




# Module Structure

PoshUI ships one PowerShell module, `PoshUI.Canvas`, beside the engine it drives.

## Directory layout

```text
PoshUI\
├── bin\
│   └── PoshUI.exe                  # the engine (where the module looks for it)
└── PoshUI.Canvas\
    ├── PoshUI.Canvas.psd1          # manifest: version, exported functions
    ├── PoshUI.Canvas.psm1          # loader: engine version + signature check, dot-sources Private\ and Public\
    ├── Public\
    │   ├── New-PoshUICanvas.ps1    # starts a definition
    │   ├── Add-UICanvasPage.ps1    # adds a page
    │   ├── Controls\CanvasControls.ps1   # the Add-UICanvas* control cmdlets
    │   ├── Flow.ps1                # composites: wizard nav, pickers, script cards, workflows
    │   ├── Runtime.ps1             # stubs for the runtime cmdlets (the engine injects the real ones)
    │   ├── Set-UITheme.ps1         # theme presets and palettes
    │   ├── Show-PoshUICanvas.ps1   # hands the definition to the engine and returns the values
    │   └── New-PoshUIApp.ps1       # makes MyApp.exe from a .app.json
    └── Private\
        ├── _AddCanvasControl.ps1   # the one helper every control cmdlet ends in
        ├── _Project.ps1            # grid-row and tree-node projection, the nesting guard
        ├── _Esc.ps1                # the one escape for values baked into generated code
        ├── New-SecureTempFile.ps1  # user-only temp files
        ├── Get-PoshUIEnginePath.ps1
        └── Set-PoshUIExeResources.ps1
```

## Component roles

- **Manifest (`.psd1`)**: module version (2.0.0) and exports. Targets Windows PowerShell 5.1; PowerShell 7 works
  for authoring.
- **Loader (`.psm1`)**: warns when the engine it would launch is older than the module needs or is not the signed
  build (`POSHUI_SKIP_SIGCHECK=1` silences the second warning for a development build).
- **Public\\**: the authoring cmdlets, the composites built from them, and the runtime stubs. A runtime cmdlet
  called outside the running app only warns.
- **Private\\**: the shared hot path, the data projection, the escape and the secure file writer.

## State

The definition being built lives in `$Global:_PoshUICanvas` from `New-PoshUICanvas` until `Show-PoshUICanvas`.
Call `New-PoshUICanvas` again to start a fresh one.

## Adding a cmdlet

A control cmdlet is a thin wrapper: it folds its own options into a property bag and makes **one** call to
`_AddCanvasControl` with that bag and its `$PSBoundParameters`. Every extra function call costs about 0.15 ms per
control on Windows PowerShell 5.1, paid at every app start, so keep wrappers to that one call. Export the new
name from both the `.psd1` and the `.psm1`. See [Extending PoshUI](../development/extending.md).

Next: [Logging](./logging.md)

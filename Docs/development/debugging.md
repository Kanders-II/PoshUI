# Debugging PoshUI

PoshUI has two layers to look at: the module that builds the definition, and the engine that renders it and runs
your actions.

## The definition

### Validate without a window

`Show-PoshUICanvas -Validate` serializes the definition, checks it parses, writes it to a user-only file and
returns a summary (pages, bytes, the file path, the parsed definition) without starting the engine.

```powershell
$r = Show-PoshUICanvas -Validate
$r.Pages; $r.Bytes; $r.JsonPath
```

`POSHUI_CANVAS_NOLAUNCH=1` does the same for a script you cannot edit; the gate runs every example that way.

### Inspect what you built

The definition lives in `$Global:_PoshUICanvas.Definition` until `Show-PoshUICanvas`. Each page is a step with a
`Controls` list; each control is a hashtable with `Type`, `Name` and `Properties`.

The module warns while you author: a second control with a `-Name` already in use, and a `-Properties` value
nested deeper than 16 levels.

## The engine (PoshUI.exe)

### Logs and diagnostics

- The engine log (`PoshUI\bin\logs\PoshUI.log` for a script you run) records every page, action, job and failure.
  See [Logging](../platform/logging.md).
- `Show-PoshUICanvas -AppDebug` adds verbose entries, including what each refresh hook costs.
- `POSHUI_CANVAS_DIAG=1` toasts the `[diag]` entries (an unknown control name, an unsettable property) as they
  happen.

### Visual Studio

With the source, debug the engine directly:
1. Open `WizardFramework.sln` and set `Launcher` as the startup project.
2. Write a definition with `Show-PoshUICanvas -Validate` (or set `POSHUI_CANVAS_DEFINITION_OUT` to a fixed path).
3. In the project's **Debug** properties, set the application arguments to that `.json` path.
4. Press **F5**.

### The local gate

In a checkout with the local tests, `pwsh ./build.ps1` runs Build, Analyze, Test, Security, EngineTests,
ValidateExamples, AppMode and AsyncSmoke. `-Task EngineTests` alone checks the definition reader and the control
factory without opening a window.

## Common issues

### Nothing appears
- **Check**: is `PoshUI.exe` blocked? Run `Get-ChildItem -Recurse | Unblock-File` on the extracted folder.
- **Check**: run from Windows PowerShell 5.1 (`powershell.exe`) with `-STA`.
- **Check**: the import warnings. The module says when the engine is older than it needs.

### A control is missing
- **Check** the log: a control that failed to build is logged with its type, name and reason, and a red chip
  stands where it would have been.

### An action did nothing
- **Check** the log for the action's name: its errors are logged under it, and the first one is toasted.
- **Background job**: a job sees none of the action runspace's variables. Read values inside it with
  `Get-UICanvasValue` / `Get-UICanvasState`, or bake them in with `[scriptblock]::Create`.

### A cascading dropdown is empty
- **Check**: does the `-OptionsScript` return an array of strings, and does `-DependsOn` name the fields it reads?
- **Solution**: run the scriptblock on its own in a terminal to see what it returns.

Next: [Contributing](./contributing.md)

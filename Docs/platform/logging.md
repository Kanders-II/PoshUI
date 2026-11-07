# Platform Logging

PoshUI logs what the engine does, in a format your existing tools already read.

## What is logged

The engine (`PoshUI.exe`) logs loading the definition, building each page, every action and job it runs, refresh
hooks that fail, and the authoring diagnostics: a `-Properties` key nothing read, a second control with a name
already in use, a control that failed to build. Security events (a refused path, refused island markup, an
unsigned engine at strict trust) also go to the audit log.

Errors no longer stay in the log alone: since 2.0 the first error of an action or a background job is also shown
as a toast. `-Refresh` ticks stay log-only, so a failing tick does not toast every second.

## Format: CMTrace compatible

All logs are written in a structured format compatible with **CMTrace.exe** (part of the Microsoft Endpoint
Configuration Manager toolkit): a component per entry (`CanvasBridge`, `CanvasControlFactory`, `TrustPolicy`, ...),
a severity, and millisecond timestamps.

## Where the logs are

| Launch | Log folder |
|---|---|
| A script run with `Show-PoshUICanvas` | `logs\` beside `PoshUI.exe` (`PoshUI\bin\logs\PoshUI.log`) |
| An app made with `New-PoshUIApp` | The `LogDirectory` its `.app.json` names, else `logs` beside the app's exe, else `%LOCALAPPDATA%\PoshUI\<App>\logs` when that folder cannot be written |

An app also writes `<App>.log` with everything its script printed (`Write-Host`, warnings, errors).

## More detail

- `Show-PoshUICanvas -AppDebug` starts the engine with `--debug`: verbose entries, including what each refresh
  hook costs.
- `POSHUI_CANVAS_DIAG=1` also toasts the would-be-silent `[diag]` entries (an unknown control name, an unsettable
  property) while you develop.

## Best practices

1. **Check the log first** when a page looks wrong: a missing control is logged by type and name with the reason.
2. **Log retention**: PoshUI does not rotate logs. For long-running systems, add a cleanup task for the folder.
3. **Sensitive data**: the engine logs control names, never values, and masks password fields. An action that
   throws with a secret in its message will log that message, so don't put secrets in errors.

Next: [Theming](./theming.md)

# Platform Architecture

PoshUI combines the flexibility of PowerShell with the rendering power of the Windows Presentation Foundation
(WPF). Since 2.0 it is one PowerShell module and one engine.

## Two layers

1.  **PowerShell layer (the definition)**: the `PoshUI.Canvas` module. Its `Add-UICanvas*` cmdlets build a
    definition of pages and controls; the scriptblocks you hand to `-Action`, `-OnChange` and `-Refresh` travel
    with it as text.
2.  **Engine (the renderer)**: `PoshUI.exe`, a WPF executable on .NET Framework 4.8. It renders the definition as
    a Windows 11-style app, runs the actions in its own PowerShell runspace, and returns the values the user
    entered.

## How a definition reaches the engine

- **A script you run** (`Show-PoshUICanvas`): the module serializes the definition to JSON and writes it to
  `%TEMP%\PoshUI` as a file with a random name that only the current user can read. It starts `PoshUI.exe` with
  that path. The engine reads it with its own bounded parser: nested values survive, unknown keys are ignored,
  and bad input fails with an error that names its position.
- **An app** (`New-PoshUIApp`): the script runs *inside* `PoshUI.exe`. `Show-PoshUICanvas` hands the definition
  over in-process as the objects it already is, and the values come straight back. Nothing is written to `%TEMP%`.

## Where code runs

| Lane | Runs | Notes |
|---|---|---|
| **Gate** | `-Action`, `-OnChange`, `-Refresh`, state watchers | One shared runspace, one pipeline at a time. Variables persist between actions. Keep it quick. |
| **Async** | `-Async` actions, `Start-UICanvasAsync` | A fresh runspace per job. The block travels as text; results come back through `Set-UICanvasState` / `Set-UICanvasValue` / `Set-UICanvasProperty`. |
| **Engine executor** | `Add-UICanvasWorkflow -Engine` steps | Steps on their own runspace with progress, retry, timeouts, skip conditions and reboot-resume. |

## Execution flow

1.  **Import** `PoshUI.Canvas`.
2.  **Define** pages and controls with `New-PoshUICanvas`, `Add-UICanvasPage` and the `Add-UICanvas*` cmdlets.
3.  **Show**: `Show-PoshUICanvas` hands the definition to the engine (a user-only file, or in-process in app mode).
4.  **Render**: the engine builds each page with its control factory and starts the page's refresh hooks.
5.  **Interact**: clicks and changes run their actions on the gate or the async lane; the runtime cmdlets
    (`Get-`/`Set-UICanvasValue`, `Show-UICanvasPage`, `Show-UICanvasToast`, ...) reach back into the window.
6.  **Return**: `Submit-UICanvas` closes the window and the values come back from `Show-PoshUICanvas`. Password
    fields arrive as `SecureString`.

## Security & isolation

- **User-only files**: the definition, the result file, the test probe and a workflow's resume state are created
  with an ACL naming the current user alone, under random names.
- **Process isolation**: a script you run shows its window in a separate `PoshUI.exe` process; an app *is* that
  process.
- **Secrets**: password values travel DPAPI-protected (current user) and arrive as `SecureString`. Logs record
  control names, never values.
- **Trust**: the module checks the engine's signature at import; strict trust (opt-in) refuses island markup that
  can reach code. See [Security](./security.md).

Next: [Module Structure](./module-structure.md)

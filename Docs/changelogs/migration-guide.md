# Migration Guide

PoshUI 2.0 is one module, PoshUI.Canvas, and one engine, PoshUI.exe. This guide covers moving from 1.5.3 to
2.0. The older move from PoshWizard 1.x to PoshUI is at the end, kept for scripts that still carry it.

## 2.0 to 2.1

Nothing is renamed or removed: a 2.0 script runs unchanged. Update the module and the engine together - the 2.1
module warns at import when the engine it finds is older than 2.1, and a definition that uses `-Backend` or
island `-Slots` does nothing on a 2.0 engine. An app built with `New-PoshUIApp` needs its exe rebuilt from the 2.1
engine (`New-PoshUIApp` again), since the app's exe is the engine.

What you may want to change:

| In 2.0 you | In 2.1 you can |
|---|---|
| Pasted a prelude (paths, a dot-source of your library) into every generated action | `New-PoshUICanvas -Backend .\Ops.ps1`: your functions are in every action runspace, async jobs included |
| Typed control names and property names from memory | Press Tab: the module completes them from your script, in VS Code or a console |
| Kept Canvas controls out of a XAML layout | Put them in it with `Add-UICanvasXaml -Slots`, and bind its parts with `-Bind` |

## 1.5.3 to 2.0

### What changed

- **The three modules are gone.** PoshUI.Wizard, PoshUI.Dashboard and PoshUI.Workflow, their engine views, doc
  pages and examples were removed from the repository. 1.5.3 is the last release that carries them, and its
  package stays available.
- **The engine renders Canvas definitions only.** It no longer reflects over a script's `param()` block, and the
  `--unrestricted` switch is gone.
- **Data goes over as objects.** The engine reads the definition with its own parser; nested values survive.
- **The async lane has a contract**, with `-Async` on controls and `Stop-`/`Get-UICanvasAsync`.
- **Security**: user-only temp files, an in-process hand-off in app mode, strict trust (opt-in), a signature check
  on the engine, escaped generated code.

### Canvas scripts

**A Canvas script written for 1.5 runs unchanged.** Nothing in the authoring surface was renamed or removed.
What you may want to change:

| In 1.5 you | In 2.0 you can |
|---|---|
| Kept `-Properties` values flat (a nested value was dropped with a warning) | Nest them (hashtables, arrays, PSCustomObjects) up to 16 levels |
| Projected `Get-Process` rows yourself before `-Items` | Hand the rows over; they are projected to the `-Columns` (or the first row's properties) as scalars |
| Wrapped long work as `-Action { Start-UICanvasAsync { ... } }` | Write `-Async -Action { ... }`: the button is disabled while it runs and a second click is refused |
| Had no way to stop or list background work | `Start-UICanvasAsync -Name x`, `Get-UICanvasAsync`, `Stop-UICanvasAsync x` |
| Caught every error in an action yourself, or lost it to the log | The first error of an action or a job is toasted; every one is logged under the job's name |

The async contract is the one thing to read if you use `Start-UICanvasAsync` today: the block travels as text to
a fresh runspace, so it sees no variables from the action that started it, no closures and no `$using:`; bake
values in with `[scriptblock]::Create` or read them inside the job with `Get-UICanvasState` / `Get-UICanvasValue`,
and send results back only through `Set-UICanvasState` / `Set-UICanvasValue` / `Set-UICanvasProperty`. That was
already true in 1.5; 2.0 says so and tests it.

If a composite cmdlet's `-Name` (`Add-UICanvasWizardNav`, `Add-UICanvasWorkflow`, `Add-UICanvasScriptCard`)
contains a quote or a line break, 2.0 refuses it: the name is used inside generated code.

### The engine

- The module requires engine 2.0.0 and warns at import when the engine it finds is older, or when it is not the
  signed build (`POSHUI_SKIP_SIGCHECK=1` silences the second warning for a development build).
- The engine still reads a 1.5.3 definition file (unknown keys are ignored, the `*Json` string keys are still
  read in 2.0). A 2.0 definition does not load on a 1.5 engine.
- App mode: an app built with `New-PoshUIApp` on the 2.0 engine hands its definition over in-process and writes
  nothing to `%TEMP%`. Rebuild the app's exe with `New-PoshUIApp` to pick that up; an app exe built from 1.5
  still gets the file hand-off from the 2.0 module.

### Apps and settings

- `.app.json` gained one optional key, `"Trust": "Strict"`. Leave it out unless the app renders island markup or
  files it does not author itself. Strict also refuses a legitimate `xmlns:sys="clr-namespace:System..."` island,
  which is why it is opt-in. `POSHUI_TRUST=strict` in the environment does the same for any launch.
- `POSHUI_SIGNATURE_MODE=Enforce` makes the engine refuse to start unsigned. The default is Warn in release builds
  (a log line) and Disabled in debug builds.

### If you still need a wizard, dashboard or workflow script

Stay on 1.5.3 for that script: its package is unchanged. The Canvas module has had its own wizard pages
(`Add-UICanvasWizardNav`), dashboard cards (`Add-UICanvasMetricCard`, `Add-UICanvasChartCard`,
`Add-UICanvasScriptCard`) and workflow runner (`Add-UICanvasWorkflow`, with `-Engine` for the engine-native
executor with retry, timeouts, skip conditions and reboot-resume) since 1.4; moving a script over is a rewrite of
its page definitions, not of its automation.

---

## PoshWizard 1.x to PoshUI (historical)

PoshWizard was rebranded to **PoshUI** and split into modules; the "Wizard" prefix in cmdlet names became "UI"
(`Add-WizardTextBox` → `Add-UITextBox`), with aliases for the old names. Those cmdlets and aliases shipped with
PoshUI.Wizard, which 2.0 no longer carries: a PoshWizard 1.x script runs on PoshUI 1.5.3, the last release with
that module, and moves to 2.0 as a Canvas script.

## Need Help?

- **GitHub Issues**: [Report a bug](https://github.com/Kanders-II/PoshUI/issues)
- **Discussions**: [Ask a question](https://github.com/Kanders-II/PoshUI/discussions)

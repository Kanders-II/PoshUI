# Key Features

PoshUI lets IT professionals build Windows 11-style interfaces with PowerShell cmdlets. No WPF, XAML or C#
knowledge is required; XAML is optional, for those who want to design pages in it.

## One Module, One Engine

PoshUI is `PoshUI.Canvas`, a Windows PowerShell 5.1 module with 90 cmdlets, and `PoshUI.exe`, the WPF engine
that renders what the module describes. A single `.ps1` is the application: no MVVM, no project
scaffolding, no build step, and no XAML unless you want it ([projects](./canvas/projects.md)).

**Core Capabilities:**
- The full WPF panel set (Grid, VStack, HStack, Wrap, Dock, absolute X/Y) with Card / Panel / Expander / **Tabs**
  / **Viewbox** containers and a **GridSplitter** for resizable panes
- Some 55 control types, plus **menu bars**, charts, reactive state, animation, secondary windows and shortcuts
- **Three app shapes on one page type**: step-by-step forms with gated Back/Next, live pages with cards and
  charts, and an engine-native step runner with per-step retry, timeouts, skip conditions and reboot-resume
- **A background lane on any action**: `-Async` runs a button, shortcut, card or state-watcher action as a
  named job, so a long scan or install never freezes the window
- **Declarative cascading fields** (`-DependsOn` / `-OptionsScript`) and **master/detail grids** (`-OnChange`)
- **Raw XAML escape hatch** for anything the cmdlets don't cover, still drivable from PowerShell
- **Ship it as an app**: `New-PoshUIApp` turns your script into `MyApp.exe` with your icon, an admin prompt if
  it needs one, and Desktop/Start-menu shortcuts ([how to](./agent/11-staging-and-delivery.md#launching))

→ [About Canvas](./canvas/about.md) · [Capability Reference](./Canvas-Reference.md) · [Agent Authoring Guide](./agent/README.md)

---

## Data Goes Over as Objects

The module hands the engine real objects, not strings inside strings:

- A `-Properties` value can be nested: hashtables, arrays and PSCustomObjects up to 16 levels deep (anything
  deeper is left out with a warning).
- `Add-UICanvasDataGrid -Items` takes rows as they come from `Get-Process` or `Import-Csv`; each row is
  projected to the `-Columns` you name (or the first row's properties) as plain values.
- Tree nodes, chart datasets, toolbar and footer links, menu items, `New-UICanvasState`, a secondary window's
  content and a workflow's steps all travel the same way.

```powershell
Add-UICanvasDataGrid -Name procs -Columns Name, Id, CPU `
    -Items (Get-Process | Sort-Object CPU -Descending | Select-Object -First 20)
```

---

## The Async Lane

An `-Action` normally runs in the app's own PowerShell session, one at a time. Add `-Async` and it runs as a
background job named after the control:

- The control is disabled until the job ends; a second start while it runs is refused with a toast.
- The block travels as text to a fresh runspace: no outer variables, no closures, no `$using:`.
- Results come back only through `Set-UICanvasState`, `Set-UICanvasValue` or `Set-UICanvasProperty`.
- Every error is logged under the job's name and the first one is toasted; closing the window stops every job.

```powershell
Add-UICanvasButton 'Collect logs' -Style Accent -Async -Action {
    $zip = Join-Path $env:TEMP 'logs.zip'
    Compress-Archive -Path C:\Logs\* -DestinationPath $zip -Force
    Set-UICanvasValue -Name status -Value "Saved $zip"
}
```

`Start-UICanvasAsync -Name` starts a job from code, `Get-UICanvasAsync` lists the ones running (name, label,
start time, seconds, whether a stop was asked for) and `Stop-UICanvasAsync` asks one to stop.
`Add-UICanvasScriptCard` is built on the same lane. [Runtime](./agent/03-runtime-and-interactivity.md)

---

## Forms, Live Pages and Step Runs

**Step-by-step forms**: multi-page flows with `Add-UICanvasWizardNav`, required fields (`-Require`), a
`-Validate` block that returns the error to show, step indicators and navigation locking.

**Live pages**: metric, status, table and chart cards, `-Refresh` on any value, reactive state binding,
data-driven repeaters, and `Add-UICanvasScriptCard` for a job that streams its output into the card.

**Step runs**: declare steps with `Add-UICanvasWorkflowStep`, then `Add-UICanvasWorkflow -Engine` runs them on
their own runspace with live progress, retry, timeouts, skip conditions and reboot-resume.

```powershell
Add-UICanvasWorkflowStep 'Install updates' -ExpectedSeconds 120 -Retry 1 -Script {
    $wf.WriteOutput('installing...', 'INFO')
    $wf.RequestReboot('Updates need a restart')   # the run resumes after the reboot
}
Add-UICanvasWorkflow -Engine -Name deploy -StateFile 'C:\ProgramData\MyApp\state.json'
```

[Wizards & Workflows](./agent/06-flows-wizard-workflow.md)

---

## Theming

Windows 11-style theming with light and dark modes:

- **Auto, Light, Dark**: `New-PoshUICanvas -Theme` follows Windows or forces a mode
- **Presets and accents**: `Set-UITheme -Preset Slate -Accent Sky` gives a complete look in one line
- **Slot overrides**: change any of the colour slots (background, cards, sidebar, text, inputs, buttons,
  semantic colours, font, corner radius), with separate `-Light` and `-Dark` palettes if you want them
- **Live switching**: the title-bar button and `Set-UICanvasTheme Toggle` switch the whole app in place,
  without a restart and without losing what was typed

```powershell
New-PoshUICanvas -Title 'App' -Theme Dark
Set-UITheme -Preset Slate -Accent Sky -Theme @{ CardBackground = '#10192E' }
```

[Theming](./platform/theming.md) · [Custom Themes](./platform/custom-themes.md)

---

## PNG Icons

Use full-colour PNG, ICO or JPG images wherever an icon or image is taken: buttons, icons, badges, banners,
checkboxes, dropdown items, container backgrounds, the window title and the sidebar header. A named glyph or a
Segoe MDL2 character works in the same places.

```powershell
New-PoshUICanvas -Title 'Fleet' -WindowTitleIcon 'C:\Icons\fleet.png' -SidebarHeaderIcon 'C:\Icons\logo.png'
Add-UICanvasButton 'Deploy' -Icon 'C:\Icons\rocket_3d.png' -Style Accent
```

[Icons](./configuration/icons.md)

---

## Security

- The files the module and the engine exchange live under `%TEMP%\PoshUI` with random names and an ACL that
  names the current user alone; an app built with `New-PoshUIApp` hands its definition over in-process and
  writes nothing there.
- The module warns at import when the engine it would launch is not the signed build; the engine checks its
  own signature at startup.
- A strict trust mode (`POSHUI_TRUST=strict`, or `"Trust": "Strict"` in the app's `.app.json`) refuses XAML
  islands that can reach code and keeps file reads inside the app folder.
- Password values travel DPAPI-protected and arrive as `SecureString`; logs record control names, never values.

[Security](./platform/security.md)

---

## Development Tools

**Verbose output** on any cmdlet:
```powershell
Add-UICanvasDataGrid -Name procs -Items (Get-Process) -Verbose
```

**Engine debugging** with `Show-PoshUICanvas -AppDebug`, and `-Validate` to check the definition without
opening a window.

**CMTrace logging**: `PoshUI.log` in the `logs` folder beside `PoshUI.exe` (normally `PoshUI\bin\logs\`), or
the app's own log folder for an exe made with `New-PoshUIApp`. [Logging](./platform/logging.md)

---

## Platform & Compatibility

**Requirements:**
- Windows 10/11 or Windows Server 2016+ (x64)
- .NET Framework 4.8 (pre-installed on Windows 10+)
- Windows PowerShell 5.1 (included with Windows); PowerShell 7 works for authoring

**Architecture:**
- Built on .NET Framework 4.8
- PowerShell describes the app, WPF renders it
- Zero third-party dependencies
- One engine executable plus one module folder

**Enterprise Ready:**
- Works in restricted environments (air-gapped systems)
- No internet connection required
- Authenticode-signed engine; a strict trust mode for locked-down apps
- Compatible with SCCM/MECM task sequences

---

## Get Started

Ready to build your first PoshUI app?

1. **[Installation](./installation.md)** - Download and install PoshUI
2. **[Get Started Guide](./get-started.md)** - Create your first Canvas app
3. **[About Canvas](./canvas/about.md)** - How it works and what it can do
4. **[Cmdlet Reference](./cmdlet-reference.md)** - Complete PowerShell cmdlet documentation

---

**License:** MIT License  
**Repository:** [github.com/Kanders-II/PoshUI](https://github.com/Kanders-II/PoshUI)

<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="Images/Color%20logo%20-%20no%20background.png">
  <source media="(prefers-color-scheme: light)" srcset="Images/Color%20logo%20with%20background.png">
  <img alt="PoshUI Logo" src="Images/Color%20logo%20-%20no%20background.png">
</picture>

[![Version](https://img.shields.io/badge/version-2.0.0-blue.svg)](https://github.com/Kanders-II/PoshUI/releases)
[![License](https://img.shields.io/badge/license-MIT-green.svg)](LICENSE)
[![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.8-purple.svg)](https://dotnet.microsoft.com/download/dotnet-framework/net48)
[![PowerShell](https://img.shields.io/badge/PowerShell-5.1-blue.svg)](https://docs.microsoft.com/en-us/powershell/)

</div>

---

## Welcome to PoshUI

PoshUI is a PowerShell UI framework that turns your automation scripts into Windows 11-style apps. One module,
PoshUI.Canvas, and one engine, PoshUI.exe: a single `.ps1` lays out an app from nearly 90 cmdlets, and the
engine renders it and runs the script's actions.

**PowerShell is all you need, and XAML is there when you want it.** You can build a whole app without knowing
WPF, XAML or C#. New in 2.0, the Fluent look draws every control the Windows 11 way, and if you prefer to design
in XAML, a project runs your `.xaml` pages with a PowerShell script beside each.

This is my contribution to the PowerShell community, combining the flexibility of PowerShell with the polish of WPF to create something that IT professionals can actually use in their daily work.

**What PoshUI Does:**  
Turn your PowerShell automation into professional free-form apps — guided forms, live status pages, consoles and
tools in one page or many — from familiar PowerShell cmdlets or your own XAML pages, in the Fluent look or a
theme of your own. Ship a script as its own `.exe`; every app works by keyboard and screen reader, and a project
can be sealed with your signature.

**Who It's For:**  
IT professionals, system administrators, and DevOps engineers who want to make their automation accessible to help desk teams, colleagues, and end users who prefer a GUI over a command line.

## See what you can build

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="Docs/public/images/fluent/gallery-surfaces-dark.png">
    <source media="(prefers-color-scheme: light)" srcset="Docs/public/images/fluent/gallery-surfaces-light.png">
    <img src="Docs/public/images/fluent/gallery-surfaces-dark.png" alt="The Fluent look: metric cards, a carousel, expanders, tabs, a chart and a status list on Windows 11 surfaces" width="900">
  </picture>
</p>

*PoshUI 2.0 in the Fluent look: `New-PoshUICanvas -Look Fluent`. It follows light and dark, and your accent colour.*

## 🆕 What's new in 2.0

<table>
  <tr>
    <td width="50%"><img src="Docs/public/images/fluent/gallery-inputs-light.png" alt="Fluent inputs in light mode: text boxes, a password box, number boxes, a slider, dropdowns, check boxes, radio buttons, a toggle and a rating"></td>
    <td width="50%"><img src="Docs/public/images/fluent/gallery-lists-dark.png" alt="Fluent lists in dark mode: a data grid, a tree, a list, a multi-select list and a table card"></td>
  </tr>
  <tr>
    <td align="center"><em>Inputs, light</em></td>
    <td align="center"><em>Lists and data, dark</em></td>
  </tr>
  <tr>
    <td><img src="Docs/public/images/fluent/gallery-feedback-dark.png" alt="Fluent feedback controls in dark mode: progress, banners, badges and toasts"></td>
    <td><img src="Docs/public/images/project/people-dark.png" alt="A project page: a searchable list of people drawn from a XAML template, with a detail card"></td>
  </tr>
  <tr>
    <td align="center"><em>Feedback, dark</em></td>
    <td align="center"><em>A project page: XAML with a script beside it</em></td>
  </tr>
</table>

*New in 2.0, the Fluent look and projects: the first three are `Examples\Canvas-Fluent-Gallery.ps1`, one PowerShell script; the last is the `Examples\Project-Hello` sample.*

- **The Fluent look.** `New-PoshUICanvas -Look Fluent` draws the window, the navigation and every control the
  Windows 11 way: your accent colour, light and dark, Mica, page badges, a status line and Back. It adds a
  carousel with slide transitions. Scripts need no other change.
  → [Theming: the Fluent look](Docs/agent/05-theming.md#the-fluent-look)

- **Projects: XAML pages with a script beside each.** For those who do want to design in XAML:
  `Show-PoshUIProject` runs a folder of `.xaml` pages, and the `.ps1` beside a page says what its named
  elements do. `New-PoshUIProject` writes a starter.
  → [Projects](Docs/canvas/projects.md)

  ```powershell
  # Pages\Home.ps1 - the script beside Pages\Home.xaml
  Register-UIAction Greet {
      Set-UIProperty Greeting Text "Hello, $(Get-UIValue NameBox)."
  }
  ```

- **Keyboard and screen readers.** Tab reaches every control and nothing else, a focus ring shows where you are,
  the arrow keys move through the navigation, Alt+Left goes back, and a screen reader is given names for the
  navigation and title-bar buttons and hears toasts and the status line.
- **One module, one engine.** PoshUI.Canvas is PoshUI. The three modules that rendered through compiled views
  (Wizard, Dashboard, Workflow) left with 2.0, and the engine that carried both worlds is half the size it was.
  Canvas scripts written for 1.5 run unchanged; 1.5.1 was the last release with the old modules.
  → [Migration guide](Docs/changelogs/migration-guide.md)
- **Data goes over as objects.** `-Properties` values may nest, data-grid rows are projected to their columns
  before they leave the script, and an app built with `New-PoshUIApp` hands its definition to the engine
  in-process with nothing written to `%TEMP%`.
- **The async lane, as a contract.** `-Async` on a button, shortcut, panel, card or state watcher runs its action
  as a named background job; `Start-UICanvasAsync -Name`, `Get-UICanvasAsync` and `Stop-UICanvasAsync` manage
  jobs; every error is logged under the job's name and the first is toasted.
  → [Runtime & Interactivity](Docs/agent/03-runtime-and-interactivity.md)
- **Security you can point at.** User-only temp files, escaped generated code, a signed module that starts only
  its signed engine, projects you can seal with your own signature, and an opt-in strict trust that refuses island
  markup that can reach code.
  → [Security / trust model](Docs/Canvas-Reference.md#security--trust-model)
- **Your backend in every action.** `New-PoshUICanvas -Backend .\Ops.ps1` loads your own functions into every
  runspace an action runs in, background jobs included - actions stay a few lines and call your functions by name.
- **Made for VS Code.** Tab completion knows your script: control names, properties, state keys and pages, inside
  action blocks too. `Install-PoshUIVSCode` adds snippets for apps, actions and async jobs.
- **Canvas controls inside XAML islands.** `-Slots` drops Canvas controls into named spots of a XAML layout, and
  `-Bind` ties an island's parts to state.
- Quieter authoring: one warning where there used to be dozens, and a duplicate name is reported only when the
  second control really differs.
- Full notes: [CHANGELOG](CHANGELOG.md) · [download](https://github.com/Kanders-II/PoshUI/releases)

---

## PoshUI.Canvas

**Free-form apps** — lay out anything, anywhere, with no fixed shell: a blank page and nearly 90 cmdlets.

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="Docs/public/images/fluent/gallery-pickers-dark.png">
    <source media="(prefers-color-scheme: light)" srcset="Docs/public/images/fluent/gallery-pickers-light.png">
    <img src="Docs/public/images/fluent/gallery-pickers-dark.png" alt="Fluent pickers: date, time, folder and file boxes, colour swatches, a drop-down button and a link" width="900">
  </picture>
</p>

A single `.ps1` **is** the application — no MVVM, no project scaffolding, no build step, and no XAML unless you
want it ([XAML islands](Docs/canvas/about.md) and [projects](Docs/canvas/projects.md) take yours):

```powershell
Import-Module PoshUI.Canvas
New-PoshUICanvas -Title 'Hello' -Theme Dark
Set-UITheme -Preset Slate -Accent Sky | Out-Null
Add-UICanvasPage -Title 'Home' -Layout VStack
Add-UICanvasTextBox -Name who -Value 'World'
Add-UICanvasButton 'Greet' -Style Accent -Action {
    Show-UICanvasToast -Message ("Hello, " + (Get-UICanvasValue -Name who))
}
Show-PoshUICanvas
```

One page can be a **step-by-step form** (`Add-UICanvasWizardNav` gates each step on its required fields), a
**live status page** (metric cards, charts, data grids, script cards that stream a script's output) or a **run of
steps** (`Add-UICanvasWorkflow`), and most apps mix them — plus tabs, menus, splitters, live reactive state, animation,
secondary windows, and a raw-XAML escape hatch for anything the cmdlets don't cover.

Its **engine-native step runner** (`-Engine`) runs steps on their own runspace, so progress and elapsed time
stay live during a long step, with per-step retry, timeouts, skip conditions and reboot-resume.

**Ship it as an app**: `New-PoshUIApp` turns the script into `MyApp.exe` — a signed copy of PoshUI.exe plus a
small `MyApp.app.json` naming the script, icon, admin requirement, trust level and shortcuts. Users double-click
it or a Start-menu shortcut; no `powershell.exe`, no console window, no re-signing per app.
→ **[Staging & Delivery](Docs/agent/11-staging-and-delivery.md#launching)**

Because it's flat, declarative, single-file and build-free, Canvas is also an unusually good target to develop
for **with an AI assistant** — see the [Agent Authoring Guide](Docs/agent/README.md), a context pack written to
be handed to a model. → **[About Canvas](Docs/canvas/about.md)**

---

## Earlier releases

### 1.5.1: Launchpad, a whole app in half a minute

<p align="center">
  <img src="Images/launchpad.gif" alt="Launchpad, the learning example: a splash screen, pages built from plain scripts, a workflow paused for approval and resumed from the history page, and a live theme switch" width="900">
</p>

*Launchpad, the learning example: a complete PoshUI app, included in the release package as `Examples\Launchpad`.*

Everything in that clip is PowerShell. You don't build a page for each script: Launchpad reads the script's
comment help and `param()` block and builds its page and form for you, and the output streams in as it runs. The workflow stops at an
approval, waits (it would survive closing the app), and picks up again from the history page. The theme switches
live. The scripts inside are stand-ins; the structure is what you take away.
→ [Structuring an App: Building Launchpad](Docs/agent/17-structuring-an-app.md)

- **Learn how a whole app is built.** *(1.5.1)* Launchpad is laid out as a real project, to study and copy: a
  front end that only draws, a back end with no UI in it, pages built from ordinary scripts, workflows that can
  wait for an approval, run history, a check script and tests. → [Guide](Docs/agent/17-structuring-an-app.md)
- **Pictures in your how-tos.** *(1.5.1)* `Add-UICanvasMarkdown` shows the PNGs a markdown file points to, full
  width with a caption, so a how-to can carry the diagram that explains it.
- **Pick several rows.** *(1.5.1)* `Add-UICanvasDataGrid -Properties @{ SelectionMode = 'Multiple' }`, and
  `Get-UICanvasValue` returns every row picked.
- Release notes: [1.5.1](RELEASE_NOTES_v1.5.1.md)

### 1.5.0: ship your script as an app

<p align="center">
  <img src="Images/canvas-showcase.gif" alt="PoshUI Canvas release showcase: animated splash, overview, live charts, motion demos and the themed calendar" width="900">
</p>

*The release showcase: one PowerShell script, included in the release package as `Examples\Showcase-Release.ps1`.*

- **Ship your script as an app.** *(1.5.0)* `New-PoshUIApp` makes `MyApp.exe` with your icon, an admin prompt if
  it needs one, and Desktop/Start-menu shortcuts. Users double-click it: no `.ps1`, no console window, no
  re-signing. → [How to](Docs/agent/11-staging-and-delivery.md#launching)
- **Live light and dark.** *(1.5.0)* The title-bar toggle and `Set-UICanvasTheme Toggle` switch the whole app in
  place, and since 1.5.1 every window's title bar follows the theme too.
- Release notes: [1.5.0](RELEASE_NOTES_v1.5.0.md) · [all downloads](https://github.com/Kanders-II/PoshUI/releases)

---

## Quick Start

### Installation

**Requirements:**
- Windows 10/11 or Windows Server 2016+ (x64)
- .NET Framework 4.8 (pre-installed on Windows 10+)
- Windows PowerShell 5.1 (included with Windows); PowerShell 7 works for authoring

**Download:**
1. Download the latest release from [GitHub Releases](https://github.com/Kanders-II/PoshUI/releases)
2. Extract and unblock files: `Get-ChildItem -Recurse | Unblock-File`

**Or build from source.** This repository holds the source. The PowerShell module runs as it is; the WPF
engine it drives (`PoshUI.exe`) is built from `Launcher\`, which is SDK-style with no third-party packages, so
the .NET SDK alone is enough:

```powershell
git clone https://github.com/Kanders-II/PoshUI.git
cd PoshUI
dotnet build Launcher\Launcher.csproj -c Release
```

The build writes `PoshUI\bin\PoshUI.exe` — where the module already looks for it, so there is nothing to copy
afterwards. See [Building from Source](Docs/development/building-from-source.md). A build you make yourself is
not signed; the module says so once at import (`POSHUI_SKIP_SIGCHECK=1` silences it).

### Simple Example

```powershell
Import-Module .\PoshUI\PoshUI.Canvas\PoshUI.Canvas.psd1

New-PoshUICanvas -Title 'Server Setup' -Theme Auto
Add-UICanvasPage -Title 'Config' -Layout VStack
Add-UICanvasTextBox -Name ServerName -Placeholder 'Server name'
Add-UICanvasDropdown -Name Environment -Choices @('Dev', 'Test', 'Prod')
Add-UICanvasButton 'Configure' -Style Accent -Async -Action {
    # runs as a background job: the window stays live, the button is disabled until it ends
    $server = Get-UICanvasValue -Name ServerName
    $env    = Get-UICanvasValue -Name Environment
    Start-Sleep -Seconds 2                      # your automation logic here
    Show-UICanvasToast -Message "Configured $server in $env" -Severity success
}
Add-UICanvasWizardNav -Require 'ServerName', 'Environment'   # Finish: submits the values

$result = Show-PoshUICanvas
$result.ServerName
```

---

## Key Features

- **Nearly 90 Cmdlets** - Text, numbers, dates, passwords, pickers, dropdowns, lists, grids, trees, tabs, menus, splitters, cards, charts, markdown, images, consoles, and more, in free-form or layout pages
- **Guided Forms, Live Pages and Step Runs in One Page** - Gated step navigation, metric and chart cards, script cards that stream output, and a step runner with progress, retry, timeouts, skip conditions and reboot-resume
- **The Async Lane** - `-Async` runs an action as a named background job; list and stop jobs; every error is logged and toasted *(v2.0)*
- **Data as Objects** - Nested `-Properties`, projected grid rows, an in-process hand-off in app mode *(v2.0)*
- **Ship as an App** - `New-PoshUIApp` makes `MyApp.exe` with your icon, an admin prompt if it needs one, and shortcuts
- **The Fluent Look** - `-Look Fluent`: Windows 11 surfaces, your accent colour, Mica, a carousel, page badges, a status line and Back *(v2.0)*
- **Projects** - `Show-PoshUIProject` runs a folder of XAML pages, each with a PowerShell script beside it *(v2.0)*
- **Keyboard and Screen Readers** - A clean Tab order, focus rings, Alt+Left for Back, spoken names and announcements *(v2.0)*
- **Light/Dark Themes, Live** - Presets, custom palettes for both modes, a title-bar toggle that switches the whole app in place
- **Declarative Cascading Fields** - Dropdown/ListBox options recompute from other fields with no event wiring
- **Reactive State** - `New-UICanvasState`, `-Bind`, `Watch-UICanvasState`
- **Animation & Motion** - `Set-UICanvasAnimate`, transitions, splash pages
- **Raw XAML Escape Hatch** - Splice any WPF control in, name it, and hand it an `-Actions` scriptblock
- **Your Backend in Every Action** - `New-PoshUICanvas -Backend .\Ops.ps1` loads your functions into every runspace an action runs in, background jobs included *(v2.0)*
- **Made for VS Code** - Tab completion of your controls, properties, state keys and pages in any PowerShell editor; `Install-PoshUIVSCode` adds snippets for apps, actions and async jobs *(v2.0)*
- **Authoring Diagnostics** - Unread properties, duplicate names and controls that fail to build are reported by name, never dropped in silence
- **Security Hardened** - User-only temp files, escaped generated code, DPAPI-protected secrets, a signed module that starts only its signed engine, sealed projects (`Protect-PoshUIProject`), and an opt-in strict trust for island markup *(v2.0)*
- **CMTrace Logging** - Enterprise-ready audit trails
- **Per-Monitor V2 DPI** - Stays crisp when moved between monitors with different scaling
- **Zero Dependencies** - No third-party libraries or NuGet packages

---

## Documentation

**Full documentation:** [https://kanders-ii.github.io/PoshUI](https://kanders-ii.github.io/PoshUI)

The complete documentation includes:
- **Canvas Guide** - Design paradigms, app blueprints, visual design, staging and delivery, structuring an app
- **Canvas API** - Architecture, controls, runtime, charts, theming, flows, patterns, the control catalog
- **Cmdlet Reference** - Every cmdlet with examples
- **Platform** - Architecture, security, logging, theming

**Canvas:** [About Canvas](Docs/canvas/about.md) · [Projects](Docs/canvas/projects.md) · [Capability Reference](Docs/Canvas-Reference.md) ·
[Agent Authoring Guide](Docs/agent/README.md) (context pack for building Canvas apps with an AI assistant)

---

## Contributing

PoshUI is my contribution to the PowerShell community. Contributions, feedback, and suggestions from others are welcome!

**How to contribute:**
- Report bugs or request features via [GitHub Issues](https://github.com/Kanders-II/PoshUI/issues)
- Submit pull requests for improvements
- Share your use cases and examples

---

## Icon Attributions

### Microsoft Fluent Emoji

The documentation screenshots use 3D emoji icons from the [Microsoft Fluent Emoji](https://github.com/microsoft/fluentui-emoji) repository. Fluent Emoji is published by Microsoft under the [MIT License](https://github.com/microsoft/fluentui-emoji/blob/main/LICENSE). These high-quality 3D rendered PNG icons are ideal for use with PoshUI's `-IconPath` parameter.

---

## License

MIT License - See [LICENSE](LICENSE) file for details.

**Maintained by [Kanders-II](https://github.com/Kanders-II)**

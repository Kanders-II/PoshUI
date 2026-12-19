# About

Build real Windows apps from plain PowerShell, the PowerShell way.

![The Fluent look in dark mode: metric cards, a carousel, expanders, tabs, a chart and a status list](/images/fluent/gallery-surfaces-dark.png)

*PoshUI 2.0 in the Fluent look: `New-PoshUICanvas -Look Fluent` draws the window, the navigation and every control
the Windows 11 way, in light and dark, with your accent colour. [Theming](./agent/05-theming.md#the-fluent-look)*

PoshUI lets IT professionals create Windows 11-style interfaces with familiar PowerShell cmdlets. **PowerShell is
all you need, and XAML is there when you want it**: no WPF, XAML or C# knowledge is required, and a
[project](./canvas/projects.md) runs your own `.xaml` pages with a script beside each. One module,
`PoshUI.Canvas`, describes the app; one engine, `PoshUI.exe`, draws it.

## What's new in 2.0

| | |
|---|---|
| ![Fluent inputs in light mode](/images/fluent/gallery-inputs-light.png) | ![Fluent lists and data in dark mode](/images/fluent/gallery-lists-dark.png) |
| *Inputs, light* | *Lists and data, dark* |
| ![Fluent feedback controls in dark mode](/images/fluent/gallery-feedback-dark.png) | ![A project page with a searchable list](/images/project/people-dark.png) |
| *Feedback, dark* | *[A project page](./canvas/projects.md): XAML with a script beside it* |

- **The Fluent look.** `New-PoshUICanvas -Look Fluent` draws the window, the navigation and every control the
  Windows 11 way, and adds a carousel. [Theming](./agent/05-theming.md#the-fluent-look)
- **Projects.** `Show-PoshUIProject` runs a folder of XAML pages, each with a script beside it.
  [Projects](./canvas/projects.md)
- **One module.** PoshUI is now `PoshUI.Canvas` plus the engine. The Wizard, Dashboard and Workflow modules are
  gone; Canvas builds forms, live pages and multi-step runs on one page type. 1.5.3 is the last release that
  carries them and its package stays available on the [releases page](https://github.com/Kanders-II/PoshUI/releases).
- **Data travels as objects.** A `-Properties` value can be nested (hashtables, arrays, objects), a data grid
  takes `Get-Process` or `Import-Csv` rows as they are, and tree nodes, chart series, menus and workflow steps
  all cross to the engine without string tricks.
- **A background lane on any action.** `-Async` on a button, shortcut, card or state watcher runs the action as
  a named background job: the control is disabled until it ends, errors are toasted and logged, and
  `Get-UICanvasAsync` / `Stop-UICanvasAsync` let you see and stop it. [Runtime](./agent/03-runtime-and-interactivity.md)
- **Tighter security.** The files the module and engine exchange are readable by the current user alone; the
  module warns when the engine is not the signed build; a strict trust mode refuses XAML that can reach code.
  [Security](./platform/security.md)

See the [changelog](./changelogs/changelog.md) for everything else.

## One module, one engine

**Free-form apps.** Canvas gives you a blank page and 90 cmdlets. A single `.ps1` **is** the application: no
MVVM, no project scaffolding, no build step, and no XAML unless you want it.

![Fluent pickers in light mode](/images/fluent/gallery-pickers-light.png)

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

- [About Canvas](./canvas/about.md) - what it is, how it works, and how to use it
- [Capability Reference](./Canvas-Reference.md) - every control and runtime cmdlet
- [Agent Authoring Guide](./agent/README.md) - context pack for building Canvas apps with an AI assistant
- [Animation & Motion](./agent/16-animation-and-motion.md) - engine motion, XAML-island Storyboards, and how to verify them
- Step-by-step forms with gated Back/Next, live pages with cards and charts, and an engine-native step runner with
  retry, timeouts, skip conditions and reboot-resume
- Tabs, menus, splitters, cascading fields, master/detail grids, charts and reactive state
- `New-PoshUIApp` turns the script into `MyApp.exe` with your icon and shortcuts, no console window

## Earlier releases

### 1.5.1: Launchpad, a whole app in half a minute

![Launchpad, the learning example: a splash screen, pages built from plain scripts, a workflow paused for approval and resumed from the history page, and a live switch to the light theme](/launchpad/launchpad.gif)

*Launchpad, the learning example: a complete PoshUI app in half a minute. Every page is built from plain
PowerShell scripts; the scripts inside are stand-ins, and the structure is what you take away.
[See how it's built](./agent/17-structuring-an-app.md).*

### 1.5.0: ship your script as an app

![PoshUI Canvas release showcase: animated splash, overview, live charts, motion demos and the themed calendar](/canvas-showcase.gif)

*The Canvas showcase: one PowerShell script, included in the [release package](https://github.com/Kanders-II/PoshUI/releases) as `Examples\Showcase-Release.ps1`.*

## Platform

Built on .NET Framework 4.8: PowerShell describes the app, WPF renders it.

- [Windows PowerShell 5.1 Support](./system-requirements.md)
- [Windows 10/11 & Server 2016+](./system-requirements.md)
- [Light/Dark Theme Support](./platform/theming.md) with a live switch
- [Custom Themes](./platform/custom-themes.md)
- [PNG Icon Support](./configuration/icons.md)
- [CMTrace-Compatible Logging](./platform/logging.md)
- [No External Dependencies](./installation.md)

## Community

Join the PoshUI community and contribute to the project.

- [GitHub Repository](https://github.com/Kanders-II/PoshUI)
- [Issue Tracker](https://github.com/Kanders-II/PoshUI/issues)
- [Discussions](https://github.com/Kanders-II/PoshUI/discussions)

## Licensing

PoshUI is open source under the MIT License.

[View License](./licensing.md)

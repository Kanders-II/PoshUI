# Get Started

Get up and running with PoshUI in minutes.

## System Requirements

- Windows 10/11 or Windows Server 2016+ (x64)
- .NET Framework 4.8 (pre-installed on Windows 10+)
- Windows PowerShell 5.1 (included with Windows)

## Install PoshUI

Download the latest release or build from source.

::: code-group

```powershell [Download Release]
# Download from GitHub Releases
# https://github.com/Kanders-II/PoshUI/releases

# Extract and unblock
Get-ChildItem -Recurse | Unblock-File
```

```powershell [Build from Source]
# Clone the repository
git clone https://github.com/Kanders-II/PoshUI.git
cd PoshUI

# Build the engine
dotnet build Launcher\Launcher.csproj -c Release   # -> PoshUI\bin\PoshUI.exe
```

:::

The extracted folder holds `bin\` (the engine), `PoshUI.Canvas\` (the module) and `Examples\`. Keep them
together: the module finds the engine in `bin\`.

## Create Your First Canvas App

Canvas is the free-form module: no fixed shell, and the script *is* the application.

```powershell
# Import the Canvas module
Import-Module .\PoshUI\PoshUI.Canvas\PoshUI.Canvas.psd1 -Force

New-PoshUICanvas -Title 'My First Canvas App' -Theme Dark -Width 640 -Height 420
Set-UITheme -Preset Slate -Accent Sky | Out-Null    # gives Accent buttons their colour
Add-UICanvasPage -Title 'Home' -Layout VStack

Add-UICanvasLabel 'What is your name?' -FontSize 18 -FontWeight Bold
Add-UICanvasTextBox -Name who -Value 'World'
Add-UICanvasButton 'Greet' -Style Accent -Action {
    Show-UICanvasToast -Message ("Hello, " + (Get-UICanvasValue -Name who)) -Severity success
}

Show-PoshUICanvas
```

::: tip Save as UTF-8 **with BOM**
If your script contains any non-ASCII character (—, ●, emoji, accents), save it as UTF-8 **with** a BOM.
Windows PowerShell 5.1 misreads UTF-8 without one and the app breaks.
:::

More: [About Canvas](./canvas/about.md) · [Capability Reference](./Canvas-Reference.md) ·
runnable demos in `PoshUI\Examples\Canvas-*.ps1`

### Keep the window live

An `-Action` runs in the app's own PowerShell session, so a slow one makes the window wait. Add `-Async` to run
it as a background job instead: the button is disabled until the job ends, and the result comes back through
`Set-UICanvasValue` or `Set-UICanvasState`.

```powershell
Add-UICanvasLabel -Name status -Label 'Idle'
Add-UICanvasButton 'Scan' -Style Accent -Async -Action {
    $count = (Get-ChildItem C:\Windows -Recurse -ErrorAction SilentlyContinue | Measure-Object).Count
    Set-UICanvasValue -Name status -Value "$count files"
}
```

The block runs in a fresh runspace, so it cannot see variables from the script around it; read the app's
controls and state inside it, and write results back the same way. [Runtime](./agent/03-runtime-and-interactivity.md)

### Ship it as an app

Users shouldn't have to run a `.ps1`. Put a `MyApp.app.json` beside the script and let `New-PoshUIApp` make
`MyApp.exe`, a copy of the signed `PoshUI.exe` that runs your script with no console window:

```json
{ "Name": "My App", "Script": "MyApp.ps1", "Icon": "myapp.png",
  "Shortcuts": [ { "Location": "Desktop", "Name": "My App" } ] }
```

```powershell
New-PoshUIApp -Config .\MyApp.app.json -Destination .
.\MyApp.exe --create-shortcuts      # optional: a desktop shortcut with your icon
```

The release zip has a ready-made one in `Examples\App-Launcher\`. Full guide:
[Staging & Delivery](./agent/11-staging-and-delivery.md#launching).

### Structure a bigger app

When the app grows, or other admins add to it, split it into a front end, a back end and content folders.
`Examples\Launchpad\` in the release zip is a learning example laid out that way, to study and copy:
[Structuring an App](./agent/17-structuring-an-app.md).

## Next Steps

- [Design Paradigms](./agent/00-design-paradigms.md) - pick the shape of the app before writing it
- [Controls Reference](./agent/02-controls-reference.md) - every input and display control
- [Runtime & Interactivity](./agent/03-runtime-and-interactivity.md) - actions, state, the async lane
- [Wizards & Workflows](./agent/06-flows-wizard-workflow.md) - guided flows and the engine-native runner
- [Theming](./agent/05-theming.md) - presets, slots and the live light/dark switch
- [Cmdlet Reference](./cmdlet-reference.md) - every cmdlet with its parameters

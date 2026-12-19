# Installation

PoshUI is portable. It does not need an installer and runs from any folder.

## Download

Download the latest version from the [GitHub Releases](https://github.com/Kanders-II/PoshUI/releases) page.

1. Download `PoshUI.v2.0.0.zip` (or the latest `PoshUI.v<version>.zip`). `bin\PoshUI.exe` inside it is Authenticode-signed.
2. Right-click the ZIP file and select **Properties**.
3. Check the **Unblock** box and click **OK**.
4. Extract it anywhere you like, for example `C:\Tools`. You get one folder, `PoshUI v2.0.0\`, holding `bin\` (the
   engine), `PoshUI.Canvas\` (the module) and `Examples\` side by side. Keep them together: the module finds the
   engine in `bin\`.

::: tip Still need the Wizard, Dashboard or Workflow module?
2.0 ships Canvas only. 1.5.1 is the last release that carries the three legacy modules, and its package stays
available on the releases page.
:::

## Build from Source

All you need is the [.NET SDK](https://dotnet.microsoft.com/download) (it builds the .NET Framework 4.8 engine).

```powershell
git clone https://github.com/Kanders-II/PoshUI.git
cd PoshUI
dotnet build Launcher\Launcher.csproj -c Release
```

Prefer Visual Studio? Open `WizardFramework.sln`, choose **Release**, and build the solution.

The build writes `PoshUI\bin\PoshUI.exe`, which is where the module looks for it - no copying needed. A build
you made yourself is not signed, so the module warns about it at import; set `POSHUI_SKIP_SIGCHECK=1` in the
environment to silence the warning while you develop.

## Verification

To verify the installation, import the module and list its cmdlets:

```powershell
# From the extracted folder; in a clone of the repo it's .\PoshUI\PoshUI.Canvas\...
Import-Module ".\PoshUI v2.0.0\PoshUI.Canvas\PoshUI.Canvas.psd1" -Force

# Check for cmdlets
Get-Command -Module PoshUI.Canvas
```

The module checks at import that the engine in `bin\` is version 2.0.0 or newer and warns if it is older.

## Module Path

To import the module by name instead of by path, add the extracted folder to `$env:PSModulePath`. Don't copy
the module folder out on its own: it needs `bin\PoshUI.exe` beside it.

```powershell
# for this session; add the line to your PowerShell profile to keep it
$env:PSModulePath = "C:\Tools\PoshUI v2.0.0;$env:PSModulePath"

Import-Module PoshUI.Canvas
```

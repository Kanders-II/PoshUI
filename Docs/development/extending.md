# Extending PoshUI

A Canvas control has two halves: a cmdlet in the module that describes it, and a case in the engine's control
factory that builds it. This guide covers both.

## Adding a cmdlet

Add the function to `PoshUI.Canvas\Public\Controls\CanvasControls.ps1` (or a composite to `Public\Flow.ps1`):

```powershell
function Add-UICanvasRating {
    [CmdletBinding()]
    param([string]$Name, [int]$Stars = 5, [object]$Value,
        [double]$X, [double]$Y, [double]$Width, [double]$Height, [int]$ZIndex,
        [scriptblock]$OnChange, [string]$Tooltip, [bool]$Visible, [bool]$Enabled, [hashtable]$Properties)
    $props = @{ Stars = $Stars }
    _AddCanvasControl -Type 'Rating' -Bound $PSBoundParameters -Props $props
}
```

- Fold your own options into the bag and make **one** call to `_AddCanvasControl`. It reads the common
  parameters (Name, Value, X, Y, Width, Height, Action, Async, OnChange, Tooltip, Visible, Enabled, Properties,
  Refresh, Bind) straight from `$PSBoundParameters`.
- Hand data over as objects: hashtables, arrays and PSCustomObjects nest up to 16 levels.
- Export the name from both `PoshUI.Canvas.psd1` and `PoshUI.Canvas.psm1`.
- If the cmdlet generates code from a value (a page name, a caption), escape it with `_Esc` so it stays one
  string constant.

## Building it in the engine

Add a case for the type to `Launcher\Controls\CanvasControlFactory.cs`:

1. **Build the element** from the control's definition. Read properties with the factory's accessors (`P`, `PStr`,
   `Items`, `Dict`), which record each key as read, so an unused key is reported by name.
2. **Wire the value**: set `GetValue` / `SetValue` on the `CanvasControl` so `Get-`/`Set-UICanvasValue` work.
3. **Raise events**: call `onEvent(name, "Clicked")` or `onEvent(name, "ValueChanged")`. The bridge runs the
   control's `Action` or `OnChange`, on the gate or, with `-Async`, as a background job.
4. **Use the theme**: take brushes from `CanvasTheme` so the control follows a live light/dark switch.

Rebuild with `dotnet build Launcher\Launcher.csproj -c Release`.

## Without changing the engine

`Add-UICanvasXaml` splices any WPF markup into a page; name its parts and give them `-Actions`, and they behave
like controls the cmdlets cover. At strict trust, markup that can reach code (`x:Code`, `ObjectDataProvider`,
`clr-namespace:`, `x:FactoryMethod`, `x:Static`) is refused.

## Best practices for extensions

- **No external dependencies**: no third-party DLLs or NuGet packages.
- **Keep the look**: follow the existing styles and theme keys (Windows 11 look).
- **Test both halves**: a Pester case for the cmdlet's output, an engine check for what the factory builds.
- **Document it**: update the docs under `Docs\` when you add a capability.

Next: [Contributing](./contributing.md)

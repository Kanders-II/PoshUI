# 01 — Architecture & the Authoring Model

## What it is
- **Authoring** happens in **Windows PowerShell 5.1**: you call `Add-UICanvas*` cmdlets which build an
  in-memory **definition** (a tree of pages → controls). `Show-PoshUICanvas` serializes that definition to a
  temp `.json` and launches the **WPF engine** (`PoshUI.exe`) to render it.
- The engine hosts a single **in-process Windows PowerShell runspace** (the "bridge"). Your `-Action` /
  `-OnChange` scriptblocks run there, full-privilege, in the same process as the UI. UI mutations they request
  are marshaled onto the WPF dispatcher thread.
- Module: `PoshUI.Canvas` (ModuleVersion 1.5.3). It checks the engine is **≥ 1.5.3** at import.

## The authoring lifecycle (always this order)
```powershell
Import-Module .\PoshUI\PoshUI.Canvas\PoshUI.Canvas.psd1 -Force   # 1. load the module
New-PoshUICanvas -Title 'App' -Theme Dark | Out-Null              # 2. create the canvas (+ first page)
Set-UITheme -Preset Slate -Accent Sky | Out-Null                 # 3. (optional) theme
Add-UICanvasPage -Title 'Home' -Layout VStack | Out-Null         # 4. configure the page(s)
Add-UICanvasLabel 'Hi'                                            # 5. add controls
# ... more controls ...
Show-PoshUICanvas | Out-Null                                     # 6. render & block until closed
```
`Show-PoshUICanvas` returns the collected control values once the window closes (see §Submitting).

## `New-PoshUICanvas`
```
New-PoshUICanvas -Title <string> [-Description <string>]
  [-Theme Light|Dark|Auto]                 # base theme mode (default Auto)
  [-Look Classic|Fluent]                   # how the window is drawn (default Classic)
  [-Navigation None|Sidebar|Compact|Top]   # multi-page chrome (default None)
  [-SidebarHeaderText <s>] [-SidebarHeaderIcon <s>]
  [-WindowTitleIcon <s>] [-WindowTitleText <s>] [-AllowCancel <bool>]
  [-HideTitleBar]                           # no system title bar: draw your own top bar
  [-Width <d>] [-Height <d>] [-MinWidth <d>] [-MinHeight <d>]
```
- Auto-creates an initial page; your first `Add-UICanvasPage` **reuses** it.
- `-WindowTitleIcon` also sets the taskbar icon (PNG path).
- `-HideTitleBar` removes the caption. The window keeps a 32 px drag strip at the top; a custom top bar there
  must mark its buttons `shell:WindowChrome.IsHitTestVisibleInChrome="True"` (in an `Add-UICanvasXaml` island)
  or they won't receive clicks.
- `-Navigation None` = single-page / free dashboard. `Sidebar`/`Top`/`Compact` add nav chrome for multi-page.
- `-Look Fluent` draws the window, the navigation and every control the Windows 11 way, in light and dark,
  with the Windows accent colour. Nothing else in the script changes. See
  [05](05-theming.md#the-fluent-look).

## Pages — `Add-UICanvasPage`
```
Add-UICanvasPage -Title <string> [-Description <s>] [-Icon <s>]
  [-Layout Canvas|Dock|Grid|Stack|VStack|HStack|Wrap]
  [-Columns <int>] [-ColumnWidths <s>] [-Spacing <double>] [-Padding <string>]
  [-Hidden] [-Parent <page title>]         # a detail page, kept out of the navigation
```
A page is a screen. Each page has a **layout root** that decides how its direct children are arranged:

| Layout | Behavior |
|--------|----------|
| `Canvas` (default) | **Absolute** positioning — every control needs `-X`/`-Y` (and usually `-Width`/`-Height`). |
| `VStack` | Vertical stack, top→bottom. Most common for forms/dashboards. |
| `HStack` | Horizontal stack, left→right. |
| `Stack` | Alias of VStack. |
| `Grid` | Uniform/`-ColumnWidths` grid; set `-Columns N`. Children flow across columns. |
| `Wrap` | Left→right, wrapping to the next line when full. |
| `Dock` | Dock children to edges (used for app shells: a nav rail docked left, content filling). |

- **`-Spacing`** = gap between children (stack/grid/wrap). **`-Columns`** = column count for Grid.
- ⚠️ Avoid `-Padding` on the page with stack layouts (can blank the page). Use a child `Margin` instead.
- **`-Hidden`** keeps a page out of the navigation pane or top bar: a detail page you open with
  `Show-UICanvasPage '<title>'`. **`-Parent '<page title>'`** names the page whose navigation item stays
  selected while the hidden page is on show.
  ```powershell
  Add-UICanvasPage -Title 'Servers' -Icon 'E7F4' -Layout VStack | Out-Null
  Add-UICanvasButton 'Open web-01' -Action { Show-UICanvasPage 'Server details' }
  Add-UICanvasPage -Title 'Server details' -Hidden -Parent 'Servers' -Layout VStack | Out-Null
  Add-UICanvasButton 'Back' -Action { Show-UICanvasPage -Back }
  ```

## Containers (nest controls)
Containers group and lay out child controls via a **`-Children { }`** scriptblock. Inside the block you call
more `Add-UICanvas*` cmdlets; they attach to the container instead of the page.

```powershell
Add-UICanvasCard -Layout VStack -Spacing 12 -Padding 18 -Children {
    Add-UICanvasLabel 'Card title' -FontWeight Bold
    Add-UICanvasPanel -Layout HStack -Spacing 8 -Children {
        Add-UICanvasButton 'OK'  -Style Accent
        Add-UICanvasButton 'No'  -Style Secondary
    }
}
```
- **`Add-UICanvasCard`** — a surfaced card (background + rounded corners + padding). Same layout params as a page.
- **`Add-UICanvasPanel`** — a transparent layout container (use `-Card` to give it a card surface). Same layout params.
- **`Add-UICanvasExpander -Label '...' [-IsExpanded $true]`** — a collapsible section with a `-Children` body.

Both Card and Panel accept: `-Layout`, `-Columns`, `-ColumnWidths`, `-Spacing`, `-Padding`, `-Background`,
`-CornerRadius`, plus the universal `-Name`/`-X`/`-Y`/`-Width`/`-Height`/`-ZIndex`/`-Properties`.

### Card and panel backgrounds
A card or panel can carry a gradient or a picture behind its content. These are `-Properties` keys:

| Key | Effect |
|-----|--------|
| `GradientFrom`, `GradientTo` | A two-colour gradient background. Both are needed. Hex, or a theme key in braces ([05](05-theming.md#theme-keys-as-colours)). |
| `GradientAngle` | Degrees: `0` = left to right, `90` = top to bottom. Default `45` (corner to corner). |
| `BackgroundImage` | A picture behind the content. `BackgroundStretch` sets how it scales (default `UniformToFill`). |
| `BackgroundOpacity` | `0`..`1`. Below `1` the picture is laid over the card's own colour or gradient, so it reads as a faded picture on the card and the page does not show through. |
| `ClipContent` | `$true` cuts the content to the rounded corners. Use it with `-Padding 0` when a picture runs to the edge of a rounded card. |

```powershell
# a gradient banner
Add-UICanvasCard -Layout VStack -Padding 32 -Properties @{
    CornerRadius = 20; GradientFrom = '#4F46E5'; GradientTo = '#C026D3'; GradientAngle = 0
} -Children { Add-UICanvasLabel 'Release 4.2 is out' -FontSize 28 -FontWeight SemiBold -Foreground '#FFFFFF' }

# a faded picture over the card colour
Add-UICanvasCard -Layout VStack -Padding 24 -Properties @{
    BackgroundImage = 'C:\assets\hero.png'; BackgroundOpacity = 0.25; CornerRadius = 16
} -Children { Add-UICanvasLabel 'Quarterly review' -FontSize 22 }

# a picture that runs to the card's rounded edge
Add-UICanvasCard -Layout Grid -ColumnWidths '300,*' -Padding 0 -Properties @{ CornerRadius = 16; ClipContent = $true } -Children {
    Add-UICanvasImage -Source 'C:\assets\hero.png' -Height 240 -Properties @{ Stretch = 'UniformToFill' }
    Add-UICanvasLabel 'Text beside the picture' -Properties @{ Margin = '28'; VAlign = 'Center' }
}
```

![A card with a gradient background](/images/fluent/carousel-slide-gradient.png)

![A card whose picture is cut to its rounded corners](/images/fluent/carousel-slide-clipped.png)

On a plain panel (no `-Card`) the gradient and the picture work the same way; give it a `CornerRadius` if the
corners should be round.

> ⚠️ **`$Name` shadowing:** container cmdlets declare a `-Name` parameter, so a *function-local* `$Name` you
> defined outside is shadowed to empty **inside** the `-Children` block. Alias before the block:
> `$wfName = $Name` then use `$wfName`. The same applies to `$Width`, `$Value`, etc.

## Universal parameters (on nearly every control)
| Param | Meaning |
|-------|---------|
| `-Name <string>` | Handle for runtime get/set. Give one to anything you'll read or mutate. |
| `-X -Y` | Absolute position (only used under a `Canvas` layout root). |
| `-Width -Height` | Explicit size (optional under stack/grid; required-ish under Canvas). |
| `-ZIndex <int>` | Stacking order under Canvas layout. |
| `-Tooltip <string>` | Hover tooltip (themed dark popup). |
| `-Visible <bool>` `-Enabled <bool>` | Initial visibility / enabled state. |
| `-Refresh <int>` | Seconds; re-evaluates a scriptblock `-Label`/`-Value` on a timer (live values). |
| `-Properties <hashtable>` | Extra rendering options (see below). |

## The `-Properties` bag
A hashtable of extra, lower-level rendering options passed straight to the renderer. Common keys:

| Key | Type / values | Effect |
|-----|---------------|--------|
| `Margin` | `'L,T,R,B'` or `'all'` | Outer margin, e.g. `'0,8,0,0'`. |
| `VAlign` / `VerticalAlignment` | `Top\|Center\|Bottom\|Stretch` | Vertical alignment in its slot. |
| `HAlign` / `HorizontalAlignment` | `Left\|Center\|Right\|Stretch` | Horizontal alignment. |
| `CornerRadius` | number | Rounded corners (cards/panels/buttons). |
| `Background` | hex | Background color. |
| `HoverBackground` | hex | Background on mouse-over (cards). Captures the brush at build time — do **not** combine with a runtime `Background` swap, or mouse-out restores the stale colour. |
| `HoverScale` | number, e.g. `1.04` | Animated centred zoom on mouse-over (cards/panels). Composes with a runtime `Background` swap and with `Stagger`. |
| `HoverScaleMs` | ms (number, default 140) | Duration of the `HoverScale` ease. |
| `BackgroundImage` | path | Raster background for a container. |
| `BackgroundStretch` | `Uniform\|UniformToFill\|Fill\|None` | How the background image scales. |
| `BackgroundOpacity` | 0..1 | Background image opacity. Below 1 the picture sits over the card's colour or gradient. |
| `GradientFrom` / `GradientTo` / `GradientAngle` | colour, colour, degrees | Gradient background on a card or panel (see Containers above). |
| `ClipContent` | `$true` | Cut a card's or panel's content to its rounded corners. |
| `TextTrimming` | `CharacterEllipsis\|WordEllipsis` | On a label: text that does not fit ends in an ellipsis. Pair with `TextWrapping = 'NoWrap'` for one line. |
| `Stagger` | ms (number) | On a container: children fade/slide in, staggered by N ms each. |
| `Scroll` | `$true` | Wrap a container's content in an auto-hiding scroll viewer. |
| `ContentAlign` | `Left\|Center\|Right` | Button content alignment. |
| `Layout` | layout name | Force a layout on a card created via a card cmdlet that lacks `-Layout`. |

Example:
```powershell
Add-UICanvasCard -Layout VStack -Spacing 10 -Properties @{
    Margin = '0,12,0,0'; CornerRadius = 10; HoverBackground = '#1A2236'
    BackgroundImage = 'C:\assets\bg.png'; BackgroundStretch = 'UniformToFill'; BackgroundOpacity = 0.5
    Stagger = 60
} -Children { ... }
```

## Images & icons
- **PNG/JPG** are supported everywhere an image or icon is taken: `Add-UICanvasImage -Source <path>`,
  button `-Icon <path>`, `Add-UICanvasIcon <path>`, badge/banner/checkbox `-Icon <path>`, dropdown/listbox
  `-ItemIcons @(<path>,...)`, container `BackgroundImage`.
- An **icon** value can be a **PNG path** OR a **named glyph** (e.g. `'play'`, `'shield'`) OR a Segoe MDL2
  glyph character. Local image paths render at natural size (capped); markdown images fall back to alt text if
  the path fails.

## Anchoring & responsiveness
- Under **Canvas** layout, controls are absolutely placed (`-X/-Y/-Width/-Height`) and you manage layout
  yourself. Best for pixel-perfect or fixed designs.
- Under **VStack/HStack/Grid/Wrap/Dock**, the engine reflows children responsively when the window resizes —
  prefer these for anything that should adapt. Mix containers to build complex layouts (e.g. a `Dock` page with
  a left nav `Panel` and a `VStack` content `Panel` filling the rest).

## Submitting & return values
- Controls with a `-Name` contribute their current value to the result set.
- `Submit-UICanvas` (call from an action) closes the window and finalizes the result.
- `Show-PoshUICanvas` returns that result hashtable to the authoring script after the window closes:
  ```powershell
  $result = Show-PoshUICanvas
  $result.userName   # value of the control named 'userName'
  ```
- `Show-PoshUICanvas -NoWait` launches without blocking; `-AppDebug` enables verbose engine logging.

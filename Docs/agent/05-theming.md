# 05 — Theming

`Set-UITheme` applies colors/typography to the current canvas. Call it **after `New-PoshUICanvas`** and before
(or interleaved with) adding controls.

```
Set-UITheme [-Theme <hashtable>] [-Light <hashtable>] [-Dark <hashtable>]
  [-Preset Dark|Light|Midnight|Slate]
  [-Accent Indigo|Emerald|Sky|Amber|Rose|Violet|Cyan|Orange]
  [-Mode Light|Dark|Auto]
```

## One-call presets (recommended)
```powershell
Set-UITheme -Preset Slate -Accent Sky        # a complete look in one line
```
- **`-Preset`** applies a curated full palette and sets the base mode:
  - `Dark` — deep indigo/navy (the default look).
  - `Midnight` — near-black blue.
  - `Slate` — slate gray-blue.
  - `Light` — light surfaces, dark text.
- **`-Accent`** recolors just the accent (buttons, highlights): `Indigo|Emerald|Sky|Amber|Rose|Violet|Cyan|Orange`.
- Compose order: **preset → accent → explicit `-Theme` slots** (explicit slots always win):
  ```powershell
  Set-UITheme -Preset Slate -Accent Sky -Theme @{ CardBackground = '#10192E' }
  ```

## Slot overrides (full control)
Pass a hashtable of `slot = '#hex'`. Recognized slots:

| Slot | Themes |
|------|--------|
| `AccentColor` | primary brand / buttons / highlights (also `AccentLight`, `AccentDark`) |
| `Background` | app/window background |
| `ContentBackground` | content area background |
| `CardBackground` | cards, chart cards |
| `TitleBarBackground` / `TitleBarText` | the main window's title bar |
| `BorderColor` | borders/dividers |
| `TextPrimary` | headings/body text |
| `TextSecondary` | muted/secondary text |
| `ButtonBackground` / `ButtonForeground` | standard buttons |
| `InputBackground` / `InputBorder` | text inputs |
| `SidebarBackground` / `SidebarText` / `SidebarHighlight` | nav rail |
| `SuccessColor` / `WarningColor` / `ErrorColor` | semantic success / warning / error colours |
| `FontFamily` | base font (non-color slot) |
| `CornerRadius` | default corner radius (number, non-color slot) |

Secondary windows (`New-UICanvasWindow`) theme their own title bar: dark in a dark theme, and on Windows 11
the `ContentBackground` and body text colours. Their `-TitleBarColor` / `-TitleBarText` override that.

```powershell
Set-UITheme @{
    AccentColor = '#6366F1'; Background = '#0A0E1A'; ContentBackground = '#0A0E1A'
    CardBackground = '#141A2E'; TitleBarBackground = '#0A0E1A'; BorderColor = '#243049'
    TextPrimary = '#E5E9F5'; TextSecondary = '#94A3B8'
}
```

## Per-mode overrides
Provide light/dark variants; the active mode picks one:
```powershell
Set-UITheme -Mode Auto -Light @{ Background = '#F4F6FB'; TextPrimary = '#1E2433' } `
                       -Dark  @{ Background = '#0A0E1A'; TextPrimary = '#E5E9F5' }
```

## Switching light/dark while the app runs
The window switches **in place** - nothing restarts, nothing typed is lost, and it works mid-run. Every control
already on screen recolours, including colours from the theme slots above.

```powershell
Add-UICanvasButton -Name btnTheme '◐' -Style Subtle -Tooltip 'Switch between light and dark' -Action {
    $now = Set-UICanvasTheme Toggle      # Light | Dark | Toggle; returns the mode now in force
}
$mode = Get-UICanvasTheme                # 'Light' or 'Dark'
```
The window's own title bar has the same toggle; a chromeless app (`-HideTitleBar`) supplies its own as above.
To remember the choice between launches, save `$now` somewhere the next launch reads and pass it to
`New-PoshUICanvas -Theme`.

## Colour maps - when you set colours yourself
Slots cover what PoshUI styles. Colours **you** put on controls (`-Background '#0D1420'`,
`Set-UICanvasProperty x Foreground '#F87171'`, `GradientFrom`, `Glow`) are written for one mode. A colour map
says what each becomes in the other mode, and PoshUI swaps them on every switch - in both directions, for
controls already on screen and for colours an action sets later:

```powershell
Set-UITheme -Dark  @{ Background = '#0A0E14'; CardBackground = '#0D1420'; TextPrimary = '#E2E8F0' } `
            -Light @{ Background = '#B6BBC6'; CardBackground = '#CDD0D9'; TextPrimary = '#0B1430' } `
            -ColorMap @{ '#0D1420' = '#CDD0D9'; '#E2E8F0' = '#0B1430'; '#F87171' = '#7A1515' } `
            -ColorMapMode Light       # the mode the map translates INTO (default Light: page authored dark)
```
- Author the page **once**, in one palette; list every colour it uses in the map (a colour missing from the map
  simply keeps its authored value in the other mode).
- **Glows** are hidden in the mapped mode by default - a glow needs a dark surface, and on a pale one it smudges
  the text. `-KeepGlow` keeps them, recoloured through the map, for a mapped palette that is still dark.
- Raw XAML (`Add-UICanvasXaml`) is not reached by the map; use theme resources in it
  (`{DynamicResource CardBackgroundBrush}`) so it follows the switch.
- Pick light-mode text colours for at least 4.5:1 contrast against the light page *and* cards - easy to miss
  when a dark design's pale text is mapped one-for-one.

## The Fluent look
`New-PoshUICanvas -Look Fluent` draws the whole window the way a Windows 11 app is drawn. It is a switch on the
canvas, not a theme: the same script runs in either look, and `-Look Classic` (the default) is unchanged.

```powershell
New-PoshUICanvas -Title 'Service desk' -Look Fluent -Theme Auto -Navigation Sidebar | Out-Null
Add-UICanvasPage -Title 'Home' -Icon 'E80F' -Layout VStack | Out-Null
Add-UICanvasLabel 'Home' -FontSize 28 -FontWeight SemiBold
Add-UICanvasButton 'Run check' -Style Accent -Action { Show-UICanvasToast -Message 'Started' }
Show-PoshUICanvas | Out-Null
```

![The same page of cards, banners and badges in the Fluent look, light theme](/images/fluent/gallery-surfaces-light.png)

![The same page in the dark theme](/images/fluent/gallery-surfaces-dark.png)

What the look supplies, with no colours or XAML of your own:

| Part | What you get |
|------|--------------|
| Colours | The Windows 11 light and dark palettes: surfaces, borders, text, and the success / warning / error colours. |
| Accent | The accent colour the user picked in Windows Settings, on accent buttons, toggles, check boxes, links and the current page marker. |
| Typeface | Segoe UI Variable (Segoe UI where it is not installed). |
| Window | Mica behind the window frame, title bar and navigation pane on Windows 11 22H2 or later. The layer the pages sit on stays solid. Elsewhere the same surfaces are plain colours. |
| Controls | Windows 11 styling for buttons, text and password fields, combo boxes, check boxes, radio buttons, toggle switches, sliders, list boxes, tree views, expanders, tabs, progress bars, menus, separators and tooltips. |
| Navigation | `-Navigation Sidebar`, `Compact` and `Top` are drawn as a Windows 11 navigation pane or top bar, and the title bar gains a Back button (see [03](03-runtime-and-interactivity.md#navigation-multi-page)). |

- **Light and dark work as before.** `-Theme Light|Dark|Auto`, the title-bar toggle and `Set-UICanvasTheme`
  switch the open window in place.
- **`Set-UITheme` is optional here.** The look brings a complete palette, so `-Style Accent` buttons read
  correctly without it. Call it only to change something.
- **Stock colours follow the look.** The muted greys and the status green, amber and red that Classic pages
  pass as plain hex (`#94A3B8`, `#34D399`, `#FBBF24`, `#F87171`) and the indigo accent `#6366F1` are drawn in
  the matching Fluent colour, so they follow light and dark. A colour named in your `-ColorMap` is left to the map.
- **Two environment variables** help when testing: `POSHUI_FLUENT_MICA=0` turns Mica off, and
  `POSHUI_FLUENT_ACCENT=default` uses Windows' default blue instead of the user's accent.

`PoshUI\Examples\Canvas-Fluent-Gallery.ps1` shows every control in the look, one group per page;
`Canvas-Fluent-Demo.ps1` is a shorter tour.

### Your own accent
`AccentColor` recolours everything the look draws in the accent. The hover and pressed shades, and the text
colour on top of it, are worked out from the colour you give:

```powershell
New-PoshUICanvas -Title 'App' -Look Fluent | Out-Null
Set-UITheme @{ AccentColor = '#C239B3' } | Out-Null
```

### Your own colours, light and dark
Give `Set-UITheme` a `-Light` and a `-Dark` set and the theme toggle switches between them. The usual slots
work (`Background`, `CardBackground`, `TextPrimary`, ...). For anything a slot does not cover, name the
resource key itself: in either look, a key that ends in `Brush` is applied as it is, and a key named outright
wins over a colour derived from `AccentColor`.

```powershell
New-PoshUICanvas -Title 'Contoso desk' -Look Fluent -Navigation Sidebar | Out-Null
Set-UITheme -Light @{
    AccentColor = '#0F6CBD'; Background = '#EEF2F7'; ContentBackground = '#F7F9FC'; CardBackground = '#FFFFFF'
    SidebarBackground = '#EEF2F7'; TitleBarBackground = '#EEF2F7'; TextPrimary = '#1B1F27'
    SidebarCurrentPillBrush = '#E8912D'          # the marker beside the current page
} -Dark @{
    AccentColor = '#5AA9E6'; Background = '#161B26'; ContentBackground = '#1B2130'; CardBackground = '#222A3A'
    SidebarBackground = '#161B26'; TitleBarBackground = '#161B26'; TextPrimary = '#FFFFFF'
    FluentControlFillBrush = '#2A3346'           # the fill of buttons and fields
} | Out-Null
```
Setting `Background`, `SidebarBackground` or `TitleBarBackground` replaces Mica with your own surface there.

Fluent keys worth knowing:

| Key | Colours |
|-----|---------|
| `FluentControlFillBrush`, `FluentControlHoverBrush`, `FluentControlPressedBrush` | buttons and fields: at rest, under the pointer, pressed |
| `FluentInputFillBrush`, `FluentInputHoverBrush`, `FluentInputFocusBrush`, `FluentInputStrokeBrush` | text fields, password fields and drop-downs only: at rest, under the pointer, focused, outline. They follow the control keys until set |
| `FluentInputForegroundBrush`, `FluentInputPlaceholderBrush` | the text typed into a field; its hint text and glyphs |
| `FluentControlStrokeBrush`, `FluentCardStrokeBrush`, `FluentDividerBrush` | control outlines, card outlines, dividers |
| `FluentLayerBrush` | the layer the pages sit on |
| `FluentFlyoutBrush`, `FluentFlyoutStrokeBrush` | flyouts and menus |
| `FluentTertiaryTextBrush` | the faintest text |
| `SidebarCurrentBackgroundBrush`, `SidebarRowHoverBrush`, `SidebarCurrentPillBrush` | the navigation pane: current row, hovered row, the marker |
| `NavBadgeForegroundBrush` | text on a page badge (both looks) |

## Theme keys as colours
Anywhere a control takes a colour, a theme key in braces works in place of a hex value. The control then uses
that key's colour and follows light and dark, the look and `Set-UITheme` with no colour of your own - and no
colour map to maintain.

```powershell
Add-UICanvasLabel 'Healthy' -Foreground '{SuccessBrush}'
Add-UICanvasCard -Background '{CardBackgroundBrush}' -Children { Add-UICanvasLabel 'Follows the theme' }
Set-UICanvasProperty lblState Foreground '{ErrorBrush}'                 # from an action

# a chart series, and both ends of a gradient
Add-UICanvasChartCard 'Errors' -Labels 'Mon', 'Tue', 'Wed' -Values 3, 1, 4 -Foreground '{ErrorBrush}'
Add-UICanvasCard -Properties @{ GradientFrom = '{PrimaryBrush}'; GradientTo = '{CardBackgroundBrush}' } -Children {
    Add-UICanvasLabel 'Brand banner' -FontSize 20
}
```
- Keys both looks define: `SuccessBrush`, `WarningBrush`, `ErrorBrush`, `InfoBrush`, `PrimaryBrush` (the
  accent), `CardBackgroundBrush`, `ContentBackgroundBrush`, `BodyForegroundBrush`,
  `SecondaryForegroundBrush`, `BorderBrush`. The `Fluent...` keys above exist only in the Fluent look.
- Text, backgrounds and gradient ends recolour at once when the theme switches. A chart reads the colour when
  it is built and each time its data is set, so after a switch it catches up on its next data update.
- A key that does not exist gives a mid grey rather than an error, so check the spelling.
- Braces are for colours on controls. `Set-UITheme` slots still take hex values.

## Notes
- **Tooltips** are themed app-wide automatically (dark card, not the white OS popup).
- All colors are hex (`#RGB`, `#RRGGBB`, or `#AARRGGBB`). Non-hex values for color slots are rejected with a warning.
- Set the title-bar slots if you customize the window chrome, or it may render with the default color.
- The demos typically pair a preset with a couple of explicit slots, e.g.:
  ```powershell
  New-PoshUICanvas -Title 'App' -Theme Dark | Out-Null
  Set-UITheme -Preset Slate -Accent Sky | Out-Null
  ```


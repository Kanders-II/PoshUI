# Platform Theming

PoshUI renders a native Windows 11-style look in a light and a dark mode. The mode can follow the system setting
or be forced, and it switches live, in place, without restarting the app.

## Theme modes

| Mode | Description |
|------|-------------|
| `Auto` | **(Default)** Follows the Windows app theme setting. |
| `Light` | A clean, high-contrast light theme. |
| `Dark` | A low-light theme with vibrant accents. |

## Setting the theme

### When the app starts
```powershell
New-PoshUICanvas -Title 'Setup' -Theme Dark
```

### In the definition, later
```powershell
Set-UITheme -Mode Light
```

### While the app runs
The **sun/moon toggle** in the title bar switches the mode. From an action:

```powershell
Add-UICanvasButton 'Toggle theme' -Action { Set-UICanvasTheme Toggle }   # or Light / Dark
$mode = Get-UICanvasTheme                                                # inside an action
```

The switch is live: every page, card, chart and secondary window's title bar follows it in place.

## Presets and accents

```powershell
Set-UITheme -Preset Slate -Accent Sky | Out-Null
```

Presets: `Dark`, `Light`, `Midnight`, `Slate`. Accents: `Indigo`, `Emerald`, `Sky`, `Amber`, `Rose`, `Violet`,
`Cyan`, `Orange`. Explicit `-Theme` slots still win over a preset.

## How it works

The engine keeps its theme in WPF **ResourceDictionaries** (both theme files declare the same keys) and builds
its controls on live brushes, which is what lets a switch recolour the open page in place. With `Auto`, the engine
reads the user's preference from:

- **Key**: `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize`
- **Value**: `AppsUseLightTheme` (0 = Dark, 1 = Light)

## Dual-mode custom palettes

`Set-UITheme -Light @{...} -Dark @{...}` defines **independent palettes** for the two modes. The engine applies the
one that matches the active mode, and both persist across a switch.

```powershell
Set-UITheme -Light @{
    Background        = '#FFF0F5'
    AccentColor       = '#E91E63'
    SidebarBackground = '#880E4F'
    SidebarText       = '#FFFFFF'
    ButtonBackground  = '#E91E63'
} -Dark @{
    Background        = '#1A1A2E'
    AccentColor       = '#00BFA5'
    SidebarBackground = '#0A1A18'
    SidebarText       = '#E0F2F1'
    ButtonBackground  = '#00BFA5'
}
```

### Available colour slots

| Slot | Description |
|------|-------------|
| `Background` | Outermost window background |
| `ContentBackground` | Main content area background |
| `CardBackground` | Card surface colour |
| `SidebarBackground` | Sidebar panel background |
| `SidebarText` | Sidebar text colour |
| `SidebarHighlight` | Active sidebar item highlight |
| `TextPrimary` | Primary text colour |
| `TextSecondary` | Secondary/muted text |
| `AccentColor` | Primary accent (buttons, highlights) |
| `ButtonBackground` | Button fill colour |
| `ButtonForeground` | Button text colour |
| `InputBackground` | Text input background |
| `InputBorder` | Text input border |
| `BorderColor` | General border colour |
| `TitleBarBackground` | Title bar background |
| `TitleBarText` | Title bar text |
| `SuccessColor` | Success state indicators |
| `WarningColor` | Warning state indicators |
| `ErrorColor` | Error state indicators |
| `HeadingForeground` | Heading text colour |
| `BodyForeground` | Body text colour |
| `SecondaryForeground` | Secondary text colour |

Only specify the slots you want to override. Unspecified slots use the built-in defaults.

## Colours on controls

Many controls take colours directly (`-Background`, `-Foreground`, `Set-UICanvasProperty ... Foreground`). Such a
colour is written for one mode. `Set-UITheme -ColorMap @{ '#0D1420' = '#FFFFFF' }` says what each becomes in the
other mode, and a switch recolours them in place, both ways.

```powershell
Add-UICanvasCard -Background '#0D1420' -Children { Add-UICanvasLabel 'Status' -Foreground '#E2E8F0' }
Set-UITheme -ColorMap @{ '#0D1420' = '#FFFFFF'; '#E2E8F0' = '#0F172A' } | Out-Null
```

::: tip
When you set colours yourself, check the contrast in both modes before you ship.
:::

Next: [Validation](./validation.md)

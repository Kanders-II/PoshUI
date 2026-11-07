# Branding Configuration

Branding makes a Canvas app look like one of your organization's own tools. It is set where the app starts, on
`New-PoshUICanvas`, and refined with `Set-UITheme`.

## Where branding lives

```powershell
New-PoshUICanvas -Title 'Corporate Provisioning' `
                 -WindowTitleText 'Corporate Provisioning' `
                 -WindowTitleIcon 'C:\Branding\app-icon.png' `
                 -SidebarHeaderText 'Global IT Ops' `
                 -SidebarHeaderIcon 'C:\Branding\logo.png' `
                 -Navigation Sidebar `
                 -Theme Auto
```

## Customizable elements

### 1. Window title
`-Title` names the app; `-WindowTitleText` (alias `-WindowTitle`) overrides the text in the title bar and the
taskbar when it should differ.

### 2. Window title icon
`-WindowTitleIcon` sets the icon in the title bar and the taskbar. It accepts a PNG or ICO path, or a Segoe MDL2
glyph code. A relative path resolves beside the calling script.

### 3. Sidebar header
With `-Navigation Sidebar` (or `Compact`) the app gets a navigation rail. Its header takes:
- **Header text** (`-SidebarHeaderText`): the title at the top of the rail; defaults to `-Title`.
- **Header icon** (`-SidebarHeaderIcon`): a Segoe MDL2 glyph (`'&#xE710;'`) or a PNG/ICO path.

### 4. Chromeless window
`-HideTitleBar` hides the native title bar so an `Add-UICanvasToolbar` is the top chrome. The window stays
draggable and resizable; give the toolbar a close action (`Submit-UICanvas`).

### 5. Window size
`-Width`, `-Height`, `-MinWidth` and `-MinHeight` size the window.

### 6. The app's own icon
An app made with `New-PoshUIApp` takes its icon from the `Icon` in its `.app.json`; `-StampIcon` also writes it
into the exe, so Explorer and shortcuts show it.

## Theming

- `-Theme Auto` (the default) follows the user's Windows light/dark preference; `Light` and `Dark` force one.
- `Set-UITheme -Preset Slate -Accent Sky` picks a palette and an accent in one call.
- `Set-UITheme -Light @{...} -Dark @{...}` sets independent palettes for the two modes.
- The **sun/moon toggle** in the title bar, and `Set-UICanvasTheme Light|Dark|Toggle` from an action, switch the
  whole app in place; custom palettes persist across the switch.

```powershell
Set-UITheme -Light @{
    Background        = '#FFF0F5'
    AccentColor       = '#E91E63'
    SidebarBackground = '#880E4F'
    SidebarText       = '#FFFFFF'
} -Dark @{
    Background        = '#1A1A2E'
    AccentColor       = '#00BFA5'
    SidebarBackground = '#0A1A18'
    SidebarText       = '#E0F2F1'
}
```

You only need to specify the colour slots you want to override; the rest keep the built-in defaults. See
[Custom Themes](../platform/custom-themes.md) for every slot, and `-ColorMap` for colours you set directly on
controls.

## Best practices for branding

1. **Keep it concise**: sidebar header text should be short (1-3 words) to avoid wrapping.
2. **Use clear icons**: choose icons that say what the tool does (a shield for security, a server for deployment).
3. **Use PNG for colour**: when monochrome glyphs aren't enough, use full-colour PNG icons.
4. **Contrast matters**: a colour you set on a control is written for one mode; give it a `-ColorMap` entry so it
   stays readable after a theme switch.
5. **Test both themes**: toggle the theme on every page before you ship.

Next: [Icons Reference](./icons.md)

# Icons Reference

PoshUI supports two kinds of icons: **Segoe MDL2 Assets** glyphs (monochrome, built into Windows) and **image
files** (PNG/ICO, full colour).

## Where icons go

| Cmdlet | Parameter | Takes |
|--------|-----------|-------|
| `New-PoshUICanvas` | `-WindowTitleIcon` | Title bar and taskbar icon: PNG/ICO path or glyph |
| `New-PoshUICanvas` | `-SidebarHeaderIcon` | Navigation rail header: PNG/ICO path or glyph |
| `Add-UICanvasPage` | `-Icon` | The page's entry in the navigation rail or top bar: glyph or PNG/ICO path |
| `Add-UICanvasButton` | `-Icon` | A leading glyph: a friendly name (`play`, `back`, `next`, `refresh`, `shield`, `server`, `folder`, ...), a hex code point (`0xE768`, `U+E768`, `E768`) or a literal glyph |
| `Add-UICanvasIcon` | `-Icon` | A standalone glyph, sized with `-FontSize` and coloured with `-Foreground` |
| `Add-UICanvasImage` | `-Source` | Any PNG/ICO/JPG/BMP image |
| `Add-UICanvasToolbar` | `-BrandIcon`, and `Icon` / `Image` per action | The toolbar's brand mark and its action buttons |
| `New-PoshUIApp` | `Icon` in the `.app.json` (and `-StampIcon`) | The app exe's own icon |

A relative image path resolves beside the calling script.

## Glyph icons

A glyph is given by its HTML entity code (`&#xE710;`) or, on a button, by a friendly name or code point. Glyphs
are monochrome and follow the theme.

```powershell
Add-UICanvasPage -Title 'Home' -Icon '&#xE80F;' -Layout VStack
Add-UICanvasButton 'Refresh' -Icon refresh -Action { ... }
Add-UICanvasIcon '&#xEB51;' -FontSize 28 -Foreground '#38BDF8'
```

## Image icons

Use an image when colour and detail matter: a brand logo, a full-colour emoji, a product mark.

```powershell
New-PoshUICanvas -Title 'Ops' -Navigation Sidebar -SidebarHeaderIcon (Join-Path $PSScriptRoot 'logo.png')
Add-UICanvasImage -Source (Join-Path $PSScriptRoot 'Icons\rocket_3d.png') -Width 48 -Height 48
```

### Supported formats

- `.png` (recommended - supports transparency)
- `.ico` (Windows icon format)
- `.jpg` / `.jpeg`
- `.bmp`

### Tips for image icons

- **Size**: 32x32 to 128x128 pixels; images are scaled to the size you give.
- **Transparency**: use PNG with alpha so an icon reads on both light and dark themes.
- **3D emoji**: Microsoft Fluent 3D emoji PNGs work well as colourful page and card icons.
- **Icons8**: [Icons8](https://icons8.com) has a large library of high-quality PNG icons for dashboards and tools.

## Common glyphs

| Icon | Glyph | Code | Description |
|------|-------|------|-------------|
| **Home** | &#xE8BC; | `&#xE8BC;` | Landing or welcome pages |
| **Settings** | &#xE713; | `&#xE713;` | Configuration or setup |
| **User** | &#xE77B; | `&#xE77B;` | User accounts or permissions |
| **Server** | &#xEB51; | `&#xEB51;` | Infrastructure or hosts |
| **Database** | &#xE1D3; | `&#xE1D3;` | SQL or data storage |
| **Network** | &#xE968; | `&#xE968;` | Connectivity or firewall |
| **Security** | &#xE72E; | `&#xE72E;` | Encryption or auditing |
| **Cloud** | &#xE753; | `&#xE753;` | Azure or remote services |
| **Clock** | &#xE823; | `&#xE823;` | Scheduling or history |
| **Success** | &#xE73E; | `&#xE73E;` | Completion or healthy state |
| **Warning** | &#xE7BA; | `&#xE7BA;` | Alerts or important notices |
| **Error** | &#xE783; | `&#xE783;` | Failures or critical issues |
| **CPU** | &#xE7C4; | `&#xE7C4;` | Processor metrics |
| **RAM** | &#xE8B7; | `&#xE8B7;` | Memory metrics |
| **Storage** | &#xEDA2; | `&#xEDA2;` | Disk space or I/O |
| **Globe** | &#xE12B; | `&#xE12B;` | Web or public traffic |

## Finding more icons

The full list of glyphs and their codes is in the [Microsoft Segoe MDL2 Assets documentation](https://docs.microsoft.com/en-us/windows/uwp/design/style/segoe-ui-symbol-font).

::: tip
When browsing the Microsoft documentation, take the **Unicode hex value** (e.g., `E710`) and wrap it in the HTML entity format: `&#x<VALUE>;` (e.g., `&#xE710;`).
:::

Next: [Best Practices](./best-practices.md)

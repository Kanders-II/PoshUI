# Cmdlet Reference

Complete reference for all PoshUI cmdlets organized by module.

---

## PoshUI.Canvas *(new in v1.4.0)*

Canvas exports **more than 90 cmdlets** — too many to inline here, and they follow a single consistent shape rather than
needing individual write-ups:

```
New-PoshUICanvas → [Set-UITheme] → Add-UICanvasPage → Add-UICanvas* … → Show-PoshUICanvas
```

Most control cmdlets share a core set of parameters: `-Name` (addressable at runtime), `-X/-Y/-Width/-Height`,
`-Tooltip`, `-Visible/-Enabled`, and a `-Properties @{ }` bag for styling and layout hints. Many also take
`-Value`, `-Refresh <sec>` and `-OnChange { }`; fewer take `-Label`, and `-Action { }` is mainly on buttons and
other clickable controls. Check the [Capability Reference](./Canvas-Reference.md) for a specific control.

Full listings live in the Canvas docs:

| Reference | Covers |
|---|---|
| **[Capability Reference](./Canvas-Reference.md)** | Every control, the runtime cmdlets, charts, theming, flow modes, layout/chrome controls — terse and complete |
| **[About Canvas](./canvas/about.md)** | What Canvas is, how it works, the four execution substrates, sizing/DPI, the XAML escape hatch |
| **Agent Authoring Guide** (`Docs/agent/`) | Per-cmdlet signatures with examples, plus a terse cheatsheet — written to be handed to an AI assistant |

Quick orientation by category:

- **App & pages** — `New-PoshUICanvas`, `Add-UICanvasPage`, `Set-UITheme`, `Show-PoshUICanvas`, `Submit-UICanvas`
- **Delivery** *(v1.5.0)* — `New-PoshUIApp` makes `MyApp.exe` from a `MyApp.app.json` ([guide](./agent/11-staging-and-delivery.md#launching))
- **Input** — `Add-UICanvasTextBox`, `-MultiLine`, `-Password`, `-Number`, `-Dropdown`, `-ListBox`,
  `-RadioGroup`, `-Checkbox`, `-Toggle`, `-Slider`, `-DatePicker`, `-TimePicker`, `-ColorPicker`, `-Rating`,
  `-AutoSuggest`, `-FilePicker`, `-FolderPicker`
- **Display** — `Add-UICanvasLabel`, `-Icon`, `-Badge`, `-Banner`, `-ProgressBar`, `-ProgressRing`, `-Console`,
  `-Image`, `-Hyperlink`, `-Markdown`, `-Separator`
- **Layout & chrome** — `Add-UICanvasPanel`, `-Card`, `-Expander`, `-Tabs`/`-Tab`, `-Carousel`, `-Viewbox`, `-GridSplitter`,
  `-Toolbar`, `-Footer`, `-Menu`
- **Data** — `Add-UICanvasDataGrid`, `-TreeView`, `-Repeater`, `-ChartCard`, `-MetricCard`, `-StatusCard`,
  `-TableCard`, `-ScriptCard`
- **Flows** — `Add-UICanvasWorkflowStep`, `Add-UICanvasWorkflow` (`-Engine`), `Add-UICanvasWizardNav`,
  `Add-UICanvasWizardSteps`
- **Runtime** (inside `-Action`/`-OnChange`/`-Refresh`) — `Get-/Set-UICanvasValue`, `Set-UICanvasProperty`,
  `New-/Watch-/Get-/Set-UICanvasState`, `Show-UICanvasPage`, `Show-UICanvasToast`/`-Dialog`/`-Flyout`,
  `Start-UICanvasAsync`, `Set-UICanvasAnimate`, `Lock-/Unlock-UICanvasNavigation`, `Set-/Get-UICanvasTheme` *(v1.5.0)*,
  `Set-UICanvasPageBadge`, `Set-UICanvasStatus`
- **Secondary windows** — `New-UICanvasWindow` (authoring time) + `Show-UICanvasWindow` / `Close-UICanvasWindow` (runtime).
  A template is rebuilt on every open, so a control reading a file re-reads it each time
- **Projects** — `Show-PoshUIProject`, `New-PoshUIProject`, `Protect-PoshUIProject` (an app as a folder of XAML pages; a signed seal over it); in a page script
  `Register-UIAction`, `Register-UIPageLoaded`, and the short names `Get-UIValue`, `Set-UIValue`, `Set-UIProperty`,
  `Show-UIPage`, `Start-UIAsync`. See [Projects](/canvas/projects)
- **Escape hatch** — `Add-UICanvasXaml` (splice raw WPF; `x:Name`'d elements stay drivable, and `-Actions` gives them scriptblocks)


# PoshUI Canvas — Capability & Control Reference (.NET 4.8 WPF)

> Module `PoshUI.Canvas` **2.0.0** · requires engine `PoshUI.exe` **≥ 2.0.0** (checked at import).

Free-form, responsive, themeable UI apps authored in PowerShell and rendered by the v1 WPF engine
(`PoshUI.exe`). The WPF engine **software-renders**, so it does not require GPU compositing and runs on
virtual machines, remote sessions, and locked-down hardware. Module: `PoshUI\PoshUI.Canvas`.

```powershell
Import-Module .\PoshUI\PoshUI.Canvas\PoshUI.Canvas.psd1
New-PoshUICanvas -Title 'Demo' -Theme Dark -Navigation None -Width 1100 -Height 720
Add-UICanvasPage -Title 'Home' -Layout Dock
# ... add controls ...
$result = Show-PoshUICanvas        # launches PoshUI.exe; returns collected values on close
```

## App & pages
| Cmdlet | Key params |
|---|---|
| `New-PoshUICanvas` | `-Title -Theme Light/Dark/Auto -Look Classic/Fluent -Navigation None/Sidebar/Compact/Top -Width -Height -MinWidth -MinHeight` |
| `Add-UICanvasPage` | `-Title -Icon -Layout Canvas/Dock/Grid/VStack/HStack/Wrap -Columns -ColumnWidths -Spacing -Padding`, `-Hidden -Parent <page>` for a detail page kept out of the navigation |
| `Set-UITheme` | `@{ slot = '#hex' }` (+ `-Light/-Dark` per-mode), see Theming |
| `Show-PoshUICanvas` | `-NoWait` (returns process) — otherwise returns the result object. Inside an app launcher it opens the window in-process |
| `New-PoshUIApp` | `-Config MyApp.app.json -Destination <folder> [-StampIcon [-Sign]]` — makes `MyApp.exe`, see Delivery |

### Layout roots (responsive)
A page's `-Layout` makes it reflow instead of using absolute X/Y:
- **Dock** — children pin to edges via `-Properties @{ Dock='Left/Right/Top/Bottom' }`; the last child fills, or the one marked `Dock='Fill'`, wherever it is written. (A nav rail docks left; content fills + scrolls.)
- **Grid** — `-Columns N` or `-ColumnWidths 'Auto,*,2*,120'`; place children with `@{ Row=; Column=; ColumnSpan=; RowSpan= }`.
- **VStack / HStack / Wrap** — stack/flow with `-Spacing`.
- **Canvas** (default) — absolute X/Y; the window auto-fits the content.

Containers (`Add-UICanvasCard`, `Add-UICanvasPanel`) take the same `-Layout/-Columns/-ColumnWidths/-Spacing/-Padding`, plus `-Properties @{ HAlign=; VAlign=; Margin='l,t,r,b'; HoverBackground='#hex' }`.

## Controls
**Input:** `TextBox, MultiLine, Password, Number, NumberBox, Dropdown, ListBox, RadioGroup, Checkbox, Toggle, Slider, DatePicker, TimePicker, Rating, ColorPicker, RichEdit`
**Display:** `Label, Icon, Badge, Banner, ProgressBar, ProgressRing, Console, Image, Hyperlink, Separator`
**Buttons:** `Button (-Style Standard/Primary/Accent/Secondary/Subtle/Gradient, -Icon, -NavigateTo), DropDownButton`
**Containers:** `Card, Panel, Expander, Tabs/Tab, Carousel, Viewbox` (+ `GridSplitter` for resizable panes)
**Chrome:** `Toolbar, Footer, Menu` (nested menu bar — see Layout / chrome controls below)
**Data:** `DataGrid (-Columns -Items/-BindItems -OnChange; -Properties @{ SelectionMode='Multiple' }), TreeView, Repeater`
**Dashboard cards:** `MetricCard (-Caption -Value -Trend Up/Down/Stable -Delta), ChartCard (-Labels -Values), StatusCard (-Items 'Label|State'), TableCard (-Columns -Rows), ScriptCard (off-gate runner)`

Common params: `-Name` (addressable at runtime), `-Value` (initial), `-X/-Y/-Width/-Height`, `-Tooltip`, `-Visible/-Enabled`, `-Refresh <sec>` (re-run a `{ }` value script live), `-Action { }` / `-OnChange { }`.

## Images & icons
Anywhere an `-Icon` is accepted it takes **either a Segoe Fluent glyph name or an image path** (`.png/.jpg/.ico/...` or `pack://`), auto-detected:
```powershell
Add-UICanvasButton 'Go' -Icon 'rocket'            # glyph
Add-UICanvasButton 'Go' -Icon 'C:\logo.png'       # PNG
Add-UICanvasImage  -Source 'C:\logo.png' -Width 44 -Height 44
Add-UICanvasBadge  'ONLINE' -Severity Success -Icon 'C:\dot.png'
Add-UICanvasBanner 'Ready' -Value '...' -Icon 'check' -Image 'C:\hero.png'
Add-UICanvasDropdown -Choices $a -ItemIcons $icons     # per-item icons (value stays the string)
Add-UICanvasCard -Properties @{ BackgroundImage='C:\bg.png'; BackgroundStretch='UniformToFill'; BackgroundOpacity=0.3 }
```
Any card/panel/row composes images directly (drop an `Add-UICanvasImage` inside `-Children`).

More card, panel and picture options, all `-Properties` keys:
- `GradientFrom` + `GradientTo` (and `GradientAngle` in degrees: 0 = left to right, 90 = top to bottom, default 45) give a card or panel a two-colour gradient background.
- `BackgroundOpacity` below 1 lays the `BackgroundImage` over the card's own colour or gradient.
- `ClipContent = $true` cuts a card's content to its rounded corners (use with `-Padding 0` for a picture that runs to the edge).
- `CornerRadius` on `Add-UICanvasImage` rounds the picture; half its size or more gives a circle.
- `TextTrimming = 'CharacterEllipsis'` (or `'WordEllipsis'`) on a label ends text that does not fit in an ellipsis; pair it with `TextWrapping = 'NoWrap'` for one line. DataGrid cells with `-Columns` do this by themselves.

## Runtime (inside `-Action`/`-OnChange`/`-Refresh` scripts)
Run **in-app** via injected cmdlets (the engine hosts a STA runspace):
- `Set-UICanvasValue -Name x -Value v` / `Get-UICanvasValue -Name x`
- `Set-UICanvasProperty -Name x -Property <p> -Value v` — `Visible, Enabled, Value, Label/Text, AppendLine, Clear, Background, Foreground, Source, BackgroundImage, Spin, X/Y/Width/Height/Opacity`
- `Show-UICanvasPage 'Title'` (or index / `Next`/`Prev`) — navigation; **values persist across pages**. `Show-UICanvasPage -Back` returns to the page shown before (the Fluent look also has a Back button in the title bar)
- `Set-UICanvasPageBadge -Page 'Title' [-Value <text>] [-Severity Accent|Success|Warning|Error]` - a count or word on a page's navigation item; no value removes it
- `Set-UICanvasStatus [-Text <s>] [-Severity Info|Success|Warning|Error]` - one line under the page; no text hides it
- `Submit-UICanvas` — collect values → `result.json` → close window

The triggering button is **disabled while its action runs** (busy state). On window close the runtime
**disposes** (timers stopped, runspace released).

### Your own functions: `-Backend`
`New-PoshUICanvas -Backend .\Ops.ps1[, .\More.psm1]` loads the app's own functions into **every runspace an action
runs in**: the action runspace (actions, `-OnChange`, `-Refresh`, `Watch-UICanvasState`), each `-Async` job and an
`-Engine` workflow. Actions then stay short and call the backend like any command:
```powershell
New-PoshUICanvas -Title 'Disk check' -Backend .\Ops.ps1
Add-UICanvasTextBox -Name txtHost
Add-UICanvasButton 'Check' -Async -Action {
    $report = Get-DiskReport -ComputerName (Get-UICanvasValue txtHost)   # defined in Ops.ps1
    Set-UICanvasProperty lblOut 'Text' "$(@($report).Count) disks"
}
Add-UICanvasLabel '' -Name lblOut
```
- A relative path is resolved against the calling script's folder; a missing file, or one that is not `.ps1`,
  `.psm1` or `.psd1`, stops `New-PoshUICanvas` with the path it looked for.
- A `.ps1` is dot-sourced (its `$PSScriptRoot` is its own folder), a module imported. The load runs once per
  runspace, before the first action: keep the file to definitions and put work in functions.
- A file that fails to load is logged and shown once as a toast; the actions run without it. Under strict trust the
  files must be in the app folder.
- The backend is plain PowerShell with no UI calls in it, so it can be tested with Pester and used from a console
  or a scheduled task as well.

## Flow modes (Wizard / Workflow)
Canvas can operate as a **wizard** (validated paging) or a **workflow** (sequential execution engine) — built
on the primitives above, multi-page, with value persistence.

**Workflow** — declare steps, get the runner (spinner → ✓, red-halt on failure, progress + log):
```powershell
Add-UICanvasWorkflowStep 'Apply Image' -Detail 'Extracting WIM.' -Script { ... } `
    [-ExpectedSeconds 60] [-Retry 2] [-TimeoutSeconds 300] [-SkipWhen '<condition>']   # repeat per step
Add-UICanvasWorkflow -Engine -Name deploy -StartLabel 'Start' -ShowLog `
    [-AutoStart] [-LockNavigation] [-StateFile 'C:\ProgramData\MyApp\state.json']
```
- `-Engine` — **preferred**: steps run on the engine's workflow executor in its own runspace (off the app's
  serialized gate), so progress/elapsed stay live during a long step; enables per-step `-Retry`,
  `-TimeoutSeconds`, `-SkipWhen`. Step scripts get `$wf`: `UpdateProgress(pct,msg)`, `WriteOutput(txt,lvl)`,
  `GetValue/SetValue(controlName)`, `SetData/GetData(key)`, `SkipTask(reason)`, `RequestReboot(reason)`.
- `-ShowLog` — adds a live log console the runner writes to.
- `-AutoStart` — runs once automatically (guarded off live status, so no double-fire).
- `-LockNavigation` — after the first step completes, **block backtracking** to earlier pages.
- `-LockOnStart` — block backtracking immediately when the run **begins** (before step 1).
- `-StateFile <path>` — **reboot-resume**: writes `{name,completed}` after each step to a *non-volatile* path
  (one that survives the restart); on relaunch it pre-marks done steps and resumes; clears the file on completion.

**ScriptCard** — on-demand dashboard runner (runs off the UI gate; output streams into its console live;
status flips Idle → Running → Done/Failed; long tasks never freeze live cards):
```powershell
Add-UICanvasScriptCard 'Collect logs' -Detail 'Zips the last 24h' -Script { "working..."; "done" } `
    [-Name <id>] [-RunLabel 'Run'] [-OutputHeight 160]
```

**Cascading options** — a Dropdown/ListBox whose items recompute when other fields change:
```powershell
Add-UICanvasDropdown -Name dc -DependsOn region -OptionsScript {
    if ((Get-UICanvasValue -Name region) -eq 'US') { 'us-east-1','us-west-2' } else { 'eu-central-1' }
}
```

**Wizard** — validated Back/Next paging:
```powershell
Add-UICanvasWizardSteps -Steps 'Account','Network','Confirm' -Current 'Account'    # step-chip indicator
Add-UICanvasWizardNav -Next 'Network' -Back $null -Require 'ComputerName','AdminPass' -Validate {
    if (([string](Get-UICanvasValue -Name AdminPass)).Length -lt 12) { 'Password must be at least 12 characters.' }
}
```
- `-Require` — control names that must be non-empty before Next advances (else inline error, no advance).
- `-Validate { }` — output a non-empty string to block with that message.
- Omit `-Next` → the button becomes **Finish** (submits). `-Back` adds a (validation-free) Back button.
- `-NoBack` — once Next succeeds, **lock navigation** (one-way wizard): you can't return to this/earlier pages,
  and the Back button greys out. (The lock persists across pages — rebuilt `nav_*` buttons stay disabled.)

**Navigation lock** (used by `-LockNavigation`, also callable directly from an Action):
`Lock-UICanvasNavigation` / `Unlock-UICanvasNavigation` — no-back guard; also disables rail buttons named `nav_*`.

## Theming
`Set-UITheme` slots drive the engine theme (canvas cards follow them; defaults fall back to the dark palette):
`AccentColor` (+ `AccentLight`, `AccentDark`), `Background, ContentBackground, CardBackground, BorderColor,
TextPrimary, TextSecondary, TitleBarBackground, TitleBarText, ButtonBackground, ButtonForeground, InputBackground,
InputBorder, SidebarBackground, SidebarText, SidebarHighlight, SuccessColor, WarningColor, ErrorColor, FontFamily,
CornerRadius`. The full table is in [05 — Theming](./agent/05-theming.md).

Switch at runtime, in place (no restart, values kept): `Set-UICanvasTheme Light|Dark|Toggle`, `Get-UICanvasTheme`.
Every theme brush is live, so cards and text follow the title-bar toggle on the open page. An app written in one
palette can recolour its own hex colours in the other theme with `Set-UITheme -ColorMap @{ darkHex = lightHex }
-ColorMapMode Light` (glows hidden there unless `-KeepGlow`).

**The Fluent look.** `New-PoshUICanvas -Look Fluent` draws the window, the navigation and the controls the
Windows 11 way: the Windows 11 light and dark colours, the user's Windows accent colour, Segoe UI Variable, and
Mica behind the window on Windows 11 22H2 or later. `-Look Classic` is the default and is unchanged. `Set-UITheme`
is optional in the Fluent look; `AccentColor` sets your own accent, `-Light`/`-Dark` sets give your own colours per mode, and
a key ending in `Brush` (for example `FluentControlFillBrush`) is applied as a resource key in either look.

**Theme keys as colours.** Anywhere a control takes a colour, a theme key in braces follows the theme with no
hex of your own: `-Foreground '{SuccessBrush}'`, a chart series `-Foreground '{ErrorBrush}'`, a gradient end
`GradientFrom = '{PrimaryBrush}'`. Details in [05 - Theming](./agent/05-theming.md#the-fluent-look).

## Delivery
`New-PoshUIApp` copies PoshUI.exe (byte for byte, signature intact) to `MyApp.exe` beside a `MyApp.app.json`
naming the script, arguments, `RequireAdmin`, icon, log folder and shortcuts. Double-clicking it runs the script
inside PoshUI — no `powershell.exe`, no console. `MyApp.exe --create-shortcuts [--all-users]` /
`--remove-shortcuts`. Full guide: [Staging & Delivery](./agent/11-staging-and-delivery.md#launching).

## Result & secrets
`Show-PoshUICanvas` returns an object of `Name → value` for every visited page (merged). **Password**
controls are **DPAPI-protected** (CurrentUser) on disk and returned to the caller as a **`SecureString`**;
the temp `result.json` is deleted after read.

## Security / trust model
- **Definition load is gated** — the engine validates the `.json` path before loading: local paths only (no UNC /
  network shares), a `.json` extension, an existing file under 10 MB. The reader is the engine's own bounded
  parser (depth 64, 10 MB, a typed error with the position); unknown keys are ignored.
- **Trust boundary = whoever runs the script.** Canvas `-Action`/`-OnChange`/async blocks and `Add-UICanvasXaml`
  markup run **in-process with full PowerShell/WPF privileges** — the same trust as the `.ps1` itself. So: do
  **not** build actions or XAML markup from untrusted runtime input. Every value the module bakes into generated
  code (a page title in `-NavigateTo`, a wizard `-Next`, a picker's caption) is escaped into one string constant;
  a composite's `-Name` may not contain a quote or a line break.
- **Strict trust** (2.0) — `POSHUI_TRUST=strict` in the environment, or `"Trust": "Strict"` in an app's
  `.app.json` (either one is enough; the environment can tighten, never loosen): island markup that can reach
  code (`x:Code`, `ObjectDataProvider`, `clr-namespace:` - except the `System.Windows.Shell` mapping for
  `WindowChrome` -, `x:FactoryMethod`, `x:Static`) is refused with a
  chip and audited (at default trust it is built with a warning in the log); island and markdown `-Path` reads
  must stay inside the app folder (app mode); the reflection fallback of `Set-UICanvasProperty` is off; an
  unsigned engine is audited. Strict also refuses a legitimate `xmlns:sys="clr-namespace:System..."` island,
  which is why it is opt-in.
- **The engine's signature.** The module warns at import when the engine it would launch is not the signed
  build (`POSHUI_SKIP_SIGCHECK=1` silences it for a development build). The engine checks its own signature at
  startup: logged in Release builds (`POSHUI_SIGNATURE_MODE=Warn`, the default there), audited at strict trust,
  and `POSHUI_SIGNATURE_MODE=Enforce` refuses to start unsigned.
- **The signed release starts only the signed engine.** The release package's module files are signed, so the
  module can load under an AllSigned execution policy once the publisher is trusted (PowerShell asks the first
  time; each release is signed with its own short-lived, timestamped certificate). When the
  module is the signed one, `Show-PoshUICanvas` refuses to start an engine whose signature is not valid;
  `POSHUI_SIGNATURE_MODE=Warn` is the explicit way around it. A source checkout, whose module is not signed, keeps
  the warning. `POSHUI_SIGNATURE_MODE=Enforce` makes the module refuse in a source checkout too.
- **A sealed project.** `Protect-PoshUIProject` writes `App.cat`, a catalog of every file in a project folder,
  for you to sign. `Show-PoshUIProject -RequireSigned` (or `POSHUI_REQUIRE_SIGNED=1`, or `RequireSigned` in
  `App.psd1`) starts the project only when the catalog's signature is trusted and the folder matches it, only on
  the signed engine, and sends the engine the SHA-256 of every file it will load. The engine refuses a page, page
  script or library file that no longer has that hash, or that the seal does not name. Project pages are held to
  the strict markup rule at every trust level. → [Sealing a project](canvas/projects.md#sealing-a-project)
- **Files on disk are the user's only.** The definition the module writes to `%TEMP%\PoshUI`, the result file,
  the test probe and a workflow's resume state are created with an ACL naming the current user alone (the
  folder has inheritance off); names are random; app mode writes no definition file at all.
- **Secrets never hit the log.** `[diag]` and action logs record control *names*/properties, never values; the
  probe masks password fields. Password values travel DPAPI-protected (current user) in the result and arrive as
  `SecureString`. (Caveat: an action that *throws with a secret in the message* will log that message — don't
  echo secrets in errors.)
- **Hardening:** the JSON parser for `DataGrid`/`TreeView` data is depth-limited (no stack-overflow from runaway
  nesting); a bad parse degrades to empty rather than crashing.

## Accessibility
Every control exposes an automation **Name** (from its label/name) and **HelpText** (from its tooltip) for screen
readers / UI automation; standard inputs are keyboard-focusable and tab in document order.

## Sizing / DPI
All sizes (`-Width`, `-Height`, `-FontSize`, `-X`/`-Y`, `-StepsHeight`, …) are **logical units (1/96")**, not
physical pixels — the engine scales them, so apps render crisply at 125/150/200%. The engine declares
**Per-Monitor V2** DPI awareness: windows re-render at the target monitor's DPI instead of bitmap-stretching
when moved between monitors with different scaling, and adapt live to scaling changes.
- Higher scaling = **less** logical space (1920×1080 @150% → **1280×720**). Design against the smallest logical
  size you target (~1280×700 if laptops are in scope), not physical resolution.
- Prefer proportional layout (`-ColumnWidths '3*,*'`, `Dock`, `Stretch`) over fixed heights; scroll the one
  growable region (`-StepsHeight`, `-Properties @{ Scroll = 'Vertical' }`).
- Set `New-PoshUICanvas -MinWidth -MinHeight` so the window can't be resized into a broken layout.

## Portable / offline deployment
The engine software-renders, so no DWM/GPU compositing is required. Notes for constrained environments:
- The module resolves the engine at `<module-parent>\bin\PoshUI.exe`, so the module + `bin\` can be copied
  anywhere and run in place.
- Temp/result files use `%TEMP%` — point it at a writable location if the default is read-only.
- Local-file & `pack://` images render offline; `http(s)` sources need the network up.

## Pickers
- `Add-UICanvasFolderPicker -Name -Placeholder -Description` — textbox + Browse (shell folder dialog).
- `Add-UICanvasFilePicker -Name -Title -Filter` — textbox + Browse (open-file dialog).
  Read the chosen path from an action with `Get-UICanvasValue -Name <name>`. (Shell dialogs may be limited in
  minimal or stripped-down Windows environments.)

## Flow cmdlet options (additions)
- `Add-UICanvasWorkflow`: `-NoStartButton` (place the start button yourself: with `-Engine`, a button named `<name>_run` starts the run; without it, give your button the action published at `$Global:_PoshUICanvas.WorkflowActions[<name>]`), `-NoHeader` (omit the inline Status/%/gauge — render `<name>_status`/`<name>_pct`/`<name>_gauge` where you want), `-StepsHeight <px>` (scrollable step list), `-AutoStart` (begin ~2s after the page is shown), `-LockOnStart`, `-StateFile` (reboot-resume). The runner also writes `<name>_elapsed`/`<name>_remaining` each step for live timers.
- `Add-UICanvasWizardNav`: `-NoBack`, `-Require`, `-Validate {}`.

## Repeater (data-driven controls)
`Add-UICanvasRepeater -Items $collection -Template { param($item) ... }` — invokes the template once per item,
emitting its controls into the current container. One-liner for lists of cards/rows.

## Native data controls
- `Add-UICanvasDataGrid -Name -Columns Host,Role,Cpu [-Items $rows] [-OnChange { }]` — sortable grid (click headers). Seed with
  `-Items` (array of objects) or populate/refresh live with `Set-UICanvasProperty -Name g -Property ItemsSource -Value $rows`
  (PowerShell objects auto-coerce to a `DataView`). `Get-UICanvasValue` returns the selected row; `-OnChange` fires when
  the selection changes. With `-Properties @{ SelectionMode = 'Multiple' }`, Ctrl/Shift-click and Ctrl+A pick several
  rows and `Get-UICanvasValue` returns all of them (in display order); `Set-UICanvasValue <grid> $null` clears the
  selection, any other value selects every row.
- `Add-UICanvasTreeView -Name -Nodes @(@{ Text='Sites'; Expanded=$true; Children=@(@{Text='HQ'}) })` — nested tree;
  `Get-UICanvasValue` returns the selected node's text.
- `Add-UICanvasAutoSuggest -Name -Choices @(...) [-Value]` — editable, type-to-filter combo; value is the current text.
- `Add-UICanvasMarkdown -Name (-Text '# md' | -Path file.md) [-BasePath dir]` — lightweight viewer (headings, `**bold**`,
  `*italic*`, `` `code` ``, `- bullets`, images; relative images resolve beside the `.md`, or in `-BasePath` for `-Text`).

## Layout / chrome controls
```powershell
# Tabbed container. Value = selected index; Set-UICanvasValue also accepts a header string.
Add-UICanvasTabs -Name t [-SelectedIndex 0] [-OnChange { }] -Children {
    Add-UICanvasTab 'Summary' [-Layout VStack] [-Spacing] [-Padding] [-Disabled] -Children { ... }
    Add-UICanvasTab 'Details' -Children { ... }
}

# Carousel: one slide at a time; each direct child is a slide. Value = index of the slide on show.
# Arrows show on hover, dots underneath; Left/Right (Up/Down with -Vertical) move it when it has the focus.
# -AutoAdvance is in seconds (at least 1); it waits while the pointer or focus is on the carousel.
Add-UICanvasCarousel -Name c [-SelectedIndex 0] [-AutoAdvance 6] [-NoLoop] [-Vertical] [-HidePips] [-HideArrows] `
    [-Transition Slide|Fade|Entrance|DrillIn|None] [-OnChange { }] -Children {
    Add-UICanvasCard -Children { ... }      # slide 1
    Add-UICanvasCard -Children { ... }      # slide 2
}

# Menu bar. Nested -Items; a leaf's Action fires on click; Text '-' is a separator.
Add-UICanvasMenu -Items @(
    @{ Text = 'File'; Items = @(
         @{ Text = 'Open'; Gesture = 'Ctrl+O'; Action = { ... } }
         @{ Text = '-' }
         @{ Text = 'Exit'; Action = { Submit-UICanvas } } ) }
)   # per-item: Icon, Gesture, Disabled, Checked, Name, Page (navigate instead of Action)

# Resizable panes: put the splitter in its own Grid cell BETWEEN the two panes.
# Default resizes columns; -Orientation Horizontal resizes rows.
Add-UICanvasGridSplitter [-Orientation Vertical|Horizontal] [-Thickness 5] -Properties @{ Column = 1 }

# Scale content to fit (vector scaling - text stays crisp).
Add-UICanvasViewbox [-Stretch Uniform|Fill|UniformToFill|None] [-StretchDirection Both|UpOnly|DownOnly] -Children { ... }

# Docked chrome. Both are ordinary controls, so on a Dock page they need -Properties @{ Dock = 'Top'/'Bottom' }
# or they scroll away with the body.
Add-UICanvasToolbar [-Name] [-Brand 'App'] [-BrandIcon] [-Status 'connected'] `
    [-Links 'Home','Runs'] [-Active 'Home'] [-Actions @(@{ Text='Refresh'; Action={ } })]
Add-UICanvasFooter [-Name] [-LeftText 'ready'] [-Links @(@{ Text='Docs'; Page='Help' })]
```

## Raw XAML escape hatch
`Add-UICanvasXaml -Markup '<DataGrid x:Name="grid" .../>'` (or `-Path file.xaml`) splices arbitrary **WPF** markup
in — for things the cmdlet set doesn't cover (MediaElement, custom templates and styles). Every `x:Name`'d
element (including the root) is registered with the bridge, so `Set/Get-UICanvasValue` and `Set-UICanvasProperty`
work on it. Setting `ItemsSource` to a PowerShell object collection auto-coerces to a `DataView` so `{Binding Col}`
binds; selection reads back as a `DataRowView`. Namespaces are auto-injected if omitted. Notes: a named control inside the markup runs script only if you pass it in `-Actions` (below); the markup uses explicit colors or `{DynamicResource <key>}` (it doesn't auto-inherit the theme).

```powershell
# -Actions wires x:Name'd controls inside the markup
Add-UICanvasXaml -Markup '<StackPanel><Button x:Name="go" Content="Run"/><TextBlock x:Name="out"/></StackPanel>' `
    -Actions @{ go = { Set-UICanvasValue -Name out -Value 'ran' } }
```

**Slots** *(2.0)*: `-Slots @{ name = { Add-UICanvas* ... } }` fills a named element of the markup with Canvas
controls, built by the engine — so `-Action`, `-Async`, `-Bind`, validation and toasts work inside a layout written
in XAML. A `ContentControl` or `Border` takes one control (several are stacked); a `Panel` takes them all. A slot
control's `-X`/`-Y` mean nothing there.

**Part binding** *(2.0)*: `-Bind @{ part = 'key' }` ties an `x:Name`'d part to reactive state exactly as `-Bind` does
for a control: two-way for an input (`TextBox`, `ComboBox`, `CheckBox`, `Slider`, `DatePicker`, ...), a
`'text {key}'` template for a `TextBlock`.

```powershell
New-UICanvasState @{ name = 'World' }
Add-UICanvasXaml -Name card -Markup @'
<StackPanel>
  <TextBox x:Name="who"/>
  <TextBlock x:Name="greeting"/>
  <ContentControl x:Name="actions"/>
</StackPanel>
'@ -Bind @{ who = 'name'; greeting = 'Hello, {name}!' } -Slots @{
    actions = { Add-UICanvasButton 'Slow job' -Async -Action { Start-Sleep 2; Show-UICanvasToast -Message 'done' } }
}
```

## Secondary windows
Declared at authoring time, opened on demand. The template is **deserialized and rebuilt on every open**, so a
control reading a file (e.g. `Add-UICanvasMarkdown -Path`) re-reads it each time — write to one fixed path and a
single window can serve many documents.

```powershell
New-UICanvasWindow detail -Title 'Details' -Width 900 -Height 700 -Layout VStack -Padding 20 `
    [-Modal] [-Resizable $false] [-Topmost] [-MinWidth] [-MinHeight] [-Icon] `
    [-Position CenterOwner|CenterScreen|Manual] [-X] [-Y] [-NoScroll] `
    [-HideTitleBar] [-TitleBarColor '#0A0E14'] [-TitleBarText '#E2E8F0'] -Content { ... }

# ...in any action:
Show-UICanvasWindow detail
Close-UICanvasWindow          # closes the most recently opened secondary window, and ONLY that:
                              # it is a no-op on the main window, which closes via Submit-UICanvas
```

## Motion
`Set-UICanvasAnimate -Name -Property -To [-From] [-Duration 250] [-Easing CubicOut]` — animates `Opacity`/`Width`/
`Height`/`X`/`Y`. Easings: `Cubic`/`Quad`/`Sine`/`Back`/`Bounce`/`Elastic` × `In`/`Out`/`InOut`, or `Linear`.
Implicit: progress bars **tween** to new values; pages **fade in** when shown.
- **Stagger:** a container `-Properties @{ Stagger = 70 }` fades + slides its children in with a 70 ms per-item delay.
- **Glow (any control):** `-Properties @{ Glow='#34D399'; GlowRadius=16; GlowPulse=$true }` (or `Glow=$true` to use the
  control's own colour). `Add-UICanvasProgressBar` also takes `-Fill/-Glow/-GlowPulse/-GlowRadius`.
- **HoverScale:** `-Properties @{ HoverScale=1.04; HoverScaleMs=150 }` — animated centred zoom on a card/panel. Unlike
  `HoverBackground` (which captures its brush at build time) it composes safely with a runtime `Background` swap.
- **Spin:** `Set-UICanvasProperty <name> Spin $true` rotates any icon/image continuously; `$false` stops it.
- **Carousel:** `Add-UICanvasCarousel -Transition Slide|Fade|Entrance|DrillIn|None` sets how slides change.

### Beyond the knobs: Storyboards in a XAML island
`Set-UICanvasAnimate` is those five properties only — no rotation, scale, colour, blur or clip, and **nothing that
sequences**. For a real timeline, put a WPF `Storyboard` inside `Add-UICanvasXaml`.
- **It must self-start from an `EventTrigger` on `FrameworkElement.Loaded`.** Canvas actions run **off** the UI
  thread, so PowerShell cannot call `.Begin()` — it would deadlock waiting for its own busy runspace. A declarative
  trigger has no thread affinity to satisfy.
- Animate by **property path from the named element**, not by naming Freezables: `Opacity`,
  `RenderTransform.ScaleX|X|Y|Angle`, `RenderTransform.Children[0].ScaleX` (a `TransformGroup`), `Effect.Radius`
  (blur), `Effect.BlurRadius`/`Effect.Opacity` (glow), `OpacityMask.StartPoint`/`EndPoint` (**`PointAnimation`**),
  `Clip.RadiusX`/`RadiusY` (an `EllipseGeometry`), `StrokeDashOffset`.
- Set `RenderTransformOrigin="0.5,0.5"` or scales/rotations happen about the top-left corner.
- `RepeatBehavior="Forever"` needs an explicit `Duration` on the `Storyboard` to have a cycle length.
- `StrokeDashArray` is in **multiples of `StrokeThickness`**, not pixels — it drives draw-on, progress rings and
  marching-ants borders.
- **`-Refresh` fires once immediately at registration**, which makes a hidden refreshing label a page-load hook.
  If the runspace is busy at that moment (the page was shown from an action that is still running), that first
  evaluation waits its turn instead of being skipped. Pair it with
  `Start-UICanvasAsync { Start-Sleep -Milliseconds N; Show-UICanvasPage '<title>' }` for
  millisecond-precision sequencing (`-Refresh` itself is integer seconds). The timer belongs to the page and
  stops when the page is left.
- An island's storyboards are yours: nothing in the engine turns them off, so if reduced motion matters, gate
  island motion yourself.

Full treatment, with a technique catalogue and headless verification: `Docs\agent\16-animation-and-motion.md`.

## Reactive state
A shared, reactive store: change one key and every bound control updates itself (no per-control `Set-UICanvasValue`).
```powershell
New-UICanvasState @{ count = 0; name = 'World' }          # call once, after Add-UICanvasPage
Add-UICanvasLabel  -Bind 'Hello {name}, count is {count}'  # computed template (one-way; re-renders on change)
Add-UICanvasTextBox -Bind 'name'                            # two-way: typing updates state.name
Add-UICanvasLabel  -Bind 'count'                            # one-way display of a key
Add-UICanvasButton '+1' -Action { Set-UICanvasState count ((Get-UICanvasState count) + 1) }
Watch-UICanvasState -Key 'count' -Action { if ((Get-UICanvasState count) -ge 5) { Show-UICanvasToast 'High!' } }
```
- `-Bind 'key'` = bind a control to a state key (two-way on inputs: TextBox/ComboBox/Checkbox/Slider/Toggle/ListBox/DatePicker).
- `-Bind '...{key}...'` = a one-way computed template (re-renders when any referenced key changes).
- `Set-/Get-UICanvasState`, `Watch-UICanvasState` — mutate / read / react. The store is shared across pages.
- The imperative API (`Set-UICanvasValue` etc.) still works; reactivity is additive.

## Collection binding (reactive lists)
Bind a DataGrid's rows to a state **list** — mutate the list and the grid auto-adds/removes rows.
```powershell
New-UICanvasState @{ rows = @( @{ Host='web-01'; Role='Web' } ) }
Add-UICanvasDataGrid -Name grid -BindItems 'rows'        # ItemsSource follows state.rows
# ...in any action:
$r = @(Get-UICanvasState rows); $r += @{ Host='node-02'; Role='Worker' }
Set-UICanvasState rows $r                                 # grid rebuilds itself
```
- `-BindItems 'key'` (DataGrid) — `ItemsSource` tracks a state list; rows are coerced from `[pscustomobject]`/hashtable/dictionary rows. Columns auto-generate from the data.
- Scalar `-Bind` (above) and collection `-BindItems` compose freely; pair with a `Watch-UICanvasState` for side-effects.

## Charts
`Add-UICanvasChartCard -Labels @(...) -Values @(...)` renders an interactive chart:
- `-Type Bar` (default) **| Line | Area | Donut | Sparkline**. Bars grow in (animated); line/area draw on left-to-right; `-Spline` curves them; donut shows a centred total + value/percent legend; sparkline is a compact axis-less trend.
- **Multi-series:** `-Datasets @(@{ Name='req/s'; Color='#38BDF8'; Values=@(...) }, @{ Name='errors'; ... })` → grouped bars or overlaid lines with a multi-entry legend.
- **Reactive:** `-Bind 'key'` makes the chart redraw from the state store — push a number array (replaces the series) or a datasets array (replaces all series) via `Set-UICanvasState`. Combine with a `-Refresh` ticker for a live dashboard.
- **Gridlines + a y-axis** scaled to a "nice" maximum; **tooltips**, bar **value labels**, gradient fills, **hover glow**; empty data shows a "No data" placeholder.
- `-Series 'name'` legend label (single series); `-Foreground` series color; `-ChartHeight` plot height.

## Theme presets
`Set-UITheme` takes one-call presets in addition to slot overrides:
- `-Preset Dark | Light | Midnight | Slate` — a complete curated palette (also sets the base mode).
- `-Accent Indigo | Emerald | Sky | Amber | Rose | Violet | Cyan | Orange` — recolors just the accent.
- Explicit `-Theme @{ ... }` slots still win, e.g. `Set-UITheme -Preset Slate -Accent Sky -Theme @{ CardBackground = '#10192E' }`.

## Empty / themed-chrome niceties
- **Tooltips** are themed app-wide (dark card, not the white OS popup).
- **DataGrid** shows a centred "No data" placeholder when it has no rows (incl. reactive `-BindItems`).

## Markdown & hyperlinks
`Add-UICanvasMarkdown -Text <md>` (or `-Path file.md`) renders to a native WPF FlowDocument (no browser needed):
- Headings (`#`/`##`/`###`), **bold**, *italic*, `inline code`, fenced ` ``` ` code blocks, `> blockquotes`, `---` rules.
- Unordered (`-`/`*`) and ordered (`1.`) lists.
- **Links** `[text](url)` and **images** `![alt](path)`. An image on its own line is a figure (column width, alt text as
  its caption); inside a sentence it is icon-sized. Relative paths resolve beside the `-Path` file, or in `-BasePath`
  for `-Text`; a missing image shows its alt text.
- `Add-UICanvasHyperlink -NavigateUri <url>` is a standalone link control.
- **Security:** links open via the shell only for safe schemes (`http`/`https`/`mailto`/`file`); anything else is blocked and logged, so a crafted link can't launch an executable or custom protocol.

## Keyboard shortcuts
`Add-UICanvasShortcut -Key 'Ctrl+S' -Action { … } [-Async]` (gestures like `F5`, `Ctrl+Shift+D`) — invisible; fires
its action on the gesture anywhere in the window.

## Async (the background lane)
- `-Async` on `Add-UICanvasButton`, `Add-UICanvasShortcut`, `Add-UICanvasControl`, `Add-UICanvasPanel`/`Card`
  (`-Action`) and `Watch-UICanvasState`, or `Async = $true` on a toolbar action, footer link or menu item: the
  action runs as a background job named after the control (its own runspace + thread); the control is disabled
  until it ends, and a click while it runs is refused with a toast.
- `Start-UICanvasAsync { ... } [-Name] [-Label] [-PassThru]` — the same from inside any action or hook.
- `Get-UICanvasAsync` — the running jobs (Name, Label, Started, Seconds, Stopping); `Stop-UICanvasAsync <name>` —
  cooperative stop, returns at once.

The contract: the block travels as **text** to a fresh runspace (no gate variables, no closures, no `$using:`;
the runtime cmdlets and the `-Backend` functions are there);
results come back only through `Set-UICanvasState` / `Set-UICanvasValue` / `Set-UICanvasProperty`; one job per
name; every error is logged under the job's name and the first is toasted; stop is cooperative and closing the
window stops every job. Use it for any action that takes more than a moment.

## Toasts & dialogs
- `Show-UICanvasToast -Message [-Severity info|success|warning|error] [-Duration 3000]` — transient notification.
- `Show-UICanvasDialog -Message [-Title] [-Prompt -DefaultValue] [-OkLabel] [-CancelLabel]` — modal; returns the
  entered text (`-Prompt` + OK), `$true` (confirm + OK), or `$null` (Cancel).

## Editing in VS Code
Write actions and the backend in VS Code with the PowerShell extension (`ms-vscode.powershell`); it brings syntax
colouring, IntelliSense, PSScriptAnalyzer and the debugger.
- **Completion comes with the module.** Wherever `PoshUI.Canvas` is imported (put `Import-Module PoshUI.Canvas` at the
  top of the script), Tab completes values from the script being edited, inside action blocks too:
  - `-Name` of `Set-UICanvasProperty` / `Set-UICanvasValue` / `Get-UICanvasValue` / `Set-UICanvasAnimate` and
    `Show-UICanvasFlyout -Target`: every control the script names;
  - `-Property`: the properties the engine sets by name (`Text`, `Visible`, `Enabled`, `Background`, ...); for
    `Set-UICanvasAnimate`, the animatable ones;
  - `Get-` / `Set-UICanvasState`, `Watch-UICanvasState`: keys from `New-UICanvasState`, `Set-UICanvasState`, `-Bind`
    and `-BindItems`;
  - `Show-UICanvasPage`: page titles; `Show-UICanvasWindow`: windows; `Stop-UICanvasAsync`: job names;
    `-Severity` and `-Easing`: their values.

  Completion reads the script's syntax tree and runs nothing. Names built at run time (`"${prefix}_grid"`) are not
  known to it.
- **Snippets.** `Install-PoshUIVSCode -Path <project>` writes `.vscode\poshui.code-snippets` and recommends the
  PowerShell extension in `.vscode\extensions.json`. Type `poshui-` in a `.ps1`: `poshui-app`, `poshui-backend`, `poshui-page`,
  `poshui-action`, `poshui-async`, `poshui-confirm`, `poshui-refresh`, `poshui-state`, `poshui-set`, `poshui-toast`,
  `poshui-baked`. An existing snippets file that you changed is kept unless `-Force`.
- **Your own functions.** VS Code completes a function only when its session has it defined, and your backend is
  loaded by PoshUI in the app, not in the editor. `Install-PoshUIVSCode -Path <project> -Backend .\Ops.ps1
  -AddToProfile` writes `.vscode\poshui-backend.json` and adds a marked block to the VS Code PowerShell profile
  (Windows PowerShell and PowerShell 7): in a project with that file, each backend function gets an empty
  stand-in with its real parameters, so `Get-DiskReport -Comp<Tab>` completes. Nothing in the backend runs in the
  editor. Restart the PowerShell session after the backend gains a function; running the command again replaces
  the block and leaves the rest of the profile alone.
- **Portable.** VS Code's portable mode (the zip plus a `data` folder) and an offline `.vsix` of the PowerShell
  extension work on a machine with no internet access.

## Diagnostics
Would-be-silent failures (unknown control name, unsettable property, async errors) are logged to the engine log as
`[diag] …`. Set `POSHUI_CANVAS_DIAG=1` to also **toast** them while developing. The smoke harness
(`PoshUI\Examples\Smoke-Test.ps1`) launches each demo headless and fails on any `[diag]`/exception (exit code for CI).

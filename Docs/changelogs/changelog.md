# Version History

All notable changes to the PoshUI project are documented here.

## [2.0.1] - 2026-12-27

### Added
- **Input colours of their own in the Fluent look.** Text fields, password fields and drop-downs draw from
  `FluentInputFillBrush`, `FluentInputHoverBrush`, `FluentInputFocusBrush`, `FluentInputStrokeBrush`,
  `FluentInputForegroundBrush` and `FluentInputPlaceholderBrush`, so `Set-UITheme` can give inputs a different
  surface from buttons and page text (white fields on a dark page, for example). Unset, they follow the shared
  control colours and nothing changes.
- **File and folder dialogs where the Explorer shell is missing (WinPE).** `Select-UICanvasFolder` and
  `Select-UICanvasFile` fall back from the Explorer-style dialog to the classic common dialog, then to the
  engine-drawn list, and every dialog is owned by the active window so it cannot open behind the app.
  `POSHUI_DIALOGS=Native|Classic|Wpf` picks the first kind to try.
- **`POSHUI_HIDE_BACK=1`** hides the title-bar back button, for an app that has a Back button of its own.

### Fixed
- **Engine workflow steps:** a step no longer fails because of an error it silenced on purpose
  (`-ErrorAction SilentlyContinue` under Windows PowerShell 5.1).
- **Engine workflow resume:** a `-StateFile` written as `{ "name": ..., "completed": N }` is read on resume, so
  steps shown as done are not run again.
## [2.0.0] - 2026-12-18

One module, one engine. PoshUI 2.0 is PoshUI.Canvas and PoshUI.exe; the three modules that rendered through
compiled views are gone, and the engine that carried both worlds is half the size it was. Canvas scripts written
for 1.5 run unchanged. 1.5.1 was the last release with the three modules.

### Removed
- **PoshUI.Wizard, PoshUI.Dashboard and PoshUI.Workflow**, their engine views, view models, services and model
  fields, their tests, doc pages, examples and release-package entries. Git history keeps them; 1.5.1 is the
  release to use for a script that still needs them. `Add-UICanvasWorkflow -Engine` keeps the engine-native
  workflow runner (steps on their own runspace, retry, timeouts, skip conditions, reboot-resume).
- The engine's `.ps1` input (reflection over a script's `param()` block) and the `--unrestricted` switch. The
  engine takes one input: a Canvas definition (`.json`).
- The `Events` list on a control in the definition: the engine fires by the presence of `Action` and `OnChange`.

### Changed
- **Data goes over as objects.** The engine reads the definition with its own bounded parser (nesting 64, 10 MB,
  a typed error naming the position of bad input) instead of a serializer that could not carry nested values.
  A `-Properties` value may nest (hashtables, arrays, PSCustomObjects) up to 16 levels; deeper is left out with
  a warning instead of the old "nested values do not round-trip" warning. `-Items`, `-Nodes`, `-Datasets`,
  toolbar `-Links`/`-Actions`, footer `-Links`, menu `-Items`, `New-UICanvasState`, `New-UICanvasWindow -Content`
  and `-Engine` workflow steps travel as objects; the engine still reads the 1.5 `*Json` string keys in 2.0 (they
  go in a later release). A 1.5 definition still loads: unknown keys are ignored.
- **DataGrid rows are projected** to the `-Columns` (or the first row's properties) as scalars before they leave
  the script, so a `Get-Process` or `Import-Csv` row no longer drags its object graph into the definition.
- **App mode hands the definition over in-process.** A script running inside its own app (`New-PoshUIApp`) gives
  the engine the definition as the objects it already is and gets the values straight back: no definition or
  result file in `%TEMP%`. A launcher built before 2.0 still gets the file hand-off.
- **Gated actions toast their first error.** An `-Action`, `-OnChange` or state watcher that writes an error no
  longer fails only into the log. `-Refresh` ticks stay log-only.
- `Add-UICanvasScriptCard` is built on `-Async` (below) instead of wrapping its script in `Start-UICanvasAsync`.
- The engine assembly's description no longer calls itself the legacy version; version 2.0.0.0. The module
  requires engine 2.0.0.
- **One island rule set.** Strict trust, the designer's XAML import and design packs now check markup with the
  same scanner (`TrustPolicy.ScanIslandMarkup`), which reads the XML and so also refuses `XmlDataProvider`,
  `WebBrowser`, `Frame`, `x:Class`, a renamed `x:` prefix, a `ResourceDictionary` with a `Source`, a DTD and a
  processing instruction. The designer notes on import when strict trust would refuse an island.
- **The duplicate-name warning reports only a different control.** Declaring the same control again under its
  name (a step window on every page that runs its workflow) is no longer reported; a second control that differs
  is, and the warning now says so.
- **No runtime-cmdlet warnings while a page is built.** A `-Refresh` hook (or any `-Label`/`-Value`/`-Choices`
  scriptblock) runs once at build time for its first value; the runtime cmdlets it calls no longer warn then. Called
  directly outside the app, they still do.
- **Each authoring report is logged once per run.** An unused property, an island's strict-trust note and the
  engine signature line were repeated on every page build (dozens of times in one session); each now appears once.
- **A label honours `TextWrapping`.** Labels still wrap by default; `-Properties @{ TextWrapping = 'NoWrap' }`
  turns it off.
- A `BackgroundImage` with `BackgroundOpacity` below 1 is laid over the card's own colour or gradient. Before,
  it replaced the colour and faded to whatever was behind the card.
- DataGrid cells with `-Columns` end in an ellipsis when the text does not fit.

### Added
- **The async lane, as a contract.** `-Async` on `Add-UICanvasButton`, `Add-UICanvasShortcut`,
  `Add-UICanvasControl`, `Add-UICanvasPanel`/`Card` (`-Action`) and `Watch-UICanvasState`, and `Async = $true` on
  a toolbar action, footer link or menu item, runs that action as a background job named after the control: its
  own runspace, the control disabled until it ends, a second start while it runs refused with a toast.
  `Start-UICanvasAsync` gained `-Name`, `-Label` and `-PassThru`; `Stop-UICanvasAsync` (cooperative) and
  `Get-UICanvasAsync` (Name, Label, Started, Seconds, Stopping) are new. The contract: the block travels as text
  to a fresh runspace (no gate variables, no closures, no `$using:`); results come back only through
  `Set-UICanvasState` / `Set-UICanvasValue` / `Set-UICanvasProperty`; one job per name; every error is logged
  under the job's name and the first is toasted; closing the window stops every job.
- **Strict trust**, opt-in: `POSHUI_TRUST=strict` or `"Trust": "Strict"` in an app's `.app.json` refuses island
  markup that can reach code (`x:Code`, `ObjectDataProvider`, `clr-namespace:`, `x:FactoryMethod`, `x:Static`)
  with a chip and an audit entry, keeps island and markdown `-Path` reads inside the app folder, turns the
  reflection fallback of `Set-UICanvasProperty` off, and audits an unsigned engine. At default trust the same
  markup is built with a warning in the log.
- **The engine's signature is checked**: the module warns at import when the engine it would launch is not the
  signed build (`POSHUI_SKIP_SIGCHECK=1` silences it for a development build); the engine checks its own
  Authenticode signature at startup (`POSHUI_SIGNATURE_MODE`: Disabled in debug builds, Warn in release builds,
  Enforce refuses to start unsigned).
- A test harness for the engine itself (`Tests\Test-CanvasEngine.ps1`, the `EngineTests` gate task) and a window
  smoke test of the async lane (`Tests\Test-CanvasAsync.ps1`, the `AsyncSmoke` task).
- **Backend files in every action.** `New-PoshUICanvas -Backend .\Ops.ps1[, .\More.psm1]` loads the app's own
  functions into the action runspace (before the first action), each `-Async` job and an `-Engine` workflow, so
  actions call them directly instead of baking paths and dot-sources into generated code. Relative paths resolve
  against the calling script; a file that fails to load is logged and toasted once, and the others still load;
  strict trust keeps the files inside the app folder.
- **Editing in VS Code.** Tab completion for the runtime cmdlets, in VS Code or any PowerShell host: control names,
  settable properties, state keys, pages, windows, async job names, toast severities and easings, taken from the
  script being edited (inside action blocks too) without running it. `Install-PoshUIVSCode` writes PoshUI snippets
  and a PowerShell-extension recommendation into a project's `.vscode` folder.
- **Canvas controls inside XAML islands.** `Add-UICanvasXaml -Slots @{ name = { Add-UICanvas* ... } }` fills a
  named `ContentControl`, `Border` or `Panel` in the markup with controls the engine builds, so `-Action`, `-Async`,
  `-Bind`, validation and toasts work inside a layout written in XAML.
- **Island parts bound to state.** `Add-UICanvasXaml -Bind @{ part = 'key' }` ties an `x:Name`'d part to reactive
  state like `-Bind` on a control: two-way for inputs, a `{key}` template for text.
- **Designer:** importing a `.xaml` file from a WPF project unwraps a `Window`/`Page`/`UserControl` root, removes
  `x:Class`, and turns each event handler attribute into an `-Actions` stub; empty named hosts become slots you
  drop controls into in the tree, and the preview traces slot controls to their lines.
- **Completion of your own backend functions in VS Code.** `Install-PoshUIVSCode -Backend .\Ops.ps1` writes
  `.vscode\poshui-backend.json`; `-AddToProfile` adds a marked block to the VS Code PowerShell profile that, in a
  project with that file, defines an empty stand-in (same name and parameters, no body) for each backend
  function, so the editor completes them. Nothing in the backend runs in the editor; a second run replaces the
  block and leaves the rest of the profile alone.
- **Projects: XAML pages with a script beside each.** `Show-PoshUIProject <folder>` runs an app that is a folder:
  `Pages\<Name>.xaml` is a page and `Pages\<Name>.ps1` says what its named elements do. `App.psd1` (optional) holds
  the title, look, page list, `Library` function files and colours. `New-PoshUIProject` writes a starter folder. The
  look's control styles apply to plain `<Button>`, `<TextBox>`, `<ListBox>` and the other common controls. A page
  file cannot hold code: markup that reaches .NET types by name is refused at every trust level.
- **`Register-UIAction`** (in a page script) runs a script on a named element's own event, or on any event by name
  (`Register-UIAction NameBox KeyDown { ... }`). The script sees `$UIEvent` (Name, Event, Value, Args, Page).
  **`Register-UIPageLoaded`** runs a script every time the page is shown. Each page script has its own scope.
- **Keyboard and screen readers.** Navigation items and the title-bar buttons have names a screen reader says. The
  Fluent look draws a focus ring on every control when focus comes from the keyboard (buttons, check boxes, radio
  buttons, toggles, tabs, sliders, combo boxes, list and tree items, expanders), and the shell draws one on its own
  buttons. Tab no longer stops on the page's scroll area or on the navigation list itself, and skips Minimize,
  Maximize and Close. The arrow keys move between navigation items. Alt+Left goes back.
- **Announcements.** A toast and the status line are read out by a screen reader as they appear (an error at once).
  A text marked `AutomationProperties.LiveSetting` in a XAML page is announced when `Set-UICanvasProperty` or
  `Set-UICanvasValue` changes it. A project page whose inputs have no name for a screen reader is reported in the log.
- **Short runtime names:** `Get-UIValue`, `Set-UIValue`, `Set-UIProperty`, `Show-UIPage`, `Start-UIAsync`.
- **Templated lists.** `Set-UICanvasProperty <list> ItemsSource <rows>` on a list that has an `ItemTemplate` gives
  the template rows that bind by name at any depth, lists inside rows included (`{Binding Name}`, `{Binding [Name]}`).
  A `DataGrid` or a list with no template gets a flat table as before. Setting `ItemsSource` now also works under
  strict trust.
- **The Fluent look.** `New-PoshUICanvas -Look Fluent` draws the window, the navigation and the controls the
  Windows 11 way: the Windows 11 light and dark colours, the Windows accent colour, Segoe UI Variable, and Mica
  behind the window on Windows 11 22H2 or later. `-Look Classic` stays the default and is unchanged. `-Theme`,
  the title-bar toggle and `Set-UICanvasTheme` work as before. `Set-UITheme @{ AccentColor = ... }` sets a
  custom accent, and `-Light`/`-Dark` sets give your own colours per mode. `POSHUI_FLUENT_MICA=0` turns Mica off;
  `POSHUI_FLUENT_ACCENT=default` uses Windows' default blue.
- **Theme keys as colours.** A colour written as a theme key in braces (`-Foreground '{SuccessBrush}'`) follows
  light and dark, the look and `Set-UITheme`. It works wherever a control takes a colour, including chart
  series and gradient ends.
- **`Set-UITheme` takes resource keys.** A key that ends in `Brush` (for example `FluentControlFillBrush`) is
  applied as it is, for colours no slot covers. New key `NavBadgeForegroundBrush`.
- **`Add-UICanvasCarousel`.** One slide on show at a time; each direct child is a slide. Its value is the
  index of the slide (`Get-UICanvasValue`, `Set-UICanvasValue`, `-OnChange`). Options: `-SelectedIndex`,
  `-AutoAdvance <seconds>`, `-NoLoop`, `-HidePips`, `-HideArrows`, `-Vertical` and
  `-Transition Slide|Fade|Entrance|DrillIn|None`.
- **`Set-UICanvasPageBadge`** puts a count or a word on a page's navigation item, and **`Set-UICanvasStatus`**
  shows one line of status under the page.
- **Back.** `Show-UICanvasPage -Back` returns to the page shown before. The Fluent look adds a Back button to
  the title bar.
- **Detail pages.** `Add-UICanvasPage -Hidden` keeps a page out of the navigation; `-Parent` names the page
  whose navigation item stays selected while it shows.
- **Card and panel backgrounds.** `GradientFrom` / `GradientTo` / `GradientAngle` for a two-colour gradient,
  and `ClipContent` to cut the content to the rounded corners.
- **Rounded pictures.** `CornerRadius` on `Add-UICanvasImage`; half the size or more gives a circle.
- **Label `TextTrimming`** (`CharacterEllipsis` or `WordEllipsis`): text that does not fit ends in an ellipsis.
- **`Add-UICanvasListBox -Multiple`**: several items can be picked; the value is the picked items.

### Fixed
- **A password field shows its placeholder.** `Add-UICanvasPassword -Placeholder` always sent the hint, but the
  field never drew it. It now shows while the field is empty, in the masked and the revealed view.
- **Strict trust accepts the WindowChrome mapping.** `xmlns:shell="clr-namespace:System.Windows.Shell;assembly=PresentationFramework"`
  for `shell:WindowChrome.IsHitTestVisibleInChrome` - the pattern the guide gives for buttons in a chromeless
  toolbar - is allowed; any other type from that namespace, and any other mapping, is still refused.

### Security
- The definition file the module writes to `%TEMP%\PoshUI` has a random name and an ACL naming the current user
  alone; the folder has inheritance off. The result file, the test probe and a workflow's resume state are
  written by the engine the same way. The probe masks password fields.
- Every value the module bakes into generated code (a `-NavigateTo` title, a wizard `-Next`, a `-Require` name,
  a picker caption or filter, a page name in a toolbar, footer or menu entry) goes through one escape and arrives
  as a single string constant; a composite cmdlet's `-Name` may not contain a quote or a line break.
- Password values keep travelling DPAPI-protected (current user) and arrive as `SecureString`; a corrupt token
  yields an empty `SecureString`, never the token text.
- **A project can be sealed.** `Protect-PoshUIProject` writes `App.cat`, a catalog of every file in the project
  folder, for you to sign. `Show-PoshUIProject -RequireSigned` (also `POSHUI_REQUIRE_SIGNED=1`, or
  `RequireSigned = $true` in `App.psd1`) starts the project only when that catalog carries a trusted signature and
  the folder matches it exactly, and only on the signed engine. The engine then holds every page, page script and
  library file to the hash that was checked, and refuses one that changes while the app runs.
- **The signed release starts only the signed engine.** The module files in the release package are signed, so the
  module can load under an AllSigned execution policy once you trust the publisher (PowerShell asks the first
  time). When the module is the signed one it refuses to start an
  engine whose signature is not valid (`POSHUI_SIGNATURE_MODE=Warn` allows it). A source checkout keeps the
  warning.
- A project's `App.psd1` is read as data and never run, and a project page's XAML is held to the strict markup
  rule at every trust level.

### Later
- Run-time add and remove of controls, and an engine install with a version pin, are the next model-level
  pieces; they come on the cleaned engine, not in 2.0.
- The `*Json` string keys the engine still reads for 1.5 definitions go in a later release.

## 1.5.3 - 2026-11-06 (not published; shipped with 2.0.0)

### Fixed
- **Both themes now declare the same keys.** `PrimaryBrush`, `SuccessBrush`, `DividerBrush`, the grey palette, the
  spacing and shadow keys lived only in the light theme file, and `AccentBrush` only in the dark one, so a style, an
  island or a script that named a key from the other file went unstyled when the theme flipped. Every key is in both
  files now, with dark values where it matters (brighter semantic colours, deeper shadows).
- **A named part inside a XAML island reports what it does, not clicks alone.** Its `-Actions` entry now runs on a
  text change for an input, a selection for a list, grid or tree, a value for a slider or date picker, and a click
  for a button as before. A `TreeView` part also reports its selected header as its value.
- **`Add-UICanvasXaml -Path` resolves a relative path against the calling script's folder** (a dot-sourced file's
  own), not the engine's working folder, which depended on where the app was launched from.
- **A control that fails to build is no longer dropped in silence.** It is logged with its type, name and the
  reason, and a red chip stands where it would have been. One bad child no longer blanks a whole layout page.
- **Absolute pages get the same unused-property report as layout pages** (`[unused property]` in the log).
- **A second control with a -Name already in use is reported as it is added**, naming both pages: at run time the
  app keeps one registry of names and the last one silently wins.
- **`Dock='Fill'` marks the child that fills a Dock layout**, wherever it is written; a helper declared after the
  body no longer takes the fill from it.
- **The definition is always handed to the engine as UTF-8 without a BOM, and the engine starts in the script's
  current folder**, so relative paths in the definition resolve where the author stands on every host.

### Changed
- The module's private helper is `_AddCanvasControl` (was `Add-UICanvasControlInternal`): a private function no
  longer looks like a cmdlet to anything that matches `Add-UICanvas*`.
- The module requires engine 1.5.3 (the island events and `Dock='Fill'` live there).

## 1.5.2 - 2026-11-03 (not published; shipped with 2.0.0)

### Fixed
- **A second copy of an app failed to start while the first was running.** The engine opened its log
  (`PoshUI.log`, `CommandLog.txt` and the debug logs) without sharing, so a second process in the same log
  folder stopped at "Application startup error: The process cannot access the file ... because it is being
  used by another process". That blocked double-clicking a shortcut twice, a restart that keeps the old window
  up until the new one shows, and two apps sharing a `LogDirectory`. The log files are now opened shared and
  every line is appended at the file's current end under a cross-process lock, so any number of copies write
  the same file without losing or overwriting each other's lines. The line format is unchanged. A file that is
  genuinely locked (an editor, a backup agent) no longer stops the start either: that run logs to
  `PoshUI.<pid>.log` beside it and says why on its first line. Log rotation at 10 MB waits for a start that
  finds the file free rather than failing part-way while another copy writes it. An app's own output log
  (`<Name>.log`) and the crash log are appended shared the same way.
- **A page's refresh hooks ticked several times a second and starved each other; a bound grid came back empty
  on a revisit.** Controls nested in a page registered once per nesting level, so a `-Refresh 1` label three
  levels down ran on four timers, every visit added another set that never stopped, and a tick that found the
  runspace busy was dropped - so the hook with the most work lost nearly every round (one app's run history took
  10+ seconds to fill, and stayed at "No data" after leaving and returning, because `New-UICanvasState` reset
  its rows on each visit). Each control now registers once; a page's timers, state watchers and shortcuts are
  dropped when the next page registers, and its timers pause while its view is off screen and resume with a
  fresh evaluation when it is back; a secondary window's timers, watchers and shortcuts go when it closes; a
  tick waits for the runspace (one in progress and one waiting per hook) instead of being skipped, so a page
  shown from a button action gets its first values as soon as the action returns; and `New-UICanvasState`
  seeds only keys that do not exist yet. `--debug` logs each hook's run and its cost.

## [1.5.1] - 2026-10-17

An example-and-fixes release: **Launchpad**, an example app laid out as a project, plus fixes for data grids,
light/dark switching, the folder dialog, the number field and app launchers. Existing scripts run unchanged; one new parameter, `Add-UICanvasMarkdown -BasePath`.

### Added
- **Launchpad example** (`Examples\Launchpad\` in the release package). A learning example: a small app built
  the way a PoshUI project should be: a front end that only draws, a back end in `lib\` with no UI cmdlets, a
  `Content\` folder other people drop scripts and workflows into, `config.psd1`, a `Check.ps1` gate, 30 Pester
  tests for the engine, a launcher exe, a live light/dark theme in one file and a launch-sequence splash.
  Scripts get a form from their `param()` block (text, number, toggle, dropdown, file and folder pickers) and
  their how-to beside them. Workflows chain scripts with decisions: routing on results, questions, mid-run
  input, review-and-pick, and approvals that can wait and resume later, even after a restart. Activity keeps
  every run with each step's output; Settings clears the history and opens the app's folders. Drop-ins are checked (names, required values, `Read-Host`); `RequireSigned`
  and `TimeoutMinutes` settings and a Cancel button cover safety. Guide: [Structuring an App](../agent/17-structuring-an-app.md).
- `Add-UICanvasDataGrid -Properties @{ SelectionMode = 'Multiple' }`: Ctrl/Shift-click selection.
  `Get-UICanvasValue` returns the selected rows; setting `$true` selects all, `$null` clears.
- The release package ships the example launchers (`Launchpad.exe`, `Hello.exe`) pre-built. They are
  unchanged copies of the signed `PoshUI.exe`, so they carry its signature.

### Fixed
- **Light/dark switching stopped part-way on any page with a data grid.** The grid's styles froze the shared
  theme brushes that 1.5.0 introduced, so the next switch threw ("read-only state") and left cards, text and the
  grid in the old theme while the page and title bar changed. Theme brushes in styles are now passed by binding
  and never frozen, and a frozen brush is skipped and replaced rather than stopping the switch.
- **Data grid rows were unreadable** ([#10](https://github.com/Kanders-II/PoshUI/issues/10)). Every other row
  was a fixed dark navy, unreadable in light mode and off-theme in dark. Stripes, hover and selection are now
  tints of the theme's own text and accent colours and follow a light/dark switch;
  `-Properties @{ AlternatingRowBackground = 'None' }` (or a colour) overrides them.
- **Data grid columns collapsed** when the page gave the grid no width (a Canvas-layout page, a stack row):
  headers disappeared and cells clipped to two letters. Columns now size to their content there and still fill
  the width when the grid has one. Cell text is vertically centred and inset.
- **An app launched from PowerShell 7 could not find built-in cmdlets.** `MyApp.exe` started from a `pwsh`
  console, deploy script or installer inherited PowerShell 7's module path, so `Import-PowerShellDataFile` and
  other built-ins were "not recognized". The launcher now uses Windows PowerShell's module path for the app.
- **The folder picker opened the legacy "Browse For Folder" tree.** `Add-UICanvasFolderPicker` and
  `Select-UICanvasFolder` now use the Explorer-style folder dialog (IFileDialog), as the wizard does.
- **The number field's up/down buttons were unthemed system buttons.** They are now flat chevrons inside the
  field's right edge, in the theme's colours, with a hover tint.
- **Markdown images now work for how-tos.** A relative image path was resolved against the app's working folder,
  so `![diagram](diagram.png)` next to a `.md` never loaded. It is now found beside the `-Path` file (or in the
  new `-BasePath` for `-Text` markdown). An image on a line of its own is shown as a figure, column-wide with its
  alt text as a caption; inside a sentence it is icon-sized; a missing one shows its alt text.
- **Secondary windows had a white Windows title bar on a dark app.** `New-UICanvasWindow` windows that keep the
  OS title bar now get Windows' dark title bar in dark mode and, on Windows 11, the theme's own colours, and they
  follow a light/dark switch while open. The markdown viewer's scrollbar is the themed thin one.
- **`Examples\App-Launcher\Hello.ps1` shipped with two commands joined on one line** in 1.5.0, so `Hello.exe`
  opened with only its label. Fixed.

### Changed
- `PoshUI.Canvas` 1.5.0 -> 1.5.1; it requires engine 1.5.1 for the fixes above.

## [1.5.0] - 2026-10-15

Ship a Canvas script as its own app with `New-PoshUIApp`, and switch light/dark in place. Existing scripts run unchanged.

### Added
- **App launcher.** `PoshUI.exe` can now be an app's own launcher. `New-PoshUIApp -Config MyApp.app.json
  -Destination <folder>` writes `MyApp.exe` (PoshUI.exe copied byte for byte, so a signed engine stays signed and
  app builds never need signing), `MyApp.exe.config` and `MyApp.app.json`. The settings name the script, its
  arguments, whether it needs administrator rights (UAC relaunch), its icon (`.ico` or square `.png`, used on the
  window, taskbar and shortcuts) and its log folder. Double-clicking `MyApp.exe` runs the script inside PoshUI -
  no `powershell.exe`, no console window - and `Show-PoshUICanvas` opens its window in that same process. The
  script's exit code becomes the process exit code; output goes to the app's log, and a failure before any window
  appears is shown in a message box. `MyApp.exe --create-shortcuts [--all-users]` / `--remove-shortcuts` manage
  Desktop and Start-menu shortcuts with the app's icon. Optional `-StampIcon [-Sign]` writes the icon (and the UAC
  shield) into the exe itself. Paths in the settings must stay inside the app folder.
- **Switch light/dark while the app runs.** `Set-UICanvasTheme Light|Dark|Toggle` and `Get-UICanvasTheme`
  switch the theme in place - nothing restarts, nothing typed is lost. Every theme brush the canvas uses is live,
  so cards, text, inputs and author colours all follow the switch.
- **Colour maps.** `Set-UITheme -ColorMap @{ '#0A0E14' = '#8E939E'; ... } [-ColorMapMode Light] [-KeepGlow]`
  lets an app written in one palette recolour its own hex colours in the other theme, glows and gradients
  included, without a second copy of the UI.

### Fixed
- **Cards did not follow a theme toggle** ([#7](https://github.com/Kanders-II/PoshUI/issues/7)).
  `Add-UICanvasCard` read its background from the theme once, when the page was built, so after toggling light/dark
  from the title bar the card kept the old colour until you navigated away and back. Cards, text and every other
  themed brush now update immediately on the page that is open, and pages built later use the current theme.
- **Tabs are themed.** `Add-UICanvasTabs` drew the stock light Windows tab control - a white page with pale
  headers, unreadable in a dark app. Tabs now follow `Set-UITheme`: an accent underline on the selected header,
  a hairline under the strip, and each page on the surface the tabs sit on.
- **Buttons inside a modal window run.** `Show-UICanvasWindow` on a `-Modal` window held the app's action queue
  until the window closed, so the modal's own buttons - `Close-UICanvasWindow` included - never ran. The dialog is
  now scheduled rather than shown inline: the main window is still disabled while it is open, and
  `Show-UICanvasWindow` returns immediately for modal and non-modal windows alike.

### Documentation
- The full Canvas guide is on the documentation site: design paradigms, twelve app blueprints, visual design and
  the app shell, staging and delivery, plus reference for secondary windows, toolbar, footer, menu, tabs,
  splitter, Viewbox, the elapsed clock, `-NavigateTo` and `-Quiet`.

## [1.4.1] - 2026-09-22

![PoshUI Canvas release showcase](/canvas-showcase.gif)

A polish release for Canvas. No cmdlet or parameter changed, so existing scripts run as they are. Every app that
uses `Add-UICanvasDatePicker` gets the new look automatically. `PoshUI.Canvas` moves from 1.3.0 to **1.4.1**, so
the module and engine versions match again.

This is also the **first signed release package since 1.3.1**. 1.4.0 was never packaged, so the 1.4.1 download
is the first to include PoshUI.Canvas and everything listed under [1.4.0](#_1-4-0-2026-09-13) below.

### A date picker that belongs in a dark app

The old picker had no style of its own, so Canvas fell back to the stock Windows one. That meant:

- a hard-coded white border around the text;
- the old gradient calendar icon;
- faint text on a translucent fill;
- a **light** calendar popup, even inside a dark app.

Colours set on the outer control never reached the calendar inside it.

Every part is now themed through `Set-UITheme` and follows light and dark mode:

- full-contrast day numbers;
- an accent-filled selected day and a ring on today;
- dimmed days from neighbouring months;
- chevron paging, and month and year views to match;
- an accent border when the field has focus.

### Release showcase

`Examples\Showcase-Release.ps1` in the release package shows Canvas at full stretch. An animated splash reveals the PoshUI lockup, then
hands off to four sections behind a left icon rail (also `Ctrl+1` to `Ctrl+4`):

- **Overview**: a hero panel, clickable explore cards and live metrics.
- **Charts**: bound to state. Push new data and watch every chart animate again.
- **Motion**: sixteen demos of movement, from `Set-UICanvasAnimate` easings, glow and spin, through to a 3D
  cube, motion along a curve, colour animation and a particle field in XAML islands.
- **Forms**: two-way binding, validation feedback and the new calendar.

```powershell
# from the extracted release folder
powershell -NoProfile -STA -File .\Examples\Showcase-Release.ps1
```

### Motion guide

A new chapter, **[Animation & Motion](../agent/16-animation-and-motion.md)**, covers:

- what the engine animates for you, and where that stops;
- the XAML-island contract: storyboards must start themselves;
- the property paths that work, with a technique catalogue;
- easing and timing guidance;
- sequencing across pages;
- how to check that an animation works without watching it.

### Fixed

- **False `[unused property]` warning for `Clock`** on elapsed-clock labels. The diagnostic's allow-list had
  `ClockStop` but not `Clock`.
- **Garbled AI context packs.** Docs saved without a byte-order mark were read in the wrong encoding, so every
  em dash came out as `â€”`. The packs now also include every numbered agent doc.

### Known issue

Timers (`-Refresh`), state watchers and shortcuts registered on a page stay alive until the app closes, and are
registered again each time you visit that page. If users navigate around a lot, throttle your tickers. The
showcase shows the pattern.

## [1.4.0] - 2026-09-13

### PoshUI.Canvas — Free-Form Apps

A fourth module joins Wizard, Dashboard and Workflow. Where those give you an opinionated shell, **Canvas gives
you a blank page and ~85 cmdlets**: lay out anything, anywhere, in a single `.ps1`. No XAML, no MVVM, no project
scaffolding, no build step — the script *is* the application.

```powershell
Import-Module PoshUI.Canvas
New-PoshUICanvas -Title 'Hello' -Theme Dark
Add-UICanvasPage -Title 'Home' -Layout VStack
Add-UICanvasTextBox -Name who -Value 'World'
Add-UICanvasButton 'Greet' -Style Accent -Action {
    Show-UICanvasToast -Message ("Hello, " + (Get-UICanvasValue -Name who))
}
Show-PoshUICanvas
```

Canvas covers the full WPF panel set (Grid, VStack, HStack, Wrap, Dock, absolute X/Y), ~55 control types,
reactive state, charts, animation, toasts/dialogs/flyouts, secondary windows, keyboard shortcuts, and theming.
A single page can express wizard, dashboard and workflow patterns together.

### Engine-Native Workflow Runner — `Add-UICanvasWorkflow -Engine`

Canvas workflows can now run on the engine's workflow executor instead of as a composed script action. Steps
execute **on their own runspace**, off the app's serialized gate — so progress and elapsed time stay live while a
long step runs, instead of freezing until it completes.

- Per-step **`-Retry`**, **`-TimeoutSeconds`**, **`-SkipWhen`**, and `-ExpectedSeconds` (weighted overall progress)
- Engine-managed **reboot-resume** via `-StateFile` — completed steps are pre-marked and the run continues
- New **`$wf`** step context: `UpdateProgress`, `WriteOutput`, `GetValue`/`SetValue`, `SetData`/`GetData`,
  `SkipTask`, `RequestReboot`
- The executor's runspace is seeded with the Canvas runtime cmdlets, so existing step scripts work unchanged
- Opt-in: without `-Engine` the previous behavior is preserved exactly, and the rendered UI is identical either way

```powershell
Add-UICanvasWorkflowStep 'Download' -ExpectedSeconds 30 -Retry 2 -Script {
    1..10 | ForEach-Object { $wf.UpdateProgress($_ * 10, "downloading $($_*10)%"); Start-Sleep 1 }
}
Add-UICanvasWorkflow -Engine -Name deploy -AutoStart
```

### ScriptCard — On-Demand Runner (`Add-UICanvasScriptCard`)

A dashboard card that runs a script **off the UI gate** in its own runspace, with a title, live status
(Idle → Running → Done/Failed), a Run button, and a console that streams the script's output as it runs. Long
tasks no longer block live `-Refresh` cards or other actions.

```powershell
Add-UICanvasScriptCard 'Collect logs' -Detail 'Zips the last 24h' -Script {
    "starting..."; "done"
}
```

### Fixed / improved

- **`Add-UICanvasDataGrid` gained `-OnChange`**, and the engine now raises `ValueChanged` when a grid row is
  selected. Selection was always readable via `Get-UICanvasValue`, but nothing fired on select — so a grid could
  not drive a detail pane. Master/detail now works in any Canvas app.

### Native Layout Controls — Tabs, Menu, GridSplitter, Viewbox

Four controls that previously required dropping to raw XAML are now first-class cmdlets.

```powershell
Add-UICanvasTabs -Name main -Children {
    Add-UICanvasTab 'Summary' -Children { Add-UICanvasLabel 'hello' }
    Add-UICanvasTab 'Details' -Layout Grid -ColumnWidths '2*,Auto,3*' -Children {
        Add-UICanvasCard -Properties @{ Column = 0 } -Children { Add-UICanvasLabel 'left' }
        Add-UICanvasGridSplitter -Properties @{ Column = 1 }      # drag to resize both panes
        Add-UICanvasCard -Properties @{ Column = 2 } -Children { Add-UICanvasLabel 'right' }
    }
    Add-UICanvasTab 'Locked' -Disabled -Children { Add-UICanvasLabel 'unreachable' }
}
```

- **`Add-UICanvasTabs` / `Add-UICanvasTab`** — a tabbed container. Controls inside a tab are registered
  normally, so `Get-UICanvasValue`/`Set-UICanvasValue` reach them. The Tabs control's own value is the selected
  index, and `Set-UICanvasValue` also accepts a tab's header text — so you can switch tabs from any action.
- **`Add-UICanvasMenu`** — a classic menu bar from nested `-Items`, with submenus to any depth, separators
  (`Text = '-'`), keyboard-gesture hints, icons, checkable and disabled entries. Each leaf's `Action` fires
  like a button (or use `Page` to navigate).
- **`Add-UICanvasGridSplitter`** — drag handle that resizes adjacent Grid columns (or rows with
  `-Orientation Horizontal`). Place it in its own Grid cell between the two panes.
- **`Add-UICanvasViewbox`** — scales its content to fit the available space. Vector scaling, so text stays crisp.

`MediaElement` remains XAML-only via `Add-UICanvasXaml` (see
[the escape hatch](../canvas/about.md#the-escape-hatch-raw-xaml)).

### Declarative Cascading Fields (`-DependsOn` / `-OptionsScript`)

`Add-UICanvasDropdown` and `Add-UICanvasListBox` can recompute their options whenever another field changes —
no `-OnChange` wiring. Change-detected, so it never clobbers the user's current selection.

```powershell
Add-UICanvasDropdown -Name region -Choices 'US','EU','APAC'
Add-UICanvasDropdown -Name dc -DependsOn region -OptionsScript {
    switch (Get-UICanvasValue -Name region) {
        'US' { 'us-east-1','us-west-2' }  'EU' { 'eu-central-1' }  'APAC' { 'ap-southeast-1' }
    }
}
```

### Per-Monitor V2 DPI Awareness

The engine now declares **Per-Monitor V2** DPI awareness. Previously it was only System-DPI-aware: crisp at the
primary monitor's scaling, but Windows bitmap-stretched it (blurry text and controls) as soon as a window moved
to a monitor using a different scale factor, with no way to recover short of restarting.

Windows now re-renders the window at the target monitor's DPI, so it stays sharp across mixed-DPI multi-monitor
setups, adapts live when display scaling changes, and correctly scales the non-client area (title bar/borders)
and child dialogs.

Sizes in Canvas were always logical units (1/96") rather than physical pixels — see
[Sizing, DPI & multiple monitors](../canvas/about.md#sizing-dpi-multiple-monitors) for the practical
consequence: higher scaling leaves *less* logical space, so a 1080p laptop at 150% gives you only 1280×720 to
lay out in. Prefer proportional layout and set `-MinWidth`/`-MinHeight`.

### Fixed

- **A workflow using `-SkipWhen` could deadlock the whole app.** The skip condition was evaluated synchronously
  on the UI thread, so a condition that called a bridge cmdlet (e.g. `-SkipWhen '-not [bool](Get-UICanvasValue
  -Name x)'`) tried to marshal back to the very thread that was blocked waiting for it. The run froze with the
  previous step stuck on "RUNNING" and the window unresponsive. Conditions are now evaluated off the UI thread.
- **Dynamic item lists rendered as `System.Data.DataRowView`.** Setting a control's `ItemsSource` at runtime to a
  list of strings wrapped each item in a DataView, because a string exposes a `Length` property and was treated
  as a single-column row. Scalars (strings, numbers, booleans) now pass through as plain items.
- **`Get-UICanvasValue` returned `$null` for controls on a previous page.** Values entered on an earlier page are
  snapshotted when navigating away, but the lookup only searched the currently-rendered controls. It now falls
  back to that snapshot, so cross-page reads work from any action.
- Per-step progress bars and the overall gauge no longer attempt a two-way binding against read-only sources.

### Documentation

- **[About Canvas](../canvas/about.md)** — what Canvas is, how it works (authoring → engine → bridge), the four
  execution substrates, and the raw-XAML escape hatch
- **[Agent Authoring Guide](../agent/README.md)** — a self-contained context pack for building Canvas apps with
  an AI assistant, including the rules that prevent the common silent failures
- **[Capability Reference](../Canvas-Reference.md)** — terse index of every Canvas capability

## [1.3.1] - 2026-06-18

Security hardening and bug fixes. No change to the public cmdlet API.

### Security

- **Script injection in the generator closed** — `ConvertTo-UIScript` (Wizard and Workflow) now emits every
  collected value through a single escaper instead of interpolating it into the generated script.
- **The value escaper itself repaired** — its boolean branch used `return if (...)`, which threw at runtime.
- **Generated scripts are no longer written to a predictable path**, and the temp directory's restrictive ACL is
  re-asserted on every use.
- **Workflow state uses DPAPI authenticated encryption**, and secret-named fields (password, token, credential
  and friends) are redacted before state is persisted.
- **`-RequireSignedScripts` can no longer be downgraded** by calling `Show-*` without it.

### Fixed

- An `Add-UIOptionGroup` attribute was dropped by a stray `else` in the generator.
- A `DateTime` default was emitted twice, producing a malformed parameter declaration.
- `Add-UIDate` and `Add-UINumeric` silently ignored `-Default`, `-Minimum`, `-Maximum` and `-Increment`.

### Notes

Workflow state is written as `POSHUI_STATE_V2`. The modules read both V1 and V2, so an in-flight workflow
survives the upgrade.

---

## [1.3.0] - 2026-03-23

### Dual-Mode Custom Themes & Theme Toggle

PoshUI now supports **independent color palettes for light and dark modes** via `Set-UITheme -Light $hash -Dark $hash`. Users can toggle between themes at runtime using the **sun/moon button** in the title bar, and custom colors persist across toggles.

**22 overridable color slots:** `Background`, `ContentBackground`, `CardBackground`, `SidebarBackground`, `SidebarText`, `SidebarHighlight`, `TextPrimary`, `TextSecondary`, `AccentColor`, `ButtonBackground`, `ButtonForeground`, `InputBackground`, `InputBorder`, `BorderColor`, `TitleBarBackground`, `TitleBarText`, `SuccessColor`, `WarningColor`, `ErrorColor`, `HeadingForeground`, `BodyForeground`, `SecondaryForeground`

```powershell
Set-UITheme -Light @{
    Background       = '#FFF0F5'
    AccentColor      = '#E91E63'
    SidebarBackground = '#880E4F'
} -Dark @{
    Background       = '#1A1A2E'
    AccentColor      = '#00BFA5'
    SidebarBackground = '#0A1A18'
}
```

### PNG Icon Support

All modules now support colored PNG/ICO images as icons, replacing or supplementing monochrome Segoe MDL2 glyphs.

- `Add-UIStep -IconPath` - Sidebar step icons (Wizard, Dashboard, Workflow)
- `Add-UIMetricCard -IconPath` - Metric card icons (Dashboard)
- `Add-UICard -IconPath` - Info card icons (Dashboard)
- `Add-UIBanner -IconPath` - Banner overlay icons
- `Set-UIBranding -SidebarHeaderIcon` - Full-color sidebar header logos
- `Set-UIBranding -WindowTitleIcon` - Window title bar icon

PNG icons fall back to glyph icons automatically if the file path is invalid.

### New Examples

- `Test-CustomTheme-Dashboard.ps1` - Dual-mode themes with PNG icons
- `Test-CustomTheme-Workflow.ps1` - Dual-mode themes with PNG icons
- `Wizard-EmojiIcons.ps1` - PNG emoji icons in sidebar steps

### Bug Fixes

- Theme toggle now re-applies custom color palettes when switching modes
- `ConvertTo-UIScript` correctly maps `IconPath`, `Icon`, and other properties from `Add-UICard`
- `JsonDefinitionLoader` extracts `IconPath` from card Properties dictionary

---

## [1.0.0] - 2026-01-31

### 🎉 Initial Public Release

PoshUI v1.0.0 is the first public release of a PowerShell UI framework for building professional Windows 11-style wizards, dashboards, and workflows.

### 📦 Three Independent Modules

- **PoshUI.Wizard**: Step-by-step data collection with 12+ built-in controls
- **PoshUI.Dashboard**: Real-time monitoring with metric cards, charts, and tables
- **PoshUI.Workflow**: Multi-task automation with reboot/resume capability

### 🎯 Core Features

**Dashboard Cards:**
- `Add-UIMetricCard` - KPI metrics with trends and targets
- `Add-UIChartCard` - Data visualization (Line, Bar, Area, Pie)
- `Add-UITableCard` - Tabular data display
- `Add-UICard` - Informational content

**Developer Tools:**
- `Get-PoshUIDashboard` - Inspect and debug dashboard structure
- BannerStyle presets - Simplified banner creation
- Verbose output - Detailed ScriptBlock execution feedback
- Enhanced error messages - Context-aware suggestions

**Workflow Capabilities:**
- Reboot & Resume - Workflows save state and continue after restart
- Auto-Progress - Progress bar updates from script output
- Workflow Context - Access `$PoshUIWorkflow` in tasks

### 🏗️ Architecture

- **JSON Serialization**: Dashboard & Workflow modules use JSON for PowerShell-to-C# communication
- **AST Parsing**: Wizard module uses AST parsing for compatibility
- **Shared Engine**: All modules use the same WPF-based `PoshUI.exe` engine
- **Zero Dependencies**: No third-party libraries or NuGet packages

### 🧪 Testing

- 152 automated tests (58 PowerShell + 94 C#)
- Comprehensive test runners in `Tests/` folder
- CI/CD ready with JUnit XML output

### 📚 Documentation

- Complete cmdlet reference
- Dashboard cards reference
- Troubleshooting guide
- Working examples for all modules
- Get started guide

### 🎨 UI Features

- Light/Dark theme support with Auto detection
- Windows 11-style modern interface
- Live execution console
- Real-time data refresh
- Category filtering for cards

### 💻 Platform

- Windows PowerShell 5.1
- .NET Framework 4.8
- Windows 10/11 and Server 2016+
- Single executable distribution

---

Earlier releases (1.2.0, 1.1.0) are listed in [CHANGELOG.md](https://github.com/Kanders-II/PoshUI/blob/main/CHANGELOG.md), which is the authoritative record.

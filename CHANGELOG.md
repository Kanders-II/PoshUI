# Changelog

All notable changes to PoshUI will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

---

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

### Changed
- **Building a page is about twice as fast.** Every `Add-UICanvas*` cmdlet went through several helper calls,
  pipelines and scriptblocks per control; each now makes one helper call with nothing on the hot path. 1,000
  labels build in 294 ms instead of 666 (0.30 ms per label, buttons and cards gain about as much) and the JSON
  written is byte-identical, so a definition with 2,000 controls starts a few seconds sooner.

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

---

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
  and `TimeoutMinutes` settings and a Cancel button cover safety. Guide: `Docs/agent/17-structuring-an-app.md`.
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

---

## [1.4.1] - 2026-09-22

A polish release for **PoshUI.Canvas**: a redesigned date picker and calendar, a release showcase app, and a
full motion guide. No cmdlet or parameter changed, so existing scripts run unchanged; every app that uses
`Add-UICanvasDatePicker` picks up the new look automatically. `PoshUI.Canvas` moves from 1.3.0 to 1.4.1 so the
module and engine versions match again. This is the first signed release package since 1.3.1: 1.4.0 was never
packaged, so the 1.4.1 download is the first to include PoshUI.Canvas and everything under [1.4.0].

### Added

- **Themed date picker and calendar** - the date field, its calendar popup, the day, month and year cells, and the header paging are all templated in `CanvasStyles.xaml` through theme resources, so they follow `Set-UITheme` and light/dark mode. Full-contrast day text, an accent-filled selected day, a ring on today, dimmed days from adjacent months, chevron paging, and an accent border on focus.
- **Release showcase** (`Examples\Showcase-Release.ps1` in the release package) - an animated splash that reveals the PoshUI lockup, then four sections behind a left icon rail (Ctrl+1..4): an Overview hero, live bound charts, a Motion page, and reactive forms. The Motion page demonstrates engine-native motion (`Set-UICanvasAnimate` easings, `HoverScale`, `Glow`/`GlowPulse`, `Spin`, progress tweens, `-Clock`) alongside raw WPF in XAML islands (a 3D `Viewport3D` cube, motion along a Bezier path, colour animation, spring-on-hover, a particle field, an odometer, stroke draw-on).
- **Motion guide** (`Docs/agent/16-animation-and-motion.md`) - what the engine animates for you and where it stops, the XAML-island contract (storyboards must self-start from `Loaded`), the `Storyboard.TargetProperty` paths that work, a technique catalogue, easing and timing guidance, sequencing across pages, and how to verify motion headlessly. The QUICK and Capabilities context packs and the AI system prompt now carry the motion rules too.

### Changed

- **`PoshUI.Canvas` 1.3.0 -> 1.4.1**, aligned with the engine. It still accepts engine 1.4.0 or later.

### Fixed

- **The date picker looked dated and its text was faint** - the factory built a bare `DatePicker` with no style, so it rendered the stock Aero template (a hard-coded white text-box border, the gradient "15" icon, text on a 10%-white translucent fill) and a stock *light* calendar popup inside dark apps. The brushes applied to the outer control never reached the calendar's own templates.
- **False `[unused property]` warning for `Clock`** - an elapsed-clock label (`Add-UICanvasLabel -Clock`) logged that `Clock` was supplied but never read. `CanvasBridge.StartClock` reads it; the diagnostic's exclusion list had `ClockStop` but not `Clock`.
- **Garbled AI context packs** - `Build-AIDocs.ps1` read source docs saved without a BOM as the ANSI codepage, turning every em dash into `â€”` in the generated bundles. The packs had also not been regenerated since docs 10-15 were added; they now include every numbered doc.

### Known issues

- `-Refresh` timers, `Watch-UICanvasState` watchers and shortcuts registered on a page are kept until shutdown, and are registered again on every visit to that page. An app a user navigates around repeatedly should throttle its tickers; the showcase shows the pattern.

## [1.4.0] - 2026-09-13

Adds **PoshUI.Canvas**, a fourth module for free-form apps, and an engine-native workflow runner. Additive
release: existing Wizard, Dashboard and Workflow scripts are unaffected, and the new workflow execution mode is
opt-in via `-Engine`.

### Added

- **PoshUI.Canvas module** - free-form app authoring: ~85 cmdlets, the full WPF panel set (Grid, VStack, HStack, Wrap, Dock, absolute X/Y), ~55 control types, reactive state, charts, animation, secondary windows and theming. A single `.ps1` is the application - no XAML, no MVVM, no project scaffolding, no build step.
- **Engine-native workflow runner** - `Add-UICanvasWorkflow -Engine` runs steps on the engine's `WorkflowExecutor` in its own runspace, off the app's serialized gate, so progress and elapsed time stay live during a long step. Adds per-step `-Retry`, `-TimeoutSeconds`, `-SkipWhen` and `-ExpectedSeconds`, engine-managed reboot-resume via `-StateFile`, and a `$wf` step context (`UpdateProgress`, `WriteOutput`, `GetValue`/`SetValue`, `SetData`/`GetData`, `SkipTask`, `RequestReboot`).
- **`Add-UICanvasScriptCard`** - dashboard card that runs its script off the UI gate in its own runspace, streaming output live so a long job never freezes live cards.
- **Native layout controls** - `Add-UICanvasTabs`/`Add-UICanvasTab`, `Add-UICanvasMenu`, `Add-UICanvasGridSplitter`, `Add-UICanvasViewbox`. Previously these required raw XAML.
- **Declarative cascading fields** - `-DependsOn` / `-OptionsScript` on `Add-UICanvasDropdown` and `Add-UICanvasListBox` recompute options when a parent field changes, with no event wiring.
- **`Add-UICanvasDataGrid -OnChange`** - selecting a row now raises `ValueChanged`, enabling master/detail.
- **Per-Monitor V2 DPI awareness** - windows re-render at the target monitor's DPI instead of being bitmap-stretched when moved between monitors with different scaling, and adapt live to scaling changes.
- **Agent authoring guide** (`Docs/agent/`) - a self-contained context pack for building Canvas apps with an AI assistant.
- **`Add-UICanvasXaml -Actions`** - a hashtable of name -> scriptblock for `x:Name`'d controls inside injected markup. `XamlReader` gives those elements no definition of their own, so a named `<Button>` in raw XAML previously raised `Clicked` and found nothing to run. This is what makes the raw-XAML escape hatch a full citizen rather than a display-only hole.
- **Authoring diagnostics** - a `-Properties` key that nothing in the build path read is now logged by name, with a hint when the key is real for a different control (`ImageWidth` is read for a Banner hero image but not a plain Image). Nested objects in `-Properties` warn at authoring time, because they do not survive serialization into the definition. Unrecognised input used to be accepted and dropped, so an author mistake produced a wrong-looking screen with a clean log and exit code 0.
- **`HoverScale` on cards and panels** - a centred scale animation, composed through a shared transform group so it coexists with `Stagger`'s translate and `Spin`'s rotation instead of overwriting whichever was applied first. Unlike `HoverBackground` it never captures a brush, so it survives a runtime `Background` swap.
- **Selectable labels** - `-Properties @{ Selectable = $true }` renders a read-only borderless TextBox, so log and console output can be selected and copied. A WPF TextBlock cannot be.

### Fixed

- **Closing the window could leave `PoshUI.exe` running** - two hangs, both ending in a live process with no window, which also stranded the launching PowerShell host on `WaitForExit()`. A background script marshalling to the UI while the window closed blocked on a dispatcher that would never pump again; and `Runspace.Close()`, which waits for in-flight pipelines, ran on the UI thread a pipeline was waiting for. Teardown now closes a gate before anything that waits, stops tracked background pipelines rather than waiting on them, closes secondary windows explicitly, moves the runspace close off the UI thread with a bounded wait, and arms a background exit watchdog as a last resort.
- **Themed dialogs** - message and prompt dialogs drew the OS title bar in the system theme, landing as a light strip above dark content. They now supply their own chrome, like the main window.
- **Icons sat high inside round nodes** - a glyph was centred on the font's full ascent/descent rather than its drawn pixels. Centring now measures the ink and offsets by a transform, not a margin: a symmetric negative margin overlapped the neighbouring element and silently ate the gap between an icon and its label in every HStack.
- **`Add-UICanvasHyperlink` ignored `Foreground`** - a Hyperlink brings its own theme brush and overrode the colour set on its parent TextBlock. It is now applied to the inline itself, with an optional hover colour and glow.
- **Stale temp files accumulated without limit** - each launch writes a definition (a few hundred KB for a large canvas) plus a per-launch engine log, and nothing ever removed them; one install had reached 75 definitions and 20 MB. Launch now sweeps anything older than a day.
- **Cross-page value reads returned `$null`** - `Get-UICanvasValue` only searched the currently rendered page, so a field entered on an earlier page read as empty from a later page's action. It now falls back to the persisted cross-page snapshot.
- **Dynamic string lists rendered as `System.Data.DataRowView`** - setting a control's `ItemsSource` at runtime to a list of strings wrapped each item in a DataView, because a string exposes a `Length` property and looked like a single-column row. Scalars now pass through as plain items.
- **`-SkipWhen` conditions deadlocked the UI** - skip conditions were evaluated synchronously on the UI thread, so a condition calling a bridge cmdlet (the documented pattern) blocked forever. They now evaluate off-thread.
- Per-step progress bars and the overall gauge no longer attempt a two-way binding against read-only sources.
- **CI reported success without running any tests** - the Pester task passed when it discovered zero tests, which it always did on a clean clone because `Tests/` is excluded. It now fails loudly when the test path is missing or empty.

## [1.3.1] - 2026-06-18

Security hardening and bug-fix release. No changes to the public cmdlet API.

### Security

- **Eliminated script injection in the script generator** - `ConvertTo-UIScript` (PoshUI.Wizard and PoshUI.Workflow) now escapes every interpolated definition value (titles, labels, choices, defaults, branding keys/values, step metadata, card/banner properties) for safe embedding in single-quoted PowerShell literals, and validates control/step names as safe identifiers. Previously a value containing a single quote - or one sourced from dynamic/external data - could break out of the generated string and execute arbitrary code when the wizard ran.
- **Repaired the value escaper** - `ConvertTo-SafeScriptValue`'s boolean branch used `return if (...)`, which threw at runtime; fixed in all three modules.
- **Removed predictable generated-script disclosure** - `Show-PoshUIWizard` / `Show-PoshUIWorkflow` no longer write the generated script to a fixed `%TEMP%\PoshUI_*.ps1` path on every run. The debug dump is now gated behind `-AppDebug` and written through the hardened secure-temp helper (cryptographically random filename + restrictive ACL).
- **Stronger workflow-state integrity** - `Protect-WorkflowState` now relies on DPAPI authenticated encryption instead of an HMAC keyed on guessable values (username + computer name). New `POSHUI_STATE_V2` format; legacy `V1` state files are still read.
- **No signature-policy downgrade** - calling `Show-*` without `-RequireSignedScripts` no longer forces `POSHUI_SIGNATURE_MODE=Disabled` over a stricter environment/organization setting; the prior value is respected and restored.
- **Temp-directory hardening** - `New-SecureTempFile` / `New-SecureTempScript` re-assert the restrictive directory ACL on every run, not only when the directory is first created.
- **Secret redaction in persisted state** - `Set-UIState` redacts secret-named fields (password/token/credential/etc.) and `SecureString` / `PSCredential` values before writing form data to the registry.
- **Release tooling** - `Publish-PoshUIRelease` now zeroes and frees the unmanaged buffer holding the PowerShell Gallery API key.

### Fixed

- **Fixed OptionGroup attribute being dropped** - a stray `} else {` in `ConvertTo-UIScript` made the `[WizardOptionGroup(...)]` attribute (choices + orientation) unreachable; OptionGroup controls now render correctly.
- **Fixed Date default double-append** - a `DateTime` default value was emitted twice, producing a malformed parameter default; date defaults now render exactly once (`DateTime` formatted as `yyyy-MM-dd`, string values passed through).
- **Fixed `Add-UIDate` / `Add-UINumeric` silently ignoring optional values** - `-Default`, `-Minimum`, `-Maximum` (and Numeric `-Increment`) were dropped because PowerShell unwraps `[Nullable[T]]` parameters, so the `$X.HasValue` guards never fired. The guards now test `$null -ne $X`, so defaults, bounds, and increment are applied (and the associated range validation runs again).
- **Fixed verbose logging** - corrected `${var.Length}` string interpolation in workflow state encryption logging.

### Notes

- Workflow state files are now written in the `POSHUI_STATE_V2` format. The current modules read both `V1` and `V2`; files written by 1.3.1 cannot be read by earlier versions.

---

## [1.3.0] - 2026-03-23

### Dual-Mode Custom Themes

- **`Set-UITheme -Light $hash -Dark $hash`** - Define independent color palettes for light and dark modes using PowerShell hashtables; the engine applies the correct palette automatically based on the active theme
- **Theme toggle button** - Sun/moon icon in the title bar allows users to switch between light and dark themes at runtime; custom color palettes persist across toggles
- **24 color slots** - Override any combination of: `AccentColor`, `AccentDark`, `AccentDarker`, `AccentLight`, `Background`, `ContentBackground`, `CardBackground`, `SidebarBackground`, `SidebarText`, `SidebarHighlight`, `TextPrimary`, `TextSecondary`, `ButtonBackground`, `ButtonForeground`, `InputBackground`, `InputBorder`, `BorderColor`, `TitleBarBackground`, `TitleBarText`, `SuccessColor`, `WarningColor`, `ErrorColor`, `FontFamily`, `CornerRadius`
- Partial overrides supported - only specify the slots you want to change; unspecified slots use the built-in theme defaults

### PNG Icon Support

- **`Add-UIStep -IconPath`** - Display colored PNG/ICO images in the sidebar instead of monochrome Segoe MDL2 glyphs; supported in Wizard, Dashboard, and Workflow modules
- **`Add-UIMetricCard -IconPath`** - Display PNG icons on metric cards in dashboards; falls back to glyph icon when no path is specified
- **`Add-UICard -IconPath`** - Display PNG icons on info cards in dashboards
- **`Add-UIBanner -IconPath`** - PNG image rendering for banner icons (previously glyph-only in practice)
- **`Set-UIBranding -SidebarHeaderIcon`** - Sidebar header now accepts PNG/ICO file paths for full-color branding logos
- **`Set-UIBranding -WindowTitleIcon`** - Window title bar icon accepts PNG/ICO file paths
- **Automatic fallback** - When `-IconPath` is specified, the PNG image takes priority; if the file is missing or invalid, the glyph icon (`-Icon`) is displayed instead
- **High-quality rendering** - All PNG icons use `BitmapScalingMode.HighQuality` for crisp display at any size

### New Converters

- `FilePathToImageSourceConverter` - Converts file path strings to WPF `BitmapImage` with `OnLoad` caching and thread-safe `Freeze()`; returns null gracefully for missing or invalid paths

### New Properties

- `MetricCardViewModel.IconPath` (`string`) - File path for PNG icon on metric cards
- `MetricCardViewModel.HasIconPath` (`bool`) - Computed visibility flag for PNG vs glyph icon toggle
- `CardViewModel.IconPath` (`string`) - File path for PNG icon on info cards
- `StepItem.IconFilePath` (`string`) - File path for PNG icon in sidebar steps

### Carousel PNG Icons

- **Per-slide PNG icons** - Carousel banners now support PNG icons via `IconPath` property in slide hashtables; icons appear beside slide title and subtitle
- **Icon customization** - Per-slide control of `IconSize`, `IconColor`, `IconPosition` properties
- **Font customization** - Per-slide control of `TitleFontSize`, `SubtitleFontSize`, `TitleFontWeight` properties
- **Cross-module support** - Works in Wizard (`-CarouselItems`), Dashboard (`-CarouselSlides`), and Workflow (`-CarouselItems`) modules

### Documentation Updates

- **New screenshots** - Added 4 new screenshots showing PNG icons in wizards, dashboards, and ScriptCards
- **PNG icon documentation** - Comprehensive documentation for PNG icon support across all modules with code examples
- **Custom theme documentation** - Detailed guides for dual-mode custom themes with hashtable syntax
- **Carousel documentation** - Updated carousel-clickable-links.md with PNG icon properties and examples
- **Module guides** - Updated Wizard, Dashboard, and Workflow about pages with v1.3.0 features
- **Icons8 attribution** - Added required attribution for Icons8 icons used in examples
- **Fluent Emoji attribution** - Added attribution for Microsoft Fluent Emoji icons
- **VitePress updates** - Rebuilt documentation site with all v1.3.0 content

### Bug Fixes

- **Fixed theme toggle not applying custom colors** - Theme toggle now correctly re-applies the light or dark custom palette when switching modes
- **Fixed InfoCard property name mismatch** - `ConvertTo-UIScript` now correctly reads `IconPath`, `Icon`, `ImagePath`, `LinkUrl`, `LinkText`, and `BackgroundColor` from `Add-UICard` controls (previously only checked `Card`-prefixed property names)
- **Fixed MetricCard IconPath not flowing through JSON pipeline** - `JsonDefinitionLoader` now extracts `IconPath` from the card `Properties` dictionary for all card types
- **Fixed carousel PNG icons not rendering** - Added `[OnDeserialized]` callback to restore property defaults that `DataContractJsonSerializer` bypasses (fixes `IconSize=0` issue)

---

## [1.2.0] - 2026-03-01

### Dashboard Visual Polish

- **Accent color bar** - 3px left-edge colored accent bar on all card types (MetricCard, GraphCard, DataGridCard, ScriptCard, InfoCard, StatusIndicatorCard); bound to `AccentBrush` property with Windows blue default
- **Loading shimmer overlay** - Pulsing opacity overlay on refreshable cards (MetricCard, GraphCard, DataGridCard) while `IsRefreshing` is true; uses `CardShimmerOverlay` shared style with SineEase animation
- **Card styling** - Subtle drop shadow on all dashboard cards via `DashboardCardStyle`
- Note: Entrance fade/slide and hover scale animations were removed due to stack overflow crashes caused by frozen Freezable sharing in WPF Style setters with complex nested XAML

### New Card Features

- **MetricCard sparkline** - Mini line chart rendered via custom `SparklineControl` Canvas control; provide `SparklineData` (array of doubles) to display trend history with accent-colored fill
- **Donut chart** - New `ChartType = 'Donut'` on GraphCard renders a pie chart with center hole and total value label; extends existing Pie chart with `IsDonutChart` and `FormattedTotal` properties
- **Gauge/radial progress** - New `ShowGauge` property on MetricCard renders a 270-degree radial arc via custom `GaugeControl`; shows value and unit centered inside the arc
- **StatusIndicator card** - New `StatusIndicatorCardViewModel` with colored status dots; auto-colors items based on common status strings (Online=green, Warning=amber, Offline=red, Maintenance=gray); use `Type = 'StatusCard'` with `Data` array of `@{ Label; Status }` objects

### Dashboard Layout

- Dashboard cards use `WrapPanel` for responsive wrapping layout
- Note: `DashboardGridPanel` (uniform column grid) was developed but removed due to infinite layout recursion when used with `ItemsControl` container generation; may be revisited in future with proper measure/arrange cycle protection

### Sidebar Polish

- **Active page indicator** - Animated 3px left accent bar on the current sidebar step with fade in/out transitions
- **Hover effect** - Subtle background highlight on sidebar step hover using `IconButtonHoverBrush`
- **Current step highlight** - Subtle semi-transparent background on the active step for visual clarity

### New Controls

- `Launcher\Controls\SparklineControl.cs` - Lightweight Canvas-based sparkline with `Data`, `Stroke`, `StrokeThickness`, `ShowFill` properties; auto-scales to data range with translucent fill area
- `Launcher\Controls\GaugeControl.cs` - Radial gauge Canvas with `Value`, `MinValue`, `MaxValue`, `GaugeBrush`, `TrackBrush`, `Thickness` properties; renders 270-degree arc with rounded caps
- `Launcher\Controls\DashboardGridPanel.cs` - Responsive WPF Panel with `MinColumnWidth`, `MaxColumns`, `RowSpacing` properties; auto-flows children in uniform grid columns

### New ViewModels

- `StatusIndicatorCardViewModel` - Dashboard card for service/item status lists with `Items` collection of `StatusItem` objects
- `StatusItem` - Model with `Label`, `Status`, `StatusColor` properties and `StatusItem.Create()` factory with auto-color mapping

### New Properties

- `MetricCardViewModel.SparklineData` (`ObservableCollection<double>`) - Data points for sparkline mini-chart
- `MetricCardViewModel.HasSparkline` - Computed visibility flag
- `MetricCardViewModel.ShowGauge` - Toggle between numeric display and radial gauge
- `GraphCardViewModel.IsDonutChart` - Computed flag for Donut chart type
- `GraphCardViewModel.FormattedTotal` - Formatted sum of pie/donut slice values
- `CardData.SparklineData` (`double[]`) - JSON input for sparkline data
- `CardData.ShowGauge` (`bool?`) - JSON input for gauge mode

---

## [1.1.0] - 2026-03-01

### 🐛 Bug Fixes

- **Fixed FlyoutWindow crash** - Removed illegal XAML data binding on `RichTextBox.Document` (not a DependencyProperty in .NET Framework 4.8); document is now set in code-behind

---

## [1.0.0] - 2026-01-31

### 🎉 Initial Release

First public release of **PoshUI** - a PowerShell UI framework for building professional Windows 11-style wizards, dashboards, and workflows.

### Core Modules

**PoshUI.Wizard**
- Step-by-step guided interfaces for configuration and deployment tasks
- 12+ input controls: TextBox, Dropdown, Password, Date, File/Folder pickers, and more
- Dynamic controls with cascading dropdowns and scriptblock data sources
- Built-in validation with regex patterns, mandatory fields, and min/max values
- Live execution console with real-time output streaming

**PoshUI.Dashboard**
- Card-based monitoring interfaces with real-time data visualization
- MetricCards - Display KPIs with icons, trends, and progress indicators
- ChartCards - Bar, Line, Area, and Pie charts with live data
- DataGridCards - Sortable, filterable tables with CSV/TXT export
- ScriptCards - Turn PowerShell scripts into clickable tools for end users
- Category filtering and live refresh capabilities

**PoshUI.Workflow**
- Multi-task workflow execution with progress tracking
- Reboot/resume capability with encrypted state management (DPAPI)
- Auto-progress tracking based on script output
- Workflow context object (`$PoshUIWorkflow`) for task orchestration
- Secure state storage with HMAC-SHA256 integrity verification

### Platform Features

- **Light/Dark Themes** - Auto-detect system theme or force Light/Dark mode
- **Windows 11 Styling** - Modern Fluent Design with translucent effects
- **CMTrace Logging** - Enterprise-ready audit trails for all executions
- **Zero Dependencies** - No third-party libraries or NuGet packages required
- **PowerShell 5.1** - Compatible with Windows PowerShell 5.1 (included with Windows)
- **.NET Framework 4.8** - Pre-installed on Windows 10/11

### Technical Details

- **Architecture**: PowerShell modules + WPF executable hybrid
- **Communication**: JSON serialization for Dashboard, AST parsing for Wizard
- **Security**: SecureString password handling, DPAPI encryption, restrictive ACLs
- **Compatibility**: Windows 10/11, Windows Server 2016+ (x64)

### Documentation

- Complete VitePress documentation site
- Cmdlet reference with examples
- Module guides for Wizards, Dashboards, and Workflows
- Control library documentation
- Real-world use cases and patterns

---

## Version Numbering

PoshUI follows [Semantic Versioning](https://semver.org/):
- **Major** - Breaking changes
- **Minor** - New features (backwards compatible)
- **Patch** - Bug fixes and minor improvements

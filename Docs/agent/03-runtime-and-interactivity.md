# 03 — Runtime API & Interactivity

Everything here runs **inside an `-Action` / `-OnChange` scriptblock** (or a `-Refresh` value scriptblock /
workflow step) while the app is running. At authoring time these cmdlets are no-op stubs that warn. Actions run
on the engine's in-process runspace, serialized, full-privilege; UI changes marshal to the dispatcher.

## The action model
- `-Action { }` on a button (and similar) runs when clicked.
- `-OnChange { }` on an input runs when its value changes.
- Inside, you read/update controls by `-Name`, mutate shared state, navigate, show toasts/dialogs/flyouts, run
  background work, etc.
- Actions can be long-running; prefer `Start-UICanvasAsync` for heavy work so the UI stays responsive.
- Keep actions short: put the work in functions in a backend file and name it with `New-PoshUICanvas -Backend
  .\Ops.ps1`. The engine loads it into every runspace an action runs in (the action runspace, each `-Async` job,
  an `-Engine` workflow), so an action calls `Get-DiskReport` directly. Do not dot-source files or bake paths into
  generated action code for this; that is what `-Backend` replaces.

## Read & write control values
```powershell
$v = Get-UICanvasValue -Name userName        # current value of control 'userName'
Set-UICanvasValue userName 'admin'           # set it
Set-UICanvasProperty go 'Enabled' $false     # set ANY property: Enabled, Visible, Foreground, Background,
                                             #   Source/Image, Spin, ItemsSource, Value, Text, ...
```
- `Get-UICanvasValue` returns `null` for a control that isn't on the current page yet (this is fine — it's a
  legitimate cross-page/defensive read, not an error). Values typed on a page you have navigated away from are
  still returned: the engine snapshots each page's values when you leave it.
- Setting a control that doesn't exist (or isn't on the current page) writes a `no control named '...'` line to
  the engine log. Add **`-Quiet`** to `Set-UICanvasValue` / `Set-UICanvasProperty` when that is expected — e.g.
  a background job updating a progress bar on a page the user may have left.
- `Set-UICanvasProperty <name> Spin $true` continuously rotates any icon/image (busy indicator); `$false` stops it.

## Reactive state (the modern way)
A shared store: change one key and every bound control updates itself — no per-control `Set-UICanvasValue`.

### Seed the store (authoring, once, after Add-UICanvasPage)
```powershell
New-UICanvasState @{ count = 0; name = 'World'; rows = @() }
```

### Bind controls (`-Bind`)
| Form | Meaning |
|------|---------|
| `-Bind 'key'` on an **input** (TextBox/Dropdown/Checkbox/Slider/Toggle/ListBox/RadioGroup/DatePicker/Number) | **Two-way**: user edits update `state.key`; `Set-UICanvasState` updates the control. |
| `-Bind 'key'` on a **Label/ProgressBar/Console/Chart** | **One-way**: the control shows `state.key` and redraws when it changes. |
| `-Bind 'text {key} more {k2}'` on a Label | **Computed template**: re-rendered whenever any referenced key changes. |
| `-BindItems 'key'` on a **DataGrid** | Rows follow a state **list**; `Set-UICanvasState key <newlist>` rebuilds rows (auto add/remove). |

### Mutate & react (runtime)
```powershell
Set-UICanvasState count ((Get-UICanvasState count) + 1)   # fans out to every bound control/template/watcher
$n = Get-UICanvasState name

Watch-UICanvasState -Key 'count' -Action {                 # side-effects on change (authoring-time registration)
    if ((Get-UICanvasState count) -ge 5) { Show-UICanvasToast -Message 'High!' -Severity success }
}
```
- `New-UICanvasState` and `Watch-UICanvasState` are **authoring** cmdlets (call them while building the page).
- `Set-UICanvasState` / `Get-UICanvasState` are **runtime** cmdlets (call from actions/value-scripts).
- The imperative API (`Set-UICanvasValue`) still works; reactivity is additive.

### Collection-reactive grid (full pattern)
```powershell
New-UICanvasState @{ rows = @( @{ Host='web-01'; Role='Web' } ) }
Add-UICanvasDataGrid -Name grid -BindItems 'rows'
Add-UICanvasButton 'Add' -Action {
    $r = @(Get-UICanvasState rows); $r += @{ Host='node-02'; Role='Worker' }
    Set-UICanvasState rows $r          # grid grows a row
}
```

## Navigation (multi-page)
```powershell
Show-UICanvasPage 'Review'            # navigate by page title (or index)
Show-UICanvasPage -Back               # the page that was on show before this one
Submit-UICanvas                       # close the window & finalize the result set
Lock-UICanvasNavigation               # disable back-tracking (e.g. after starting a destructive run)
Unlock-UICanvasNavigation
```

### Going back
`Show-UICanvasPage -Back` returns to the page the user came from, however they got here: a navigation item, a
button, or another `Show-UICanvasPage`. It returns `$true` when it moved and `$false` when there is no earlier
page or navigation is locked.

In the Fluent look (`New-PoshUICanvas -Look Fluent`) the title bar also shows a **Back button** that does the
same. It is dimmed while there is nowhere to go back to and while navigation is locked. The Classic look has
no such button, and neither does a window with `-HideTitleBar`, so give those a button of their own:
```powershell
Add-UICanvasButton 'Back' -Style Subtle -Action { Show-UICanvasPage -Back }
```
This pairs with a detail page declared `Add-UICanvasPage -Hidden -Parent '<page>'`
(see [01](01-architecture-and-authoring.md)): open it with `Show-UICanvasPage`, leave it with Back.

### A badge on a page's navigation item
```
Set-UICanvasPageBadge [-Page] <page title> [[-Value] <text or number>] [-Severity Accent|Success|Warning|Error]
```
Puts a short text on a page's item in the navigation: a count, or a word such as `New`. Leave `-Value` out
(or pass an empty string) to remove it. `-Severity` colours it; `Accent` is the default.
```powershell
Set-UICanvasPageBadge -Page 'Alerts' -Value 3 -Severity Warning   # 3 on the Alerts item
Set-UICanvasPageBadge -Page 'Alerts'                              # gone
```
- The page is found by its title. A title that matches no page writes a warning to the engine log.
- The badge shows on the navigation pane (`-Navigation Sidebar` or `Compact`) in both looks, and on the top
  bar (`-Navigation Top`) in the Fluent look. When the pane is collapsed to icons it sits on the icon's corner.

### The status line
```
Set-UICanvasStatus [[-Text] <string>] [-Severity Info|Success|Warning|Error]
```
One line of text along the bottom of the window, under the page. It is there only while it has text: call
`Set-UICanvasStatus` with no text to hide it. It belongs to the window, so it stays put as the user moves
between pages. `Success`, `Warning` and `Error` put a coloured dot before the text; `Info` (the default) is
plain text.
```powershell
Add-UICanvasButton 'Run report' -Async -Action {
    Set-UICanvasStatus 'Running: disk report'
    $rows = Get-DiskReport                    # your own function, from -Backend
    Set-UICanvasStatus ("Disk report finished: {0} volumes" -f @($rows).Count) -Severity Success
}
```

![A page badge on the navigation pane, the status line under the page, and the Back button in the title bar](/images/fluent/shell-badge-status-back.png)

## Async / non-blocking work (the async lane)
```powershell
# A control's action as a background job: -Async (2.0). The button is disabled until the job ends.
Add-UICanvasButton 'Scan' -Name scan -Async -Action {
    $items = Get-ChildItem C:\ -Recurse -EA SilentlyContinue | Select -First 1000
    Set-UICanvasState fileCount $items.Count    # results go back through the runtime cmdlets
    Show-UICanvasToast -Message 'Scan complete' -Severity success
}
# The same from inside any action or hook: a named job you can list and stop.
Start-UICanvasAsync -Name scan -Label 'Disk scan' { ... }
Get-UICanvasAsync                 # Name, Label, Started, Seconds, Stopping - oldest first
Stop-UICanvasAsync scan           # cooperative; returns at once
```
`-Async` is on `Add-UICanvasButton`, `Add-UICanvasShortcut`, `Add-UICanvasControl`, `Add-UICanvasPanel`/`Card`
(`-Action`), `Watch-UICanvasState`, and as `Async = $true` on a toolbar action, footer link or menu item.
`Add-UICanvasScriptCard` is built on it.

**The contract** (what a job can and cannot do):
- The block travels as **text** to a fresh STA runspace. It sees none of the gate runspace's variables, no
  closures, no `$using:`. It does have the runtime cmdlets and the `-Backend` functions. Bake values in with
  `[scriptblock]::Create("... '$value' ...")` or read them inside the
  job with `Get-UICanvasState` / `Get-UICanvasValue`.
- Results come back **only** through `Set-UICanvasState`, `Set-UICanvasValue` and `Set-UICanvasProperty` (and the
  toasts/dialogs). Nothing the job returns is read.
- **One job per name.** A control's job is named after the control; `Start-UICanvasAsync -Name` names its own;
  unnamed starts are unique. A second start while that name runs is refused with a toast ("'Disk scan' is still
  running"); `-PassThru` returns the job name, or nothing when refused.
- **Errors never vanish.** Every error record is logged under the job's name (`[async scan] ...`) and the first
  one is toasted. A terminating error ends the job; a non-terminating one does not. Gated actions toast their
  first error too (2.0); `-Refresh` ticks stay log-only.
- **Stop is cooperative.** `Stop-UICanvasAsync` interrupts `Start-Sleep` and cmdlets at their next check; a
  process the job started keeps running. Closing the window stops every job the same way.

### What happens to async work when the window closes

Closing the window **stops** in-flight `Start-UICanvasAsync` pipelines. It does not wait for them, and it
cannot roll them back — so treat the close as a cancellation point:

- Persist progress **as you go**, not at the end. A long job that only writes its result on the last line
  loses everything if the operator closes the window.
- External processes you started (`msiexec`, `wusa`, a PSADT package) are separate processes and keep
  running to completion regardless. Stopping the pipeline does not stop them.
- Don't rely on a `finally` block in the async scriptblock for cleanup that must happen. A stopped
  pipeline may not run it.

Stopping them is deliberate: it means closing the window always ends the app cleanly, with no hidden work
left running and no `PoshUI.exe` left behind.

### Why the runtime cmdlets can no-op during teardown

Every runtime cmdlet marshals to the UI thread, and most do it with a **blocking** call. During shutdown
that is a deadlock waiting to happen — `Runspace.Close()` waits for pipelines while a pipeline waits for
the UI thread — so the bridge closes a gate first and marshalling calls become no-ops. Consequences for
authors:

- A `Get-UICanvasValue` issued while the window is closing returns `$null`, not the value. Capture what
  you need **before** long work, not after it.
- `Submit-UICanvas` writes its result file *before* asking the window to close, so submitted values are
  safe. Values you only read after a close request are not.

## Transient surfaces

### Toast
```powershell
Show-UICanvasToast -Message 'Saved' -Severity success      # info|success|warning|error ; -Duration <ms> (default 3000)
```
A non-blocking overlay notification that auto-dismisses.

### Dialog (modal, returns a value)
```powershell
$ok = Show-UICanvasDialog -Message 'Wipe disk 0?' -Title 'Confirm'        # $true (OK) / $null (Cancel)
$name = Show-UICanvasDialog -Message 'Name?' -Prompt -DefaultValue 'PC1'  # entered text / $null
Show-UICanvasDialog -Message 'Done.' -OkLabel 'Close' -CancelLabel 'Hide'
```
Blocks until dismissed; returns text (prompt+OK), `$true` (confirm+OK), or `$null` (cancel).

The dialog draws its **own** title bar (accent tick, title, `✕`) and follows the theme. Two things follow
from that: the `✕` returns `$null`, exactly like Cancel, and the dialog is dragged by its title area (the
button strip is not a drag handle).

### Flyout (lightweight anchored popup, returns the chosen item)
```powershell
Add-UICanvasButton 'Actions ▾' -Name actionsBtn -Action {
    $choice = Show-UICanvasFlyout -Target actionsBtn -Title 'Server' -Items @('Restart','Shut down','Logs') -Placement Bottom
    if ($choice) { Show-UICanvasToast -Message "Chose: $choice" -Severity success }
}
# info popover (no items):
Show-UICanvasFlyout -Target helpBtn -Title 'About' -Message 'A flyout is an anchored popup…' -Placement Top
```
```
Show-UICanvasFlyout [-Target <controlName>] [-Items <string[]>] [-Title <s>] [-Message <s>]
  [-Placement Bottom|Top|Left|Right|Mouse]
```
- Anchored to the named control (omit `-Target` → at the mouse). **Dismisses on click-away.**
- Returns the clicked item, or `$null` if dismissed. Synchronous (blocks the action until closed), like a dialog.
- Use for action/context menus and detail popovers — lighter than a modal dialog.

### Secondary windows
A second window for a detail view, a tool, or a modal form. Define it at authoring time with
`New-UICanvasWindow`; show it from any action with `Show-UICanvasWindow`; an action running **inside** it closes
it with `Close-UICanvasWindow`.
```
New-UICanvasWindow [-Name] <s> -Content { Add-UICanvas* ... }
  [-Title <s>] [-Width <d>] [-Height <d>] [-MinWidth <d>] [-MinHeight <d>] [-Modal] [-Topmost]
  [-Resizable <bool>] [-Position CenterOwner|CenterScreen|Manual] [-X <d>] [-Y <d>] [-Icon <png>]
  [-Layout VStack|Stack|HStack|Grid|Wrap|Canvas] [-Columns <int>] [-Spacing <d>] [-Padding <d>]
  [-NoScroll] [-HideTitleBar] [-TitleBarColor <hex>] [-TitleBarText <hex>]
Show-UICanvasWindow [-Name] <s>
Close-UICanvasWindow
```
```powershell
New-UICanvasWindow -Name details -Title 'Server details' -Width 520 -Height 380 -Modal -Content {
    Add-UICanvasLabel -Bind 'Details for {selected}' -FontSize 16 -FontWeight SemiBold
    Add-UICanvasTextBox -Name note -Placeholder 'Add a note'
    Add-UICanvasButton 'Save and close' -Style Accent -Action {
        Set-UICanvasState lastNote (Get-UICanvasValue -Name note)
        Close-UICanvasWindow
    }
}
Add-UICanvasButton 'Open details' -Action { Show-UICanvasWindow details }
```
- The window shares the app's runspace, **reactive state** and theme — bind its controls to state keys to pass
  data in and out (above, `{selected}` in, `lastNote` out).
- **`-Modal`** disables the main window until the modal closes; its own buttons work normally (including one
  calling `Close-UICanvasWindow`). `Show-UICanvasWindow` **returns immediately** for both kinds of window, so do
  not put code after it that expects the window to have closed — react to what the window did from the window's
  own actions, or through state (`Watch-UICanvasState`, or a label bound to the key it sets).
- On **engine 1.4.1 and earlier**, `Show-UICanvasWindow` on a modal window blocked the action queue until the
  window closed, so buttons inside a modal never ran. If you must support that engine, leave `-Modal` off and use
  `-Topmost` instead.
- The window's title bar follows the app theme on its own: dark in a dark theme (Windows 10 1809 and later), and
  on Windows 11 the page's own background and text colours. It re-colours when the theme switches.
  `-TitleBarColor` / `-TitleBarText` override those colours when you want a specific caption.
- Define windows **before** `Show-PoshUICanvas`, like pages; they are not pages and don't appear in navigation.

## Native file/folder pickers
```powershell
$dir  = Select-UICanvasFolder -Description 'Pick a folder'
$file = Select-UICanvasFile -Title 'Pick a WIM' -Filter 'Images (*.wim;*.esd)|*.wim;*.esd'
```
(Or use the composite controls `Add-UICanvasFolderPicker` / `Add-UICanvasFilePicker` for a field+Browse button.)

## Animation
```powershell
Set-UICanvasAnimate -Name card -Property Opacity -To 1 -From 0 -Duration 250 -Easing CubicOut
Set-UICanvasAnimate -Name panel -Property Y -To 0 -From 12 -Duration 220
```
Animates `Opacity`/`Width`/`Height`/`X`/`Y` on a named control. `-Easing` ∈ `Linear|CubicOut|CubicInOut|...`.
Containers also support a one-shot **stagger-in** via `-Properties @{ Stagger = 60 }` (children cascade in).

Those five properties are the whole runtime animation surface — no rotation, scale, colour, blur or clip,
and nothing that **sequences** ("A, then B 300ms later, while C is still moving"). For any of that, use a
`Storyboard` inside an `Add-UICanvasXaml` island: see [16-animation-and-motion.md](16-animation-and-motion.md).

## Light / dark at runtime
```powershell
Set-UICanvasTheme Toggle        # or Light / Dark - switches the open window in place
Get-UICanvasTheme               # 'Light' or 'Dark'
```
Every control recolours, including colours set from actions - see
[05-theming.md](05-theming.md#switching-lightdark-while-the-app-runs) for colour maps.

## Keyboard shortcuts
```powershell
Add-UICanvasShortcut 'Ctrl+S' -Action { Submit-UICanvas }   # authoring-time registration
Add-UICanvasShortcut 'F5' -Action { Set-UICanvasState refresh ((Get-UICanvasState refresh) + 1) }
```
Registers a global gesture whose action runs like any other.

## Live values without state: `-Refresh`
Any control whose `-Label`/`-Value` is a **scriptblock**, combined with `-Refresh <seconds>`, re-evaluates on a
timer. Useful for clocks, counters, or a hidden "ticker" that streams data into state:
```powershell
Add-UICanvasLabel -Name ticker -Refresh 2 -Label {
    Set-UICanvasState cpu (Get-Random -Min 10 -Max 90)      # side-effect: update state every 2s
    "updated $(Get-Date -Format HH:mm:ss)"
}
```

## Security model (what an agent must respect)
- The engine validates the definition path: **local only**, no UNC, no `..` traversal, `.ps1`/`.json` only.
- **Passwords** are DPAPI-protected and returned as SecureString; never echoed/logged in plaintext.
- **Hyperlinks/markdown links** open only safe schemes (`http`/`https`/`mailto`/`file`).
- Actions, async, and spliced XAML run **in-process, full-privilege** — the trust boundary is *whoever runs the
  `.ps1`*. Don't author actions that execute untrusted input.

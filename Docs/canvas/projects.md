# Projects: XAML pages with a script beside each

A PoshUI app can be a folder instead of one script. Each page is a XAML file, and a PowerShell script beside it
says what the page's named elements do. Layout lives in the `.xaml`, behaviour in the `.ps1`.

Use a project when the app has design-heavy screens, when a list is better drawn by one template than by a control
per row, or when someone hands you XAML. For a short tool, one script of `Add-UICanvas*` calls is still quicker.
Both ways use the same engine, looks and runtime commands.

![The People page of the sample project](/images/project/people-dark.png)

## The folder

```
MyTool\
  App.psd1          title, look, pages, shared function files   (optional)
  App.ps1           shared functions                            (optional)
  Pages\Home.xaml   the page
  Pages\Home.ps1    what the page does                          (optional)
```

Start one and run it:

```powershell
New-PoshUIProject .\MyTool -Title 'My tool'
Show-PoshUIProject .\MyTool
```

`PoshUI\Examples\Project-Hello` is a two-page sample with a searchable list.

## App.psd1

Every setting is optional. With no `App.psd1` at all, each `.xaml` file in `Pages\` is a page, in name order.

```powershell
@{
    Title      = 'My tool'
    Look       = 'Fluent'      # the default for a project; or 'Classic'
    Theme      = 'Auto'        # Light, Dark, Auto
    Navigation = 'Sidebar'     # None, Sidebar, Compact, Top; Sidebar when there is more than one page
    Width      = 1000
    Height     = 660

    Pages      = @(
        'Home'                                           # Pages\Home.xaml (+ Pages\Home.ps1)
        @{ Name = 'People'; Title = 'People'; Icon = 'E716' }
        @{ Name = 'Person'; Hidden = $true; Parent = 'People' }   # a detail page, reached with Show-UIPage
    )

    Library    = @('Lib\Data.ps1')                       # functions for every page script and background job
    Colors     = @{ Light = @{ CardBackgroundBrush = '#F3F6FB' }; Dark = @{ CardBackgroundBrush = '#1F2937' } }
}
```

| Setting | Meaning |
|---|---|
| `Title`, `Description`, `WindowTitleText`, `WindowTitleIcon`, `SidebarHeaderText`, `SidebarHeaderIcon` | As on `New-PoshUICanvas`. `Title` defaults to the folder's name. |
| `Look`, `Theme`, `Navigation`, `Width`, `Height`, `MinWidth`, `MinHeight`, `HideTitleBar`, `AllowCancel` | As on `New-PoshUICanvas`. |
| `Pages` | The pages, in order. A name, or a table with `Name`, `Title`, `Icon`, `Description`, `Xaml`, `Script`, `Hidden`, `Parent`, `Padding`. |
| `Library` | Function files loaded into the action runspace and every background job, like `-Backend`. `App.ps1` in the project folder is loaded first without being listed. |
| `Colors` | `Light` and `Dark` tables of theme colours, as for `Set-UITheme -Light` / `-Dark`. |

A page's title is what the navigation shows and what `Show-UIPage` takes. Titles must differ.

## A page's XAML

Ordinary WPF markup with any root element. The WPF namespaces are added when the file leaves them out. Name the
elements the script works with:

```xml
<Grid Margin="32">
    <StackPanel>
        <TextBox x:Name="NameBox" Width="260" />
        <Button x:Name="Greet" Content="Greet" Style="{DynamicResource CanvasPrimaryButtonStyle}" />
        <TextBlock x:Name="Greeting" Foreground="{DynamicResource BodyForegroundBrush}" />
    </StackPanel>
</Grid>
```

- **The look applies by itself.** A plain `<Button>`, `<TextBox>`, `<ListBox>`, `<CheckBox>`, `<ComboBox>` and the
  other common controls are drawn in the app's look. A style of your own in the root element's resources, or one
  named on the element, wins.
- **Colours follow the theme** when they are written as `{DynamicResource <key>}`, for example
  `BodyForegroundBrush`, `SecondaryForegroundBrush`, `CardBackgroundBrush`, `BorderBrush`, `AccentBrush`.
- **No code in the file.** `x:Class`, event-handler attributes (`Click="..."`) and markup that reaches .NET types
  by name (`x:Static`, `clr-namespace:`, `x:Code`, `ObjectDataProvider`) are refused, at every trust level. The
  page shows a red line naming what was refused. Only the page's script can make an element do something.
- **Names are shared by the whole app.** Keep `x:Name` values unique across pages.

## A page's script

The script runs once, in the action runspace, the first time its page is built. It registers handlers:

```powershell
# The element's own event: a click for a button, a change for an input, a selection for a list.
Register-UIAction Greet {
    Set-UIProperty Greeting Text "Hello, $(Get-UIValue NameBox)."
}

# Any event of the element, by its WPF name.
Register-UIAction NameBox KeyDown {
    if ("$($UIEvent.Args.Key)" -in 'Return', 'Enter') { Set-UIProperty Greeting Text 'Enter pressed.' }
}

# Every time the page is shown.
Register-UIPageLoaded {
    Set-UIProperty People ItemsSource (Get-People)
}
```

| In a handler | Is |
|---|---|
| `$UIEvent.Name` | the element's name |
| `$UIEvent.Event` | the event (`Clicked`, `ValueChanged`, or the name you registered) |
| `$UIEvent.Value` | the element's value: text, a checked state, a list's selected row |
| `$UIEvent.Args` | the event's own arguments, for an event registered by name |
| `$UIEvent.Page` | the page on show |

Things to know:

- **A page is built again on every visit.** Values the user typed are kept, and handlers are hooked again for you.
  Anything the script put on the page (a list's rows, a text) is not, so set it in `Register-UIPageLoaded`.
- **Each page script has its own scope.** Its functions and `$script:` variables are not visible to other pages.
  Shared functions go in `App.ps1` or a `Library` file; shared data goes in state (`Set-UICanvasState`).
- **Handlers run one at a time**, in turn with the app's other actions. An event that fires again before its
  handler has started (typing, a mouse move) runs the handler once, not once per event; key presses and mouse
  clicks each run. For long work, start a background job with `Start-UIAsync`.
- **The runtime commands are the Canvas ones.** `Get-UIValue`, `Set-UIValue`, `Set-UIProperty`, `Show-UIPage` and
  `Start-UIAsync` are short names for `Get-UICanvasValue`, `Set-UICanvasValue`, `Set-UICanvasProperty`,
  `Show-UICanvasPage` and `Start-UICanvasAsync`. Toasts, dialogs, state and the rest work as in any action.
- **An error in a page script or handler** is logged with its file and line, and shown as a toast.

## Lists: data plus one template

Give a list an `ItemTemplate` and hand it rows. The template draws each row; no control is built per item.

```xml
<ListBox x:Name="People">
    <ListBox.ItemTemplate>
        <DataTemplate>
            <StackPanel>
                <TextBlock Text="{Binding Name}" FontWeight="SemiBold" />
                <ItemsControl ItemsSource="{Binding Skills}" />
            </StackPanel>
        </DataTemplate>
    </ListBox.ItemTemplate>
</ListBox>
```

```powershell
Set-UIProperty People ItemsSource @(
    @{ Name = 'Avery'; Skills = @('PowerShell', 'Networking') }
    @{ Name = 'Bao';   Skills = @('Imaging') }
)

Register-UIAction People { Set-UIProperty Detail Text $UIEvent.Value.Name }
```

Rows can be hashtables or objects, with lists and tables inside them at any depth. A field binds by name
(`{Binding Name}` or `{Binding [Name]}`), names are not case sensitive, and a field a row does not have is empty.
The selected row reads the same way in the script: `$row.Name` or `$row['Name']`.

A `DataGrid`, or a list with no template, gets its rows as a flat table, as before.

## Keyboard and screen readers

The window, the navigation and the look's controls work with the keyboard and with Narrator without any work in
the page:

- **Tab** moves through the page's controls, then the theme button and the navigation, and round again. **Enter**
  or **Space** presses the focused button; the arrow keys move between navigation items and inside a list.
  **Alt+Left** goes back to the page shown before.
- **A focus ring** marks the focused control when focus came from the keyboard.
- **Navigation items and title-bar buttons** have names a screen reader says.
- **Toasts and the status line** are read out as they appear; an error interrupts, anything else waits its turn.
- **A templated list's rows** are named by their `Name` field (then `Title`, `Text`, `Label`).

What the page has to supply:

- **A name for each input.** A text box, list, combo box or slider has no text of its own, so say what it is:

  ```xml
  <TextBox x:Name="NameBox" AutomationProperties.Name="Your name" />
  ```

  A `<Label Target="{Binding ElementName=NameBox}">` does the same. A button whose content is an icon needs a name
  too. The engine log lists the inputs of a page that have none, once per page.
- **Live text.** Mark a text the script changes so a screen reader says the new text:

  ```xml
  <TextBlock x:Name="Greeting" AutomationProperties.LiveSetting="Polite" />
  ```

  `Set-UIProperty Greeting Text ...` and `Set-UIValue` then announce it. Use `Assertive` only for something the
  user must hear at once.
- **Order.** Tab follows the order of the elements in the file; put them in reading order, or set `TabIndex`.

## Sealing a project

A project is a folder of loose files: whoever can write to the folder can change what the app runs. That matters
most for an app that runs elevated, or from a share. A seal closes it.

```powershell
Protect-PoshUIProject .\MyTool -Certificate $cert      # writes and signs App.cat
Show-PoshUIProject .\MyTool -RequireSigned
```

- **`Protect-PoshUIProject`** writes `App.cat`, a catalog with the hash of every file in the folder. Sign it with
  `-Certificate`, or leave that out and sign `App.cat` with your own tool (`signtool`,
  `Set-AuthenticodeSignature`). Seal again after every change.
- **`-RequireSigned`** starts the project only when `App.cat` carries a signature this computer trusts and the
  folder matches it exactly: nothing changed, nothing added, nothing removed. The error names the files that differ.
- **After the check** the engine holds every file it loads to the hash that was checked: page XAML, page scripts,
  `App.ps1` and the `Library` files. A file that changes while the app runs is refused, with a toast and an audit
  line in the log, and is not run.
- **The engine must be the signed build.** A sealed project is not started on an unsigned engine.

Three things turn the requirement on, and none can turn it off for the others: the `-RequireSigned` switch,
`POSHUI_REQUIRE_SIGNED=1` in the environment, and `RequireSigned = $true` in `App.psd1`.

::: warning Where the requirement must live
A seal only protects when the requirement comes from somewhere the project folder cannot change. Set
`POSHUI_REQUIRE_SIGNED=1` for the computer, or put `-RequireSigned` in the script or shortcut that starts the app
and protect that file. `RequireSigned` in `App.psd1` is a convenience: `App.psd1` is one of the files being
protected, so someone who can edit it can remove the line.
:::

What a seal does not cover:

- **Files outside the folder.** A page, script or library file outside the project folder is refused when the
  project must be sealed.
- **Files a module loads by itself.** A `.psd1` or `.psm1` library is held to its hash, and everything in the
  folder is checked at start, but files that module loads later are not checked again.
- **Files the app writes.** Keep logs and results outside the folder, or the folder no longer matches its seal.
- **The same user.** Someone running as the user who starts the app can already do what the app can do.

## Limits

- The window, title bar and navigation come from the engine; a page's XAML is the page's content.
- XAML written for WinUI needs editing: `{ThemeResource}` becomes `{DynamicResource}`, and `x:Bind`,
  `NavigationView` and `InfoBar` do not exist in WPF.
- Page scripts run in Windows PowerShell 5.1.

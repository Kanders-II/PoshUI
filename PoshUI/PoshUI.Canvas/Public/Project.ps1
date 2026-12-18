# Project mode: an app as a folder of XAML pages, each with a PowerShell script beside it.
#
#   MyTool\
#     App.psd1          title, look, pages, shared function files
#     App.ps1           optional: shared functions (loaded like a -Backend file)
#     Pages\Home.xaml   the page: plain WPF XAML, elements named with x:Name
#     Pages\Home.ps1    what the page does: Register-UIAction, Register-UIPageLoaded
#
# Show-PoshUIProject builds the same definition New-PoshUICanvas + Add-UICanvasPage + Add-UICanvasXaml would: one
# page per XAML file, filling the page. The engine runs each page's script once, in the action runspace, the first
# time the page is built.

$script:ProjectKeys = 'Title', 'Description', 'Theme', 'Look', 'Navigation', 'Width', 'Height', 'MinWidth', 'MinHeight',
    'SidebarHeaderText', 'SidebarHeaderIcon', 'WindowTitleIcon', 'WindowTitleText', 'HideTitleBar', 'AllowCancel',
    'Library', 'Pages', 'Colors'
$script:ProjectPageKeys = 'Name', 'Title', 'Icon', 'Description', 'Xaml', 'Script', 'Hidden', 'Parent', 'Padding'

function script:Resolve-PoshUIProjectFile([string]$Root, [string]$Path, [string]$What) {
    $full = if ([System.IO.Path]::IsPathRooted($Path)) { $Path } else { [System.IO.Path]::Combine($Root, $Path) }
    $full = [System.IO.Path]::GetFullPath($full)
    if (-not (Test-Path -LiteralPath $full -PathType Leaf)) { throw "Show-PoshUIProject: $What '$Path' was not found (looked for $full)." }
    $full
}

# Reads App.psd1 as data: the file must be one table of literal values, and nothing in it is run. Done with the
# parser, not Import-PowerShellDataFile: that command is missing in a Windows PowerShell started from PowerShell 7
# (the inherited module path hides its module), and a project must not open half-configured because of it.
function script:Read-PoshUIProjectData([string]$Path) {
    $tokens = $null; $errors = $null
    $ast = [System.Management.Automation.Language.Parser]::ParseFile($Path, [ref]$tokens, [ref]$errors)
    if ($errors -and $errors.Count -gt 0) { throw "Show-PoshUIProject: '$Path' has a syntax error at line $($errors[0].Extent.StartLineNumber): $($errors[0].Message)" }
    $table = $ast.Find({ param($n) $n -is [System.Management.Automation.Language.HashtableAst] }, $false)
    if (-not $table) { throw "Show-PoshUIProject: '$Path' must hold one table of settings: @{ Title = '...' }." }
    try { $table.SafeGetValue() }
    catch { throw "Show-PoshUIProject: '$Path' may only hold plain values (text, numbers, `$true/`$false, lists and tables), not commands or variables. $($_.Exception.InnerException.Message)" }
}

function Show-PoshUIProject {
    <#
    .SYNOPSIS
    Runs a PoshUI project: a folder of XAML pages with a PowerShell script beside each one.
    .DESCRIPTION
    The folder holds App.psd1 (optional), Pages\<Name>.xaml and, beside each page, Pages\<Name>.ps1.

    App.psd1 is a table of settings. All are optional:
        Title, Description, Theme (Light, Dark, Auto), Look (Fluent is the default; Classic),
        Navigation (None, Sidebar, Compact, Top; default Sidebar with more than one page),
        Width, Height, MinWidth, MinHeight, WindowTitleText, WindowTitleIcon, SidebarHeaderText, SidebarHeaderIcon,
        HideTitleBar, AllowCancel
        Library  files of functions every page script and background job can call (the same as -Backend).
                 App.ps1 in the project folder is added by itself.
        Colors   @{ Light = @{ ... }; Dark = @{ ... } } - theme colours, as for Set-UITheme -Light / -Dark.
        Pages    the pages, in order. Each is a name ('Home' means Pages\Home.xaml) or a table:
                 @{ Name; Title; Icon; Xaml; Script; Hidden; Parent; Padding }
                 Without Pages, every .xaml file in Pages\ is a page, in name order.

    A page's XAML is ordinary WPF markup with any root element (a Grid, a DockPanel, a ScrollViewer). It cannot hold
    code: x:Class, event handler attributes and anything that reaches .NET types by name are refused. Give an element
    an x:Name and the page script works with it:

        Register-UIAction Save { Set-UIValue Status "Saved $(Get-UIValue NameBox)" }     # the element's own event
        Register-UIAction NameBox KeyDown { if ($UIEvent.Args.Key -eq 'Enter') { ... } }  # any event, by name
        Register-UIPageLoaded { Set-UIProperty People ItemsSource (Get-People) }          # every time the page shows

    A page is built again on each visit, so fill lists in Register-UIPageLoaded, not at the top of the script.
    Element names are shared by the whole app: keep them unique across pages.
    .PARAMETER Path
    The project folder, or its App.psd1. Default: the current folder.
    .PARAMETER Validate
    Build and check the definition without opening the window (as Show-PoshUICanvas -Validate).
    .EXAMPLE
    Show-PoshUIProject .\MyTool
    #>
    [CmdletBinding()]
    param(
        [Parameter(Position = 0)][string]$Path = '.',
        [switch]$Validate, [switch]$NoWait, [switch]$AppDebug
    )

    $item = Get-Item -LiteralPath $Path -ErrorAction Stop
    if ($item.PSIsContainer) { $root = $item.FullName; $manifest = Join-Path $root 'App.psd1' }
    else { $manifest = $item.FullName; $root = Split-Path -Parent $manifest }

    $app = @{}
    if (Test-Path -LiteralPath $manifest -PathType Leaf) {
        $app = Read-PoshUIProjectData $manifest
        foreach ($k in $app.Keys) { if ($k -notin $script:ProjectKeys) { Write-Warning "Show-PoshUIProject: App.psd1 has a setting '$k' that is not known and was ignored." } }
    }

    # The pages: App.psd1's list, or every XAML file in Pages\.
    $entries = @(if ($app.ContainsKey('Pages')) { $app.Pages } else {
            $pagesDir = Join-Path $root 'Pages'
            if (Test-Path -LiteralPath $pagesDir -PathType Container) { Get-ChildItem -LiteralPath $pagesDir -Filter '*.xaml' | Sort-Object Name | ForEach-Object { $_.BaseName } }
        })
    if ($entries.Count -eq 0) { throw "Show-PoshUIProject: '$root' has no pages. Add Pages\<Name>.xaml, or list them under Pages in App.psd1." }

    $pages = foreach ($e in $entries) {
        $p = if ($e -is [System.Collections.IDictionary]) { $e } else { @{ Name = [string]$e } }
        foreach ($k in $p.Keys) { if ($k -notin $script:ProjectPageKeys) { Write-Warning "Show-PoshUIProject: a page has a setting '$k' that is not known and was ignored." } }
        $name = [string]$p.Name
        if (-not $name -and $p.Xaml) { $name = [System.IO.Path]::GetFileNameWithoutExtension([string]$p.Xaml) }
        if (-not $name) { throw "Show-PoshUIProject: a page under Pages has neither a Name nor a Xaml file." }
        $xaml = Resolve-PoshUIProjectFile $root $(if ($p.Xaml) { [string]$p.Xaml } else { "Pages\$name.xaml" }) "the XAML file of page '$name',"
        $script = $null
        if ($p.Script) { $script = Resolve-PoshUIProjectFile $root ([string]$p.Script) "the script of page '$name'," }
        else {
            $beside = [System.IO.Path]::ChangeExtension($xaml, '.ps1')
            if (Test-Path -LiteralPath $beside -PathType Leaf) { $script = $beside }
        }
        @{ Name = $name; Title = $(if ($p.Title) { [string]$p.Title } else { $name }); Icon = $p.Icon; Description = $p.Description
            Xaml = $xaml; Script = $script; Hidden = [bool]$p.Hidden; Parent = $p.Parent; Padding = $(if ($null -ne $p.Padding) { [string]$p.Padding } else { '0' }) }
    }
    $pages = @($pages)
    $dupe = $pages | Group-Object { $_.Title } | Where-Object Count -gt 1 | Select-Object -First 1
    if ($dupe) { throw "Show-PoshUIProject: two pages are titled '$($dupe.Name)'. Page titles must differ." }

    # Shared functions: App.ps1 first, then Library, each loaded into the action runspace and every background job.
    $library = @()
    $appScript = Join-Path $root 'App.ps1'
    if (Test-Path -LiteralPath $appScript -PathType Leaf) { $library += $appScript }
    foreach ($l in @($app.Library)) { if ($l) { $library += Resolve-PoshUIProjectFile $root ([string]$l) 'the Library file' } }

    $title = if ($app.Title) { [string]$app.Title } else { Split-Path -Leaf $root }
    $visible = @($pages | Where-Object { -not $_.Hidden }).Count
    $new = @{
        Title      = $title
        Look       = $(if ($app.Look) { [string]$app.Look } else { 'Fluent' })
        Navigation = $(if ($app.Navigation) { [string]$app.Navigation } elseif ($visible -gt 1) { 'Sidebar' } else { 'None' })
    }
    foreach ($k in 'Description', 'Theme', 'Width', 'Height', 'MinWidth', 'MinHeight', 'SidebarHeaderText', 'SidebarHeaderIcon', 'WindowTitleIcon', 'WindowTitleText') {
        if ($app.ContainsKey($k) -and $null -ne $app[$k] -and "$($app[$k])" -ne '') { $new[$k] = $app[$k] }
    }
    if ($app.ContainsKey('AllowCancel')) { $new.AllowCancel = [bool]$app.AllowCancel }
    if ($app.HideTitleBar) { $new.HideTitleBar = $true }
    if ($library.Count -gt 0) { $new.Backend = $library }

    [void](New-PoshUICanvas @new)
    if ($app.Colors -is [System.Collections.IDictionary]) {
        $colors = @{}
        foreach ($mode in 'Light', 'Dark') { if ($app.Colors[$mode] -is [System.Collections.IDictionary]) { $colors[$mode] = $app.Colors[$mode] } }
        if ($colors.Count -gt 0) { Set-UITheme @colors | Out-Null }
    }

    foreach ($p in $pages) {
        $page = @{ Title = $p.Title; Layout = 'Dock'; Padding = $p.Padding }
        if ($p.Icon) { $page.Icon = [string]$p.Icon }
        if ($p.Description) { $page.Description = [string]$p.Description }
        if ($p.Hidden) { $page.Hidden = $true }
        if ($p.Parent) { $page.Parent = [string]$p.Parent }
        [void](Add-UICanvasPage @page)
        $props = @{ Dock = 'Fill'; ProjectPage = $p.Title }
        if ($p.Script) { $props.CodeBehind = $p.Script }
        Add-UICanvasXaml -Name ('__page_' + ($p.Name -replace '[^A-Za-z0-9_]', '_')) -Path $p.Xaml -Properties $props | Out-Null
    }

    $show = @{}
    if ($Validate) { $show.Validate = $true }
    if ($NoWait) { $show.NoWait = $true }
    if ($AppDebug) { $show.AppDebug = $true }
    Show-PoshUICanvas @show
}

function New-PoshUIProject {
    <#
    .SYNOPSIS
    Creates a starter PoshUI project folder: App.psd1 and one page (Pages\Home.xaml with Pages\Home.ps1).
    .PARAMETER Path
    The folder to create. It must not already hold an App.psd1.
    .PARAMETER Title
    The app's title. Default: the folder's name.
    .EXAMPLE
    New-PoshUIProject .\MyTool -Title 'My tool'; Show-PoshUIProject .\MyTool
    #>
    [CmdletBinding(SupportsShouldProcess)]
    param([Parameter(Mandatory, Position = 0)][string]$Path, [string]$Title)

    $root = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Path)
    if (Test-Path -LiteralPath (Join-Path $root 'App.psd1')) { throw "New-PoshUIProject: '$root' already has an App.psd1." }
    if (-not $Title) { $Title = Split-Path -Leaf $root }
    if (-not $PSCmdlet.ShouldProcess($root, 'Create a PoshUI project')) { return }

    $pagesDir = Join-Path $root 'Pages'
    [void][System.IO.Directory]::CreateDirectory($pagesDir)
    $utf8 = New-Object System.Text.UTF8Encoding $true   # Windows PowerShell reads a script without a BOM as ANSI

    $manifest = @"
@{
    Title  = '$($Title -replace "'", "''")'
    Look   = 'Fluent'      # or 'Classic'
    Theme  = 'Auto'        # Light, Dark, Auto
    Width  = 900
    Height = 600

    # The pages, in order. Leave Pages out and every .xaml file in Pages\ is a page.
    Pages  = @(
        @{ Name = 'Home'; Title = 'Home' }
    )

    # Files of functions every page script and background job can call.
    # Library = @('Lib\Data.ps1')
}
"@
    $xaml = @'
<Grid Margin="32">
    <StackPanel MaxWidth="520" HorizontalAlignment="Left">
        <TextBlock Text="Hello" FontSize="28" FontWeight="SemiBold" Foreground="{DynamicResource BodyForegroundBrush}" />
        <TextBlock Text="Type a name and press the button." Margin="0,8,0,16" Foreground="{DynamicResource BodyForegroundBrush}" />
        <TextBox x:Name="NameBox" Width="260" HorizontalAlignment="Left" AutomationProperties.Name="Your name" />
        <Button x:Name="Greet" Content="Greet" Margin="0,12,0,0" HorizontalAlignment="Left" Padding="16,6" />
        <TextBlock x:Name="Greeting" AutomationProperties.LiveSetting="Polite" Margin="0,16,0,0" FontSize="16" Foreground="{DynamicResource BodyForegroundBrush}" />
    </StackPanel>
</Grid>
'@
    $script = @'
# What the Home page does. This file runs once, the first time the page is built.

Register-UIAction Greet {
    $name = Get-UIValue NameBox
    if (-not $name) { $name = 'world' }
    Set-UIProperty Greeting Text "Hello, $name."
}

# Runs every time the page is shown (the page is built again on each visit).
Register-UIPageLoaded {
    Set-UIProperty Greeting Text ''
}
'@
    [System.IO.File]::WriteAllText((Join-Path $root 'App.psd1'), $manifest, $utf8)
    [System.IO.File]::WriteAllText((Join-Path $pagesDir 'Home.xaml'), $xaml, (New-Object System.Text.UTF8Encoding $false))
    [System.IO.File]::WriteAllText((Join-Path $pagesDir 'Home.ps1'), $script, $utf8)
    Get-Item -LiteralPath $root
}

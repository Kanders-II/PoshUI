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
    'Library', 'Pages', 'Colors', 'RequireSigned'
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

# A sealed project is one whose folder holds App.cat, a signed catalog of every file in it (Protect-PoshUIProject).
# This checks the seal and returns the SHA-256 of each file in $Files. The check runs on a private copy of the folder
# (under the user's own temp folder), and the hashes are taken from that same copy, so what is hashed is exactly what
# was checked: a file swapped in the project folder during the check gains nothing, because the engine holds every
# later load to these hashes.
function script:Test-PoshUIProjectSeal([string]$Root, [string[]]$Files) {
    $Root = $Root.TrimEnd('\')
    if (-not (Test-Path -LiteralPath (Join-Path $Root 'App.cat') -PathType Leaf)) {
        throw "Show-PoshUIProject: '$Root' must be sealed and is not: App.cat is missing. Run Protect-PoshUIProject on the folder and sign App.cat."
    }
    $Files = @($Files | Where-Object { $_ } | Select-Object -Unique)
    foreach ($f in $Files) {
        if (-not $f.StartsWith($Root + '\', [System.StringComparison]::OrdinalIgnoreCase)) {
            throw "Show-PoshUIProject: '$f' is outside the project folder, so the seal does not cover it. A sealed project keeps its pages, scripts and library files inside the folder."
        }
    }
    $temp = Join-Path ([System.IO.Path]::GetTempPath()) 'PoshUI'
    [void][System.IO.Directory]::CreateDirectory($temp)
    $snap = Join-Path $temp ('seal-' + [guid]::NewGuid().ToString('N'))
    $sha = New-Object System.Security.Cryptography.SHA256CryptoServiceProvider   # this class also works under the FIPS policy
    try {
        Copy-Item -LiteralPath $Root -Destination $snap -Recurse -Force -ErrorAction Stop
        $cat = Join-Path $snap 'App.cat'
        $check = Test-FileCatalog -Path $snap -CatalogFilePath $cat -Detailed -FilesToSkip 'App.cat' -ErrorAction Stop
        if ($check.Status -ne 'Valid') {
            $now = $check.PathItems; $was = $check.CatalogItems
            $diff = @(foreach ($k in $was.Keys) { if (-not $now.ContainsKey($k)) { "$k (missing)" } elseif ($now[$k] -ne $was[$k]) { "$k (changed)" } }) +
                    @(foreach ($k in $now.Keys) { if (-not $was.ContainsKey($k)) { "$k (added)" } })
            $list = if ($diff.Count -gt 0) { ($diff | Sort-Object | Select-Object -First 8) -join ', ' } else { 'the catalog could not be read' }
            throw "Show-PoshUIProject: '$Root' does not match its seal: $list. If the change is yours, run Protect-PoshUIProject again and sign App.cat."
        }
        $sig = Get-AuthenticodeSignature -LiteralPath $cat
        if ($sig.Status -ne 'Valid') {
            throw "Show-PoshUIProject: '$Root' must be sealed with a trusted signature and App.cat is '$($sig.Status)'. Sign App.cat with a code-signing certificate this computer trusts."
        }
        Write-Verbose "Show-PoshUIProject: sealed by $($sig.SignerCertificate.Subject)"
        $hashes = @{}
        foreach ($f in $Files) {
            $hashes[$f] = [System.BitConverter]::ToString($sha.ComputeHash([System.IO.File]::ReadAllBytes((Join-Path $snap $f.Substring($Root.Length + 1))))).Replace('-', '')
        }
        $hashes
    }
    finally {
        $sha.Dispose()
        if (Test-Path -LiteralPath $snap) { Remove-Item -LiteralPath $snap -Recurse -Force -ErrorAction SilentlyContinue }
    }
}

function Protect-PoshUIProject {
    <#
    .SYNOPSIS
    Seals a PoshUI project: writes App.cat, a catalog of every file in the project folder, ready to be signed.
    .DESCRIPTION
    A project is a folder of loose files, so whoever can write to the folder can change what the app runs. A seal
    closes that: App.cat records the hash of every file in the folder, and your code-signing signature on App.cat
    says the record is yours. Show-PoshUIProject -RequireSigned then starts the project only when App.cat carries a
    signature this computer trusts and every file matches it - nothing changed, nothing added, nothing removed -
    and the engine refuses any page, page script or library file that changes after that.

    Sign App.cat with -Certificate, or afterwards with your own signing tool (signtool, Set-AuthenticodeSignature).
    Seal again after every change to the project. Keep files the app writes (logs, results) outside the folder.

    The requirement itself must come from somewhere the project folder cannot change: the -RequireSigned switch in
    the script or shortcut that starts the app, or the POSHUI_REQUIRE_SIGNED=1 environment variable set for the
    computer. RequireSigned = $true in App.psd1 also turns it on, but App.psd1 is one of the files being protected.
    .PARAMETER Path
    The project folder, or its App.psd1. Default: the current folder.
    .PARAMETER Certificate
    A code-signing certificate to sign App.cat with. Without it App.cat is written unsigned for you to sign.
    .PARAMETER TimestampServer
    A timestamp server URL, so the signature stays valid after the certificate expires. Used with -Certificate.
    .EXAMPLE
    Protect-PoshUIProject .\MyTool -Certificate (Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert)[0]
    Show-PoshUIProject .\MyTool -RequireSigned
    #>
    [CmdletBinding(SupportsShouldProcess)]
    param(
        [Parameter(Position = 0)][string]$Path = '.',
        [System.Security.Cryptography.X509Certificates.X509Certificate2]$Certificate,
        [string]$TimestampServer
    )
    $item = Get-Item -LiteralPath $Path -ErrorAction Stop
    $root = if ($item.PSIsContainer) { $item.FullName } else { Split-Path -Parent $item.FullName }
    $cat = Join-Path $root 'App.cat'
    if (-not $PSCmdlet.ShouldProcess($root, 'Seal the PoshUI project (write App.cat)')) { return }

    # Built outside the folder, so the catalog never lists itself, then moved in over the old one.
    $work = Join-Path ([System.IO.Path]::GetTempPath()) ('poshui-seal-' + [guid]::NewGuid().ToString('N'))
    [void][System.IO.Directory]::CreateDirectory($work)
    try {
        if (Test-Path -LiteralPath $cat) { Remove-Item -LiteralPath $cat -Force }
        $tmp = Join-Path $work 'App.cat'
        [void](New-FileCatalog -Path $root -CatalogFilePath $tmp -CatalogVersion 2 -ErrorAction Stop)
        Move-Item -LiteralPath $tmp -Destination $cat -Force
    }
    finally { Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue }

    $status = 'NotSigned'
    if ($Certificate) {
        $sign = @{ FilePath = $cat; Certificate = $Certificate; HashAlgorithm = 'SHA256' }
        if ($TimestampServer) { $sign.TimestampServer = $TimestampServer }
        $status = [string](Set-AuthenticodeSignature @sign -ErrorAction Stop).Status
    }
    else { Write-Warning "Protect-PoshUIProject: App.cat is written but not signed. Sign it with your code-signing certificate before the project is started with -RequireSigned." }
    $files = @(Get-ChildItem -LiteralPath $root -Recurse -File | Where-Object { $_.FullName -ne $cat }).Count
    [pscustomobject]@{ Catalog = $cat; Files = $files; Signature = $status }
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
    .PARAMETER RequireSigned
    Start the project only when it is sealed: App.cat (see Protect-PoshUIProject) carries a signature this computer
    trusts and every file in the folder matches it. The engine must be the signed build, and it refuses any page,
    page script or library file that changes afterwards. Also on with POSHUI_REQUIRE_SIGNED=1 in the environment,
    or RequireSigned = $true in App.psd1; none of the three can turn it off for the others.
    .EXAMPLE
    Show-PoshUIProject .\MyTool
    #>
    [CmdletBinding()]
    param(
        [Parameter(Position = 0)][string]$Path = '.',
        [switch]$Validate, [switch]$NoWait, [switch]$AppDebug, [switch]$RequireSigned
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

    # A sealed project: check the seal before anything is built, and hand the engine the hash of every file it will
    # load from disk, so a file that changes after this check is refused there.
    $sealed = $null
    if ($RequireSigned -or $env:POSHUI_REQUIRE_SIGNED -eq '1' -or $app.RequireSigned) {
        $sealed = Test-PoshUIProjectSeal $root (@($pages | ForEach-Object { $_.Xaml; $_.Script }) + $library)
    }

    [void](New-PoshUICanvas @new)
    if ($sealed) { $Global:_PoshUICanvas.Definition.Integrity = $sealed }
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

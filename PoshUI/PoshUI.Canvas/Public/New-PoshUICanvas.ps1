function New-PoshUICanvas {
    <#
    .SYNOPSIS
    Initializes a free-form Canvas UI for the v1 (.NET 4.8 / WPF) engine.
    .DESCRIPTION
    Creates a Canvas context and its first page. Place controls by absolute X/Y with
    Add-UICanvas* cmdlets, then call Show-PoshUICanvas to launch.
    .PARAMETER Backend
    Script (.ps1) or module (.psm1/.psd1) files with the app's own functions - the backend - loaded into every
    runspace an action runs in: the action runspace (actions, -OnChange, -Refresh, Watch-UICanvasState), each -Async
    job and an -Engine workflow. An action then calls the backend like any command, with no paths baked into it:
        New-PoshUICanvas -Title 'Disk check' -Backend .\Ops.ps1
        Add-UICanvasButton 'Check' -Async -Action { Set-UICanvasProperty lblOut 'Text' (Get-DiskReport -ComputerName (Get-UICanvasValue txtHost)) }
    A relative path is resolved against the calling script's folder. The file runs once per runspace (a .ps1 is
    dot-sourced, a module imported), so keep it to definitions; put work in functions. A file that fails to load is
    logged and shown as a toast, and the actions run without it. Under strict trust the files must sit in the app's
    folder.
    .PARAMETER Look
    Classic (the default) or Fluent. Fluent draws the window the way a Windows 11 app is: Mica behind the window
    (Windows 11 22H2 or later), the Windows accent colour, Segoe UI Variable, and Windows 11 buttons, text fields,
    combo boxes, check boxes, radio buttons, toggle switches, tabs and tooltips. -Theme still picks light, dark or
    Auto, and Set-UITheme still overrides any colour. POSHUI_FLUENT_MICA=0 turns Mica off; POSHUI_FLUENT_ACCENT=default
    uses Windows' default blue instead of the system accent.
    .EXAMPLE
    New-PoshUICanvas -Title "Deploy" -Navigation Sidebar
    Add-UICanvasButton "Go" -X 40 -Y 40 -Style Accent -Action { Submit-UICanvas }
    Show-PoshUICanvas
    #>
    [CmdletBinding()]
    param(
        [Parameter(Mandatory, Position = 0)][ValidateNotNullOrEmpty()][string]$Title,
        [string]$Description,
        [ValidateSet('Light', 'Dark', 'Auto')][string]$Theme = 'Auto',
        [ValidateSet('Classic', 'Fluent')][string]$Look = 'Classic',
        [string]$SidebarHeaderText,
        [string]$SidebarHeaderIcon,
        [string]$WindowTitleIcon,
        [Alias('WindowTitle')][string]$WindowTitleText,
        [bool]$AllowCancel = $true,
        [ValidateSet('None', 'Sidebar', 'Compact', 'Top')][string]$Navigation = 'None',
        # Chromeless window: hide the native title bar so a Canvas toolbar is the top chrome. The window stays
        # drag/resizable (add a close control, e.g. a toolbar action calling Submit-UICanvas).
        [switch]$HideTitleBar,
        [double]$Width, [double]$Height, [double]$MinWidth, [double]$MinHeight,
        [string[]]$Backend
    )

    $resolvedWindowTitle = if ($WindowTitleText) { $WindowTitleText } else { $Title }

    $ui = @{
        Title       = $Title
        Template    = 'Canvas'
        AllowCancel = $AllowCancel
        Branding    = @{
            WindowTitleText   = $resolvedWindowTitle
            SidebarHeaderText = if ($SidebarHeaderText) { $SidebarHeaderText } else { $Title }
            SidebarHeaderIcon = $SidebarHeaderIcon
            WindowTitleIcon   = $WindowTitleIcon
            Theme             = $Theme
            Navigation        = $Navigation
            HideTitleBar      = [bool]$HideTitleBar
        }
        Steps       = [System.Collections.Generic.List[hashtable]]::new()
    }
    if ($Look -ne 'Classic') { $ui.Branding.Look = $Look }   # absent = Classic, so a 2.0 definition is unchanged
    if ($Width)     { $ui.Branding.WindowWidth = $Width }
    if ($Height)    { $ui.Branding.WindowHeight = $Height }
    if ($MinWidth)  { $ui.Branding.WindowMinWidth = $MinWidth }
    if ($MinHeight) { $ui.Branding.WindowMinHeight = $MinHeight }
    if ($Description) { $ui.Description = $Description }
    if ($Backend) {
        # The engine loads these in its own runspaces, whose working folder is not this script's: resolve each
        # against the CALLING script's folder now, and refuse a file that is not there or not PowerShell.
        $caller = $PSCmdlet.MyInvocation.PSCommandPath
        $base = if ($caller) { Split-Path -Parent $caller } else { $PWD.ProviderPath }
        $ui.Backend = @(foreach ($b in $Backend) {
                if (-not $b) { continue }
                $full = if ([System.IO.Path]::IsPathRooted($b)) { $b } else { [System.IO.Path]::Combine($base, $b) }
                $full = [System.IO.Path]::GetFullPath($full)
                if (-not (Test-Path -LiteralPath $full -PathType Leaf)) { throw "New-PoshUICanvas -Backend: '$b' was not found (looked for $full)." }
                if ([System.IO.Path]::GetExtension($full) -notin '.ps1', '.psm1', '.psd1') { throw "New-PoshUICanvas -Backend: '$b' is not a .ps1, .psm1 or .psd1 file." }
                $full
            })
    }

    $Global:_PoshUICanvas = @{
        Definition  = $ui
        CurrentStep = $null
        TargetStack = [System.Collections.Generic.Stack[object]]::new()
        Names       = @{}      # control -Name -> the page it was declared on; duplicates are reported as they are added
        AutoPage    = $false
    }

    # Auto-create the first page; the first explicit Add-UICanvasPage reuses it.
    [void](Add-UICanvasPage -Title $Title -Description $Description)
    $Global:_PoshUICanvas.AutoPage = $true

    Write-Verbose "New-PoshUICanvas: $Title"
    $ui
}

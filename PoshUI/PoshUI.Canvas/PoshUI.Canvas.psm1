#Requires -Version 5.1

# PoshUI.Canvas — the one PoshUI module (2.0): free-form and layout pages for the .NET 4.8 / WPF engine.
# Authors build pages with Add-UICanvas* cmdlets; Show-PoshUICanvas hands the definition to PoshUI.exe
# (as a user-only JSON file, or in-process when the script runs inside its own app), which renders it and
# runs the actions.

$script:ModuleRoot = $PSScriptRoot

# The module and the engine move together: objects on the wire, the async lane and the trust policy live in
# the 2.0 engine. Warn at import if the PoshUI.exe we'd launch is older than this minimum.
$script:MinEngineVersion = [version]'2.0.0'
try {
    $parentRoot = Split-Path $PSScriptRoot -Parent
    $engine = @(
        (Join-Path $parentRoot 'bin\PoshUI.exe'),
        (Join-Path $PSScriptRoot 'bin\PoshUI.exe'),
        (Join-Path (Split-Path $parentRoot -Parent) 'Launcher\bin\Debug\PoshUI.exe'),
        (Join-Path (Split-Path $parentRoot -Parent) 'Launcher\bin\Release\PoshUI.exe')
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
    if ($engine) {
        $fv = (Get-Item $engine).VersionInfo.FileVersion
        if ($fv -and ([version]$fv) -lt $script:MinEngineVersion) {
            Write-Warning "PoshUI.Canvas needs engine >= $($script:MinEngineVersion) but found $fv at '$engine'. A 2.0 definition (-Backend, island slots, objects instead of JSON strings, -Async, the in-process hand-off) will not work on it. Rebuild the Launcher or install the 2.0 release."
        }
        # The engine runs every action with the script's own rights: say once when it is not the signed build.
        # A development build is never signed; set POSHUI_SKIP_SIGCHECK=1 to silence this while building it.
        if ($env:POSHUI_SKIP_SIGCHECK -ne '1') {
            $sig = Get-AuthenticodeSignature -LiteralPath $engine -ErrorAction SilentlyContinue
            if ($sig -and $sig.Status -ne 'Valid') {
                Write-Warning "PoshUI: the engine at '$engine' is not signed or its signature is invalid ($($sig.Status)). Use the signed release build, or set POSHUI_SKIP_SIGCHECK=1 for a development build."
            }
        }
    }
} catch { }

$publicFolder  = Join-Path $PSScriptRoot 'Public'
$privateFolder = Join-Path $PSScriptRoot 'Private'

foreach ($folder in @($privateFolder, $publicFolder)) {
    if (-not (Test-Path $folder)) { continue }
    Get-ChildItem -Path $folder -Filter '*.ps1' -Recurse -ErrorAction SilentlyContinue | ForEach-Object {
        try { . $_.FullName }
        catch { Write-Error "Failed to import $($_.FullName): $_" }
    }
}

# Export the public authoring + runtime surface.
Export-ModuleMember -Function @(
    'New-PoshUICanvas', 'Add-UICanvasPage', 'Show-PoshUICanvas', 'Set-UITheme',
    'Add-UICanvasControl',
    'Add-UICanvasLabel', 'Add-UICanvasButton', 'Add-UICanvasTextBox', 'Add-UICanvasMultiLine',
    'Add-UICanvasPassword', 'Add-UICanvasNumber', 'Add-UICanvasDropdown', 'Add-UICanvasListBox',
    'Add-UICanvasRadioGroup', 'Add-UICanvasCheckbox', 'Add-UICanvasToggle', 'Add-UICanvasSlider',
    'Add-UICanvasProgressBar', 'Add-UICanvasConsole', 'Add-UICanvasImage', 'Add-UICanvasHyperlink',
    'Add-UICanvasBanner', 'Add-UICanvasToolbar', 'Add-UICanvasFooter', 'New-UICanvasWindow', 'Add-UICanvasIcon', 'Add-UICanvasBadge', 'Add-UICanvasXaml', 'Add-UICanvasRepeater', 'Add-UICanvasShortcut', 'New-UICanvasState', 'Watch-UICanvasState', 'Add-UICanvasDataGrid', 'Add-UICanvasTreeView', 'Add-UICanvasAutoSuggest', 'Add-UICanvasMarkdown', 'Add-UICanvasRectangle', 'Add-UICanvasEllipse', 'Add-UICanvasLine',
    'Add-UICanvasCard', 'Add-UICanvasPanel', 'Add-UICanvasExpander',
    'Add-UICanvasTabs', 'Add-UICanvasTab', 'Add-UICanvasCarousel', 'Add-UICanvasMenu', 'Add-UICanvasGridSplitter', 'Add-UICanvasViewbox',
    'Add-UICanvasMetricCard', 'Add-UICanvasStatusCard', 'Add-UICanvasTableCard', 'Add-UICanvasChartCard',
    'Add-UICanvasSeparator', 'Add-UICanvasDatePicker', 'Add-UICanvasProgressRing',
    'Add-UICanvasNumberBox', 'Add-UICanvasDropDownButton', 'Add-UICanvasRichEdit',
    'Add-UICanvasRating', 'Add-UICanvasTimePicker', 'Add-UICanvasColorPicker',
    'Add-UICanvasWorkflowStep', 'Add-UICanvasWorkflow', 'Add-UICanvasScriptCard', 'Add-UICanvasWizardNav', 'Add-UICanvasWizardSteps',
    'Add-UICanvasFolderPicker', 'Add-UICanvasFilePicker',
    'Set-UICanvasValue', 'Set-UICanvasProperty', 'Get-UICanvasValue', 'Show-UICanvasPage', 'Submit-UICanvas',
    'Lock-UICanvasNavigation', 'Unlock-UICanvasNavigation', 'Set-UICanvasState', 'Get-UICanvasState', 'Set-UICanvasTheme', 'Get-UICanvasTheme', 'Set-UICanvasPageBadge', 'Set-UICanvasStatus', 'New-PoshUIApp', 'Set-UICanvasAnimate', 'Start-UICanvasAsync', 'Stop-UICanvasAsync', 'Get-UICanvasAsync', 'Show-UICanvasToast', 'Show-UICanvasDialog', 'Show-UICanvasFlyout', 'Show-UICanvasWindow', 'Close-UICanvasWindow', 'Select-UICanvasFolder', 'Select-UICanvasFile',
    'Install-PoshUIVSCode',
    'Show-PoshUIProject', 'New-PoshUIProject', 'Protect-PoshUIProject', 'Register-UIAction', 'Register-UIPageLoaded'
) -Alias @('Get-UIValue', 'Set-UIValue', 'Set-UIProperty', 'Show-UIPage', 'Start-UIAsync')

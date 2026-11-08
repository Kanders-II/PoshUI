function Install-PoshUIVSCode {
    <#
    .SYNOPSIS
    Sets a project folder up for editing PoshUI scripts in Visual Studio Code.

    .DESCRIPTION
    Writes two files into <Path>\.vscode:

    - poshui.code-snippets: the PoshUI snippets (type 'poshui-' in a .ps1 to see them: an app, a page, an action, an
      -Async action, a confirm dialog, a -Refresh label, state, a baked action).
    - extensions.json: recommends the PowerShell extension (ms-vscode.powershell), which brings syntax colouring,
      IntelliSense and PSScriptAnalyzer. When the file already exists the recommendation is added to it; a file that is
      not plain JSON (comments) is left alone and a warning says so.

    Completion of control names, properties, state keys and pages needs nothing installed: it comes with the
    PoshUI.Canvas module wherever the module is imported, VS Code included (put Import-Module PoshUI.Canvas at the top of
    the script, or in the PowerShell extension's profile).

    An existing snippets file is replaced only with -Force.

    .PARAMETER Path
    The project folder (the one VS Code opens). Default: the current folder.
    .PARAMETER Force
    Replace a poshui.code-snippets that differs from the module's.
    .EXAMPLE
    Install-PoshUIVSCode -Path D:\Projects\MyConsole
    #>
    [CmdletBinding(SupportsShouldProcess)]
    param([string]$Path = (Get-Location).Path, [switch]$Force)

    $source = Join-Path $script:ModuleRoot 'VSCode\poshui.code-snippets'
    if (-not (Test-Path -LiteralPath $source)) { throw "The module's snippets file is missing: $source" }
    if (-not (Test-Path -LiteralPath $Path -PathType Container)) { throw "Not a folder: $Path" }
    $vscode = Join-Path $Path '.vscode'
    $utf8 = New-Object System.Text.UTF8Encoding $false

    $snippets = Join-Path $vscode 'poshui.code-snippets'
    $want = [IO.File]::ReadAllText($source)
    if ((Test-Path -LiteralPath $snippets) -and [IO.File]::ReadAllText($snippets) -ne $want -and -not $Force) {
        Write-Warning "$snippets already exists and differs from the module's; use -Force to replace it."
    }
    elseif ($PSCmdlet.ShouldProcess($snippets, 'Write the PoshUI snippets')) {
        $null = New-Item -ItemType Directory -Force -Path $vscode
        [IO.File]::WriteAllText($snippets, $want, $utf8)
        Write-Verbose "Wrote $snippets"
    }

    $extensions = Join-Path $vscode 'extensions.json'
    $id = 'ms-vscode.powershell'
    if (Test-Path -LiteralPath $extensions) {
        $json = $null
        try { $json = [IO.File]::ReadAllText($extensions) | ConvertFrom-Json -ErrorAction Stop } catch { }
        if ($null -eq $json) { Write-Warning "$extensions is not plain JSON (comments?); add '$id' to its recommendations yourself."; return }
        $list = @($json.recommendations | Where-Object { $_ })
        if ($list -contains $id) { return }
        if ($PSCmdlet.ShouldProcess($extensions, "Recommend $id")) {
            $json | Add-Member -NotePropertyName recommendations -NotePropertyValue (@($list) + $id) -Force
            [IO.File]::WriteAllText($extensions, ($json | ConvertTo-Json -Depth 10), $utf8)
        }
    }
    elseif ($PSCmdlet.ShouldProcess($extensions, "Recommend $id")) {
        $null = New-Item -ItemType Directory -Force -Path $vscode
        [IO.File]::WriteAllText($extensions, "{`r`n  `"recommendations`": [ `"$id`" ]`r`n}`r`n", $utf8)
    }
}

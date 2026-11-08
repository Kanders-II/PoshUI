function Install-PoshUIVSCode {
    <#
    .SYNOPSIS
    Sets a project folder up for editing PoshUI scripts in Visual Studio Code.

    .DESCRIPTION
    Writes into <Path>\.vscode:

    - poshui.code-snippets: the PoshUI snippets (type 'poshui-' in a .ps1 to see them: an app, an app with a backend, a
      page, an action, an -Async action, a confirm dialog, a -Refresh label, state, a baked action).
    - extensions.json: recommends the PowerShell extension (ms-vscode.powershell), which brings syntax colouring,
      IntelliSense and PSScriptAnalyzer. When the file already exists the recommendation is added to it; a file that is
      not plain JSON (comments) is left alone and a warning says so.
    - with -Backend, poshui-backend.json: the backend files (New-PoshUICanvas -Backend), for completion of your own
      functions. The Canvas designer keeps this list in step with the script once it exists.

    Completion of control names, properties, state keys and pages needs nothing installed: it comes with the
    PoshUI.Canvas module wherever the module is imported, VS Code included.

    Completion of YOUR functions (the backend's) needs them defined in VS Code's PowerShell session. -AddToProfile adds a
    marked block to the VS Code PowerShell profile (for Windows PowerShell and PowerShell 7) that, when a session starts
    in a folder with .vscode\poshui-backend.json, defines an empty stand-in for each function in those files - the same
    name and parameters, no body. Nothing in the backend runs in the editor. Restart the PowerShell session (or VS
    Code) after the backend gains a function. Running -AddToProfile again replaces the block; nothing else in the
    profile changes.

    An existing snippets file is replaced only with -Force.

    .PARAMETER Path
    The project folder (the one VS Code opens). Default: the current folder.
    .PARAMETER Backend
    The backend files, relative to -Path or full paths: written to .vscode\poshui-backend.json.
    .PARAMETER AddToProfile
    Add (or refresh) the completion block in the VS Code PowerShell profile.
    .PARAMETER ProfilePath
    Which profile file(s) -AddToProfile writes. Default: Microsoft.VSCode_profile.ps1 under Documents\PowerShell and
    Documents\WindowsPowerShell.
    .PARAMETER Force
    Replace a poshui.code-snippets that differs from the module's.
    .EXAMPLE
    Install-PoshUIVSCode -Path D:\Projects\MyConsole
    .EXAMPLE
    Install-PoshUIVSCode -Path D:\Projects\MyConsole -Backend .\Ops.ps1 -AddToProfile
    #>
    [CmdletBinding(SupportsShouldProcess)]
    param(
        [string]$Path = (Get-Location).Path,
        [string[]]$Backend,
        [switch]$AddToProfile,
        [string[]]$ProfilePath,
        [switch]$Force
    )

    $source = Join-Path $script:ModuleRoot 'VSCode\poshui.code-snippets'
    if (-not (Test-Path -LiteralPath $source)) { throw "The module's snippets file is missing: $source" }
    if (-not (Test-Path -LiteralPath $Path -PathType Container)) { throw "Not a folder: $Path" }
    $Path = (Resolve-Path -LiteralPath $Path).ProviderPath
    $vscode = Join-Path $Path '.vscode'
    $utf8 = New-Object System.Text.UTF8Encoding $false

    # snippets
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

    # the PowerShell extension, recommended
    $extensions = Join-Path $vscode 'extensions.json'
    $id = 'ms-vscode.powershell'
    if (Test-Path -LiteralPath $extensions) {
        $json = $null
        try { $json = [IO.File]::ReadAllText($extensions) | ConvertFrom-Json -ErrorAction Stop } catch { }
        if ($null -eq $json) { Write-Warning "$extensions is not plain JSON (comments?); add '$id' to its recommendations yourself." }
        else {
            $list = @($json.recommendations | Where-Object { $_ })
            if ($list -notcontains $id -and $PSCmdlet.ShouldProcess($extensions, "Recommend $id")) {
                $json | Add-Member -NotePropertyName recommendations -NotePropertyValue (@($list) + $id) -Force
                [IO.File]::WriteAllText($extensions, ($json | ConvertTo-Json -Depth 10), $utf8)
            }
        }
    }
    elseif ($PSCmdlet.ShouldProcess($extensions, "Recommend $id")) {
        $null = New-Item -ItemType Directory -Force -Path $vscode
        [IO.File]::WriteAllText($extensions, "{`r`n  `"recommendations`": [ `"$id`" ]`r`n}`r`n", $utf8)
    }

    # the backend list (the same shape the designer writes, so it never rewrites an unchanged list)
    if ($Backend) {
        $rel = foreach ($b in $Backend) {
            $full = [IO.Path]::GetFullPath($(if ([IO.Path]::IsPathRooted($b)) { $b } else { Join-Path $Path $b }))
            if (-not (Test-Path -LiteralPath $full -PathType Leaf)) { throw "Install-PoshUIVSCode -Backend: '$b' was not found (looked for $full)." }
            if ($full.StartsWith($Path + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { $full.Substring($Path.Length + 1) } else { $full }
        }
        $quoted = @($rel | ForEach-Object { '    "' + ($_ -replace '\\', '\\' -replace '"', '\"') + '"' })
        $text = "{`r`n  `"files`": [`r`n" + ($quoted -join ",`r`n") + "`r`n  ]`r`n}`r`n"
        $listFile = Join-Path $vscode 'poshui-backend.json'
        if ($PSCmdlet.ShouldProcess($listFile, 'Write the backend list')) {
            $null = New-Item -ItemType Directory -Force -Path $vscode
            [IO.File]::WriteAllText($listFile, $text, $utf8)
            Write-Verbose "Wrote $listFile"
        }
    }

    # the profile block: stand-ins for the backend's functions, for completion
    if ($AddToProfile) {
        if (-not $ProfilePath) {
            $docs = [Environment]::GetFolderPath('MyDocuments')
            $ProfilePath = @((Join-Path $docs 'PowerShell\Microsoft.VSCode_profile.ps1'), (Join-Path $docs 'WindowsPowerShell\Microsoft.VSCode_profile.ps1'))
        }
        $begin = '# >>> PoshUI backend completion (Install-PoshUIVSCode -AddToProfile) >>>'
        $end = '# <<< PoshUI backend completion <<<'
        $block = $begin + "`r`n" + @'
# Defines an empty stand-in for each function a PoshUI project names in .vscode\poshui-backend.json, so the editor
# completes your backend's functions and their parameters. Nothing in those files runs here: each stand-in has the
# function's parameters and no body. PoshUI loads the real functions where actions run.
try {
    $poshuiList = Join-Path (Get-Location).ProviderPath '.vscode\poshui-backend.json'
    if (Test-Path -LiteralPath $poshuiList) {
        $poshuiRoot = Split-Path (Split-Path $poshuiList -Parent) -Parent
        foreach ($poshuiFile in @((Get-Content -LiteralPath $poshuiList -Raw | ConvertFrom-Json).files)) {
            $poshuiPath = if ([IO.Path]::IsPathRooted($poshuiFile)) { $poshuiFile } else { Join-Path $poshuiRoot $poshuiFile }
            if (-not (Test-Path -LiteralPath $poshuiPath)) { continue }
            $poshuiTokens = $null; $poshuiErrors = $null
            $poshuiAst = [System.Management.Automation.Language.Parser]::ParseFile($poshuiPath, [ref]$poshuiTokens, [ref]$poshuiErrors)
            foreach ($poshuiFn in $poshuiAst.FindAll({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] }, $true)) {
                $poshuiParams = if ($poshuiFn.Body.ParamBlock) { $poshuiFn.Body.ParamBlock.Extent.Text }
                                elseif ($poshuiFn.Parameters) { 'param(' + (($poshuiFn.Parameters | ForEach-Object { $_.Extent.Text }) -join ', ') + ')' }
                                else { 'param()' }
                Set-Item -Path ('function:global:' + $poshuiFn.Name) -Value ([scriptblock]::Create($poshuiParams + "`n# PoshUI backend stand-in - the real function is in $poshuiFile"))
            }
        }
    }
}
catch { }
Remove-Variable -Name poshui* -ErrorAction SilentlyContinue
'@ + "`r`n" + $end
        foreach ($p in $ProfilePath) {
            $old = if (Test-Path -LiteralPath $p) { [IO.File]::ReadAllText($p) } else { '' }
            $i = $old.IndexOf($begin); $j = $old.IndexOf($end)
            $new = if ($i -ge 0 -and $j -gt $i) { $old.Substring(0, $i) + $block + $old.Substring($j + $end.Length) }
                   else { $old + $(if ($old -and -not $old.EndsWith("`n")) { "`r`n" }) + $(if ($old) { "`r`n" }) + $block + "`r`n" }
            if ($new -ne $old -and $PSCmdlet.ShouldProcess($p, 'Add the PoshUI backend completion block')) {
                $null = New-Item -ItemType Directory -Force -Path (Split-Path $p -Parent)
                [IO.File]::WriteAllText($p, $new, $utf8)
                Write-Verbose "Updated $p"
            }
        }
    }
}

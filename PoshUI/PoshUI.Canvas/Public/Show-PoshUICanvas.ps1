function Show-PoshUICanvas {
    <#
    .SYNOPSIS
    Serializes the current canvas to JSON and launches the WPF engine (PoshUI.exe) to render it.
    .DESCRIPTION
    Writes the definition to a temp .json and runs PoshUI.exe with it. Returns the collected
    values once the window closes (when the engine emits a result file).
    #>
    [CmdletBinding()]
    param(
        [switch]$AppDebug,
        [switch]$NoWait,
        # Dry-run: serialize + validate the definition and return a summary WITHOUT launching the engine.
        # Also enabled by env POSHUI_CANVAS_NOLAUNCH=1 (used by CI to validate examples headlessly).
        [switch]$Validate
    )

    if (-not $Global:_PoshUICanvas) { throw "No canvas active. Call New-PoshUICanvas first." }
    $ui = $Global:_PoshUICanvas.Definition

    if ($Validate -or $env:POSHUI_CANVAS_NOLAUNCH -eq '1') {
        $json = $ui | ConvertTo-Json -Depth 32
        $parsed = $json | ConvertFrom-Json    # throws if the definition isn't valid JSON
        # An external tool can set POSHUI_CANVAS_DEFINITION_OUT to choose where the definition lands (a plain write
        # there); otherwise a file only this user can read, in %TEMP%\PoshUI.
        if ($env:POSHUI_CANVAS_DEFINITION_OUT) {
            $jsonPath = $env:POSHUI_CANVAS_DEFINITION_OUT
            [System.IO.File]::WriteAllText($jsonPath, $json, (New-Object System.Text.UTF8Encoding $false))
        }
        else { $jsonPath = New-SecureTempFile -Prefix 'validate' -Content $json }
        return [pscustomobject]@{
            Validated  = $true
            JsonPath   = $jsonPath
            Pages      = @($ui.Steps).Count
            Bytes      = [System.Text.Encoding]::UTF8.GetByteCount($json)
            Definition = $parsed
        }
    }

    # App mode: this script is running INSIDE PoshUI.exe (an app launched from its own exe, e.g.
    # MyApp.exe). Show the window in that process instead of starting a second one.
    $appHost = $Global:__PoshUIAppHost
    if ($null -ne $appHost) {
        if ($NoWait) {
            Write-Warning 'Show-PoshUICanvas -NoWait is not available when the app runs from its launcher; showing and waiting instead.'
        }
        # In app mode the engine IS this process: its working folder follows the script's current location, so a
        # relative -Path on a control resolves where the author stands.
        try { [System.Environment]::CurrentDirectory = $PWD.ProviderPath } catch { }
        # 2.0: the definition goes over as the objects it already is and the values come straight back - nothing
        # touches %TEMP%. A launcher built before 2.0 has no ShowDefinition; it still gets the file hand-off below.
        if ($appHost.PSObject.Methods['ShowDefinition']) {
            $resultJson = $appHost.ShowDefinition($ui, [string]$MyInvocation.PSCommandPath)
            return (ConvertFrom-UICanvasResult -Json $resultJson)
        }
        $jsonPath = New-SecureTempFile -Prefix 'canvas' -Content ($ui | ConvertTo-Json -Depth 32)   # user-only, UTF-8 without a BOM
        try { $appHost.ShowCanvas($jsonPath) }
        catch { Remove-Item $jsonPath -Force -ErrorAction SilentlyContinue; throw }
        return (Read-UICanvasResult -JsonPath $jsonPath)
    }

    # Resolve PoshUI.exe (same search order as the Wizard module's Initialize-UIContext).
    $exe = Get-PoshUIEnginePath
    # The signed release starts only the signed engine, and so does a sealed project (2.0). A source checkout, whose
    # module is not signed, keeps the warning it gets at import.
    Assert-PoshUIEngineSigned $exe -Sealed:([bool]$ui.Integrity)

    $tempDir = Join-Path ([System.IO.Path]::GetTempPath()) 'PoshUI'
    [void][System.IO.Directory]::CreateDirectory($tempDir)

    # Sweep what earlier runs left behind. Each launch writes a definition (a large canvas
    # serializes to a few hundred KB) AND the engine writes a per-launch .log beside it, so
    # without this the folder grows without limit - a real install had accumulated 75
    # definitions / 20 MB plus 80 stray logs. A day's grace keeps anything a concurrently
    # running instance might still be reading or writing.
    try {
        $cutoff = (Get-Date).AddDays(-1)
        foreach ($pattern in @('canvas_*.json', '*.result.json', 'canvas_*.log', 'PoshUI_*.log')) {
            Get-ChildItem $tempDir -Filter $pattern -ErrorAction SilentlyContinue |
                Where-Object { $_.LastWriteTime -lt $cutoff } |
                Remove-Item -Force -ErrorAction SilentlyContinue
        }
    }
    catch { }   # housekeeping must never stop the app from launching

    # A file only this user can read (2.0), UTF-8 without a BOM on every host; the engine reads it once and the
    # result comes back beside it the same way.
    $jsonPath = New-SecureTempFile -Prefix 'canvas' -Content ($ui | ConvertTo-Json -Depth 32)

    $argList = @("`"$jsonPath`"")
    if ($AppDebug) { $argList += '--debug' }

    Write-Verbose "Launching $exe $jsonPath"
    # The engine's working folder is the script's current location, not whatever .NET's was: relative paths in the
    # definition (an image, a markdown file) resolve where the author expects.
    $proc = Start-Process -FilePath $exe -ArgumentList $argList -WorkingDirectory $PWD.ProviderPath -PassThru
    # -NoWait hands the caller the process, so the definition must stay on disk - the engine
    # has not necessarily finished reading it yet. Those get collected by the sweep above.
    if ($NoWait) { return $proc }
    $proc.WaitForExit()
    Read-UICanvasResult -JsonPath $jsonPath
}

# Reads what the window collected - written beside the definition as <name>.result.json - and drops
# both files. Shared by the normal launch and app mode, so a result reads the same either way.
function script:Read-UICanvasResult {
    param([Parameter(Mandatory)][string]$JsonPath)
    $resultPath = [System.IO.Path]::ChangeExtension($JsonPath, '.result.json')
    try {
        if (Test-Path $resultPath) {
            try {
                $result = ConvertFrom-UICanvasResult -Json (Get-Content $resultPath -Raw)
                Remove-Item $resultPath -Force -ErrorAction SilentlyContinue   # don't leave the result on disk
                return $result
            }
            catch { }
        }
        return $null
    }
    finally {
        # The window has closed, so nothing is reading the definition any more. In a finally
        # block so it is dropped on every path, including the early return above.
        Remove-Item $JsonPath -Force -ErrorAction SilentlyContinue
    }
}

# One result, whichever way it arrived - the .result.json beside a definition file, or the text the in-process
# launcher hands back: parsed, with password fields (DPAPI-protected by the engine, prefix 'PoshUISecure:')
# unprotected to SecureStrings. Null when the window closed without a submit.
function script:ConvertFrom-UICanvasResult {
    param([string]$Json)
    if ([string]::IsNullOrWhiteSpace($Json)) { return $null }
    Convert-UICanvasSecrets ($Json | ConvertFrom-Json)
}

function script:Convert-UICanvasSecrets {
    param($obj)
    if ($null -eq $obj) { return $obj }
    try { Add-Type -AssemblyName System.Security -ErrorAction Stop } catch { }   # WinPS 5.1 doesn't auto-load it
    $entropy = [System.Text.Encoding]::UTF8.GetBytes('PoshUI_Canvas_Secret_v1')
    foreach ($p in @($obj.PSObject.Properties)) {
        $v = $p.Value
        if ($v -is [string] -and $v.StartsWith('PoshUISecure:')) {
            $ss = New-Object System.Security.SecureString
            try {
                $b64 = $v.Substring('PoshUISecure:'.Length)
                if ($b64) {
                    $bytes = [System.Security.Cryptography.ProtectedData]::Unprotect(
                        [Convert]::FromBase64String($b64), $entropy,
                        [System.Security.Cryptography.DataProtectionScope]::CurrentUser)
                    $plain = [System.Text.Encoding]::UTF8.GetString($bytes)
                    foreach ($ch in $plain.ToCharArray()) { $ss.AppendChar($ch) }
                    [Array]::Clear($bytes, 0, $bytes.Length)
                }
            }
            catch { Write-Verbose "unprotect '$($p.Name)' failed: $($_.Exception.Message)" }
            $ss.MakeReadOnly()
            $p.Value = $ss
        }
    }
    $obj
}

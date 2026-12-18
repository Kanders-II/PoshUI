# Finds the PoshUI.exe engine this module belongs with. One search order for every caller, so
# Show-PoshUICanvas (which launches it) and New-PoshUIApp (which copies it) can never disagree.
# Must the engine carry a valid signature before it is started?
#   - a sealed project: always;
#   - POSHUI_SIGNATURE_MODE=Enforce: yes; =Warn or =Disabled: no (the explicit way to run an unsigned engine);
#   - otherwise: yes when this module is itself the signed release, no in a source checkout.
function script:Test-PoshUIEngineSignatureRequired([bool]$Sealed, [string]$Mode, [bool]$ModuleSigned) {
    if ($Sealed) { return $true }
    switch -Regex ($Mode) {
        '^(?i)enforce$' { return $true }
        '^(?i)(warn|disabled)$' { return $false }
    }
    $ModuleSigned
}

function script:Test-PoshUIModuleSigned {
    if ($null -eq $script:ModuleSigned) {
        $script:ModuleSigned = $false
        try { $script:ModuleSigned = (Get-AuthenticodeSignature -LiteralPath (Join-Path $script:ModuleRoot 'PoshUI.Canvas.psm1') -ErrorAction Stop).Status -eq 'Valid' } catch { }
    }
    $script:ModuleSigned
}

function script:Assert-PoshUIEngineSigned([string]$Exe, [switch]$Sealed) {
    $moduleSigned = if ($Sealed -or $env:POSHUI_SIGNATURE_MODE) { $false } else { Test-PoshUIModuleSigned }
    if (-not (Test-PoshUIEngineSignatureRequired ([bool]$Sealed) ([string]$env:POSHUI_SIGNATURE_MODE) $moduleSigned)) { return }
    $sig = Get-AuthenticodeSignature -LiteralPath $Exe -ErrorAction SilentlyContinue
    if ($sig -and $sig.Status -eq 'Valid') { return }
    $status = if ($sig) { [string]$sig.Status } else { 'unreadable' }
    $why = if ($Sealed) { 'A sealed project starts only on the signed engine.' }
           elseif ($env:POSHUI_SIGNATURE_MODE) { 'POSHUI_SIGNATURE_MODE=Enforce is set.' }
           else { 'This is the signed release of PoshUI, which starts only its signed engine. Set POSHUI_SIGNATURE_MODE=Warn to start it anyway.' }
    throw "PoshUI: the engine at '$Exe' is not signed or its signature is invalid ($status), so it was not started. $why"
}

function script:Get-PoshUIEnginePath {
    $parentRoot    = Split-Path $script:ModuleRoot -Parent      # ...\PoshUI
    $workspaceRoot = Split-Path $parentRoot -Parent             # repo root
    $candidates = @(
        (Join-Path $parentRoot 'bin\PoshUI.exe'),
        (Join-Path $script:ModuleRoot 'bin\PoshUI.exe'),
        (Join-Path $workspaceRoot 'Launcher\bin\Release\PoshUI.exe'),
        (Join-Path $workspaceRoot 'Launcher\bin\Debug\PoshUI.exe')
    )
    $exe = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $exe) { throw "PoshUI.exe not found. Build the Launcher or place it in PoshUI\bin\. Searched:`n$($candidates -join "`n")" }
    $exe
}

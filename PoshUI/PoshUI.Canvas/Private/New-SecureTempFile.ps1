# The definition's temp file, written so that only the current user can read it (2.0). %TEMP%\PoshUI gets
# inheritance switched off with the current user as its only principal (once per session); each file is created
# with that same ACL before a byte lands in it; its name is unpredictable (16 random bytes); the text is UTF-8
# without a BOM. The names keep their prefix ('canvas_', 'validate_') so the launch-time sweep still finds old
# ones. An ACL that cannot be applied - an unusual file system, a locked-down account - is warned about once and
# the file is written anyway: the launch must never fail on it.
function script:New-SecureTempFile {
    param(
        [Parameter(Mandatory)][string]$Prefix,
        [Parameter(Mandatory)][AllowEmptyString()][string]$Content,
        [string]$Extension = '.json'
    )
    $dir = Join-Path ([IO.Path]::GetTempPath()) 'PoshUI'
    $sid = [Security.Principal.WindowsIdentity]::GetCurrent().User
    if (-not (Test-Path -LiteralPath $dir)) { [void][IO.Directory]::CreateDirectory($dir) }

    if (-not $script:SecureTempDirDone) {
        try {
            # A fresh descriptor carrying the DACL only (protected, one rule) - never the one Get-Acl returns, whose
            # owner and audit sections make Set-Acl ask for a privilege a normal user does not hold. Writing it
            # replaces the folder's DACL whole.
            $dsec = New-Object Security.AccessControl.DirectorySecurity
            $dsec.SetAccessRuleProtection($true, $false)                      # no inherited rules
            $dsec.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule(
                $sid, 'FullControl', 'ContainerInherit, ObjectInherit', 'None', 'Allow')))
            if ($PSVersionTable.PSEdition -eq 'Core') { [IO.FileSystemAclExtensions]::SetAccessControl((New-Object IO.DirectoryInfo $dir), $dsec) }
            else { [IO.Directory]::SetAccessControl($dir, $dsec) }
            $script:SecureTempDirDone = $true
        }
        catch { _WarnSecureTempOnce "folder '$dir'" $_ }
    }

    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    $b = New-Object byte[] 16
    try { $rng.GetBytes($b) } finally { $rng.Dispose() }
    $path = Join-Path $dir ('{0}_{1}{2}' -f $Prefix, (($b | ForEach-Object { $_.ToString('x2') }) -join ''), $Extension)

    $fsec = New-Object Security.AccessControl.FileSecurity
    $fsec.SetAccessRuleProtection($true, $false)
    $fsec.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule($sid, 'FullControl', 'Allow')))
    $bytes = (New-Object Text.UTF8Encoding $false).GetBytes($Content)
    $fs = $null
    try {
        # Created WITH the ACL (a security descriptor at creation), so no other reader ever gets a window; a write
        # handle alone could not set it afterwards. The two hosts spell that constructor differently.
        try {
            $fs = if ($PSVersionTable.PSEdition -eq 'Core') {
                [IO.FileSystemAclExtensions]::Create((New-Object IO.FileInfo $path), [IO.FileMode]::CreateNew,
                    [Security.AccessControl.FileSystemRights]::Write, [IO.FileShare]::None, 4096, [IO.FileOptions]::None, $fsec)
            }
            else {
                New-Object IO.FileStream($path, [IO.FileMode]::CreateNew, [Security.AccessControl.FileSystemRights]::Write,
                    [IO.FileShare]::None, 4096, [IO.FileOptions]::None, $fsec)
            }
        }
        catch {
            _WarnSecureTempOnce "file '$path'" $_
            $fs = New-Object IO.FileStream($path, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
        }
        $fs.Write($bytes, 0, $bytes.Length)
    }
    finally { if ($fs) { $fs.Dispose() } }
    $path
}

function script:_WarnSecureTempOnce([string]$what, $err) {
    if ($script:SecureTempWarned) { return }
    $script:SecureTempWarned = $true
    Write-Warning "PoshUI: could not restrict the $what to the current user ($($err.Exception.Message)); the definition is written with the default permissions."
}

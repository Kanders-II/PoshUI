# Security

PoshUI is designed with security as a core principle. This page outlines the security features and best practices when using PoshUI in your environment.

## Code Signing

All PoshUI executables are digitally signed with an Extended Validation (EV) certificate to ensure authenticity and integrity.

### Verification

You can verify the digital signature of PoshUI executables:

```powershell
# Verify the signature
Get-AuthenticodeSignature -FilePath ".\PoshUI.exe"

# Check signature status
$sig = Get-AuthenticodeSignature -FilePath ".\PoshUI.exe"
if ($sig.Status -eq 'Valid') {
    Write-Host "Signature is valid" -ForegroundColor Green
    Write-Host "Signer: $($sig.SignerCertificate.Subject)"
}
```

### Why Code Signing Matters

- **Authenticity**: Confirms the executable comes from Kanders-II
- **Integrity**: Ensures the file hasn't been tampered with since signing
- **Trust**: Windows SmartScreen and antivirus software recognize signed executables
- **Compliance**: Meets enterprise security policies requiring signed code

## The engine's signature

- **At import** the module checks the engine it would launch and warns once when it is not the signed build
  (`POSHUI_SKIP_SIGCHECK=1` silences it for a build you made yourself).
- **At startup** the engine checks its own Authenticode signature. `POSHUI_SIGNATURE_MODE` decides what happens:
  `Disabled` (the default in debug builds) skips it, `Warn` (the default in release builds) logs it, and
  `Enforce` refuses to start unsigned. At strict trust an unsigned engine is also written to the audit log.
- **Apps** made with `New-PoshUIApp` are byte-for-byte copies of the signed engine, so they carry its signature.

## Execution Model

### Where code runs

- **The trust boundary is whoever runs the script.** `-Action`, `-OnChange`, `-Refresh` and async blocks run
  in-process with the script's own rights; so does `Add-UICanvasXaml` markup, which WPF can use to create objects.
  Never build an action or island markup from text a user or a file supplied.
- **The gate**: actions share one runspace, one at a time. Variables persist from one action to the next.
- **The async lane**: each `-Async` action or `Start-UICanvasAsync` job gets a fresh runspace. It sees none of the
  gate's variables; results come back only through the runtime cmdlets.
- **User context**: everything runs with the permissions of the user who started the app. PoshUI never elevates
  on its own; an app asks for administrator rights (UAC) only when its `.app.json` sets `RequireAdmin`.

### What the engine accepts

- **A definition, not a script**: the engine takes a `.json` definition only (local path, no UNC share, under
  10 MB). It reads it with its own bounded parser (nesting 64), and bad input fails with a typed error that names
  its position; nothing in it runs until the user triggers an action.
- **Generated code is escaped**: every value the module bakes into an action (a `-NavigateTo` title, a wizard
  `-Next`, a picker caption) arrives as one string constant. A composite cmdlet's `-Name` may not contain a quote
  or a line break.

### Strict trust (opt-in)

`POSHUI_TRUST=strict` in the environment, or `"Trust": "Strict"` in an app's `.app.json` (either is enough; the
environment can tighten, never loosen):

- island markup that can reach code (`x:Code`, `ObjectDataProvider`, `clr-namespace:`, `x:FactoryMethod`,
  `x:Static`) is refused with a chip and written to the audit log; at default trust it is built with a warning
  in the engine log;
- island and markdown `-Path` reads must stay inside the app's folder (app mode);
- the reflection fallback of `Set-UICanvasProperty` (setting any public property by name) is off;
- an unsigned engine is audited.

Strict also refuses a legitimate `xmlns:sys="clr-namespace:System..."` island, which is why it is opt-in.

## Data Handling

### Secrets

- Password fields travel DPAPI-protected (current user) in the result and arrive as `SecureString`. A corrupt
  token yields an empty `SecureString`, never the token text.
- The definition never carries a password value, logs record control names and never values, and the test probe
  masks password fields.

### Files on disk

- The definition the module writes to `%TEMP%\PoshUI` has a random name and an ACL naming the current user
  alone; the folder has inheritance off. The engine writes the result file, the test probe and a workflow's
  resume state the same way.
- An app made with `New-PoshUIApp` hands the definition over in-process: no definition or result file is
  written at all.
- The definition and result files are removed when the window closes; files older than a day left by a crashed
  run are swept at the next launch.

### Telemetry

- **No telemetry**: PoshUI does not collect or transmit usage data.

## Network Security

### No External Dependencies

- **Offline Operation**: PoshUI works completely offline with no internet requirement
- **No Phone Home**: No telemetry, analytics, or update checks
- **No External Libraries**: Zero third-party dependencies that could introduce supply chain risks
- **Air-Gapped Compatible**: Fully functional in isolated networks

### Script Network Access

Scripts executed by PoshUI have the same network access as the user:

- PoshUI does not restrict or enable network access
- Scripts inherit the user's network permissions and proxy settings
- Firewall rules and network policies apply normally

## Execution Policy

PoshUI respects PowerShell's execution policy:

```powershell
# Check current execution policy
Get-ExecutionPolicy

# PoshUI requires one of these policies:
# - RemoteSigned (recommended)
# - Unrestricted
# - Bypass
```

### Recommended Policy

```powershell
# Set execution policy for current user (no admin required)
Set-ExecutionPolicy -ExecutionPolicy RemoteSigned -Scope CurrentUser
```

## Best Practices

### For Script Authors

1. **Validate Input**: Gate pages with `Add-UICanvasWizardNav -Require -Validate`, and check again in the action that uses the value
2. **Least Privilege**: Don't require admin rights unless absolutely necessary
3. **Error Handling**: Use try/catch blocks to handle errors gracefully
4. **Logging**: Log actions for audit trails when appropriate
5. **Sensitive Data**: Avoid hardcoding credentials or secrets in scripts

### For IT Administrators

1. **Code Review**: Review an app's scripts (and any XAML islands it loads) before you deploy it
2. **Access Control**: Use NTFS permissions to control who can run PoshUI scripts
3. **Audit Logging**: Enable PowerShell script block logging for audit trails
4. **Network Isolation**: Deploy PoshUI tools on appropriate network segments
5. **Regular Updates**: Keep PoshUI updated to receive security improvements
6. **Strict Trust**: Set `"Trust": "Strict"` for an app that renders markup or files it does not author

### For End Users

1. **Verify Signature**: Check that PoshUI.exe is properly signed before running
2. **Trusted Sources**: Only run PoshUI scripts from trusted IT sources
3. **Review Output**: Monitor script output for unexpected behavior
4. **Report Issues**: Report suspicious behavior to your IT security team

## Security Considerations

### What PoshUI Does NOT Do

- ❌ Does not bypass Windows security features
- ❌ Does not elevate privileges automatically
- ❌ Does not disable antivirus or security software
- ❌ Does not access the internet or send data externally
- ❌ Does not store credentials or sensitive data
- ❌ Does not modify system files or registry without explicit script commands

### What PoshUI DOES Do

- ✅ Executes PowerShell scripts with user's current permissions
- ✅ Validates the definition before rendering it, and escapes every value it bakes into code
- ✅ Runs background jobs in their own runspaces, apart from the actions' shared one
- ✅ Provides a signed, trusted executable
- ✅ Respects Windows security policies and execution policies
- ✅ Operates transparently with no hidden functionality

## Reporting Security Issues

If you discover a security vulnerability in PoshUI, please report it responsibly:

1. **Do not** create a public GitHub issue
2. Email security details to: [security contact - to be added]
3. Include steps to reproduce the issue
4. Allow time for a fix before public disclosure

We take security seriously and will respond promptly to legitimate security concerns.

## Compliance

PoshUI is designed to support enterprise security requirements:

- **Code Signing**: All executables are EV signed
- **Audit Trail**: Compatible with PowerShell script block logging
- **No Data Leakage**: No external communication or data storage
- **Transparent Operation**: Open source code available for review
- **Standard Permissions**: Works with standard user permissions (scripts may require elevation)

---

Next: [Validation](./validation.md)

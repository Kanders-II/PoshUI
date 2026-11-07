# Troubleshooting Guide

Common issues and solutions for PoshUI development.

## Module Import Issues

### Symptom
`Import-Module` fails or cmdlets are not available.

### Diagnostic Steps

1. **Check module path:**
   ```powershell
   $modulePath = 'C:\Tools\PoshUI\PoshUI.Canvas\PoshUI.Canvas.psd1'  # wherever you extracted PoshUI
   Test-Path $modulePath  # Should return True
   ```

2. **Test module manifest:**
   ```powershell
   Test-ModuleManifest -Path $modulePath
   ```

3. **Check for errors:**
   ```powershell
   Import-Module $modulePath -Force -Verbose
   ```

### Common Causes

**Wrong Path:**
```powershell
# ❌ Wrong - relative path from wrong location
Import-Module '.\PoshUI.Canvas\PoshUI.Canvas.psd1'

# ✅ Correct - use Join-Path with $PSScriptRoot
$modulePath = Join-Path $PSScriptRoot 'PoshUI\PoshUI.Canvas\PoshUI.Canvas.psd1'
Import-Module $modulePath -Force
```

**Files Blocked:**
```powershell
# After downloading, unblock all files
Get-ChildItem -Path 'C:\Tools\PoshUI' -Recurse | Unblock-File   # your extracted PoshUI folder
```

**Wrong PowerShell Version:**
```powershell
# Check PowerShell version
$PSVersionTable.PSVersion

# PoshUI targets Windows PowerShell 5.1 (PowerShell 7 works for authoring)
```

**Module Copied Without the Engine:**
The module looks for `bin\PoshUI.exe` beside its own folder. Keep `bin\` and `PoshUI.Canvas\` together, as
they come in the release zip.

---

## Warnings at Import

### "PoshUI.Canvas needs engine >= 2.0.0 but found ..."
**Cause:** The `bin\PoshUI.exe` beside the module is from an older release.
**Solution:** Use the engine that shipped with the module, or rebuild it from source
(`dotnet build Launcher\Launcher.csproj -c Release`).

### "the engine ... is not signed or its signature is invalid"
**Cause:** The engine is not the signed release build - usually one you built yourself.
**Solution:** Use the signed engine from the release zip. For a development build, set
`POSHUI_SKIP_SIGCHECK=1` in the environment to silence the warning.

---

## Theme Not Applying

### Symptom
The app opens in the wrong mode (Light/Dark), or accent buttons look pale.

### Solutions

**Pick the mode on the canvas:**
```powershell
New-PoshUICanvas -Title 'App' -Theme 'Auto'    # follows Windows
New-PoshUICanvas -Title 'App' -Theme 'Dark'    # always dark
New-PoshUICanvas -Title 'App' -Theme 'Light'   # always light
```

**Call `Set-UITheme` right after `New-PoshUICanvas`:**
```powershell
New-PoshUICanvas -Title 'App' -Theme Dark
Set-UITheme -Preset Slate -Accent Sky
```
Without it the base palette has no proper accent, and `-Style Accent` buttons render pale grey.

**Check the Windows setting** when `-Theme Auto` picks the wrong mode: Settings → Personalization → Colors →
Choose your mode.

---

## The Window Freezes During an Action

### Symptom
Clicking a button makes the whole window stop responding until the work finishes.

### Cause
An `-Action` runs in the app's own PowerShell session, one at a time. A slow one blocks every other click and
every `-Refresh` tick until it returns.

### Solution

Add `-Async` to the control. The action runs as a background job named after the control, the control is
disabled until it ends, and the window stays live:

```powershell
Add-UICanvasButton 'Scan' -Style Accent -Async -Action {
    $n = (Get-ChildItem C:\Windows -Recurse -ErrorAction SilentlyContinue | Measure-Object).Count
    Set-UICanvasValue -Name status -Value "$n files"
}
```

For a job with streaming output use `Add-UICanvasScriptCard`; for a multi-step run with progress use
`Add-UICanvasWorkflow -Engine`.

---

## An Async Action Does Nothing, or Shows "is still running"

### "'X' is still running"
**Cause:** One job per name. The control was clicked again while its job was still running.
**Solution:** Wait for it, or offer a stop: `Stop-UICanvasAsync -Name X` asks the job to end, and
`Get-UICanvasAsync` shows what is running (Name, Label, Started, Seconds, Stopping).

### The block runs but the UI never changes
**Cause:** The block travels as text to a fresh runspace. It cannot see variables from the script around it, it
cannot close over anything, and `$using:` does not work. Its output is not shown anywhere.
**Solution:** Read what you need inside the block (`Get-UICanvasValue`, `Get-UICanvasState`) and write results
back with `Set-UICanvasValue`, `Set-UICanvasState` or `Set-UICanvasProperty`:

```powershell
# ❌ Wrong - $server is defined outside the block and is empty inside it
$server = 'SRV-01'
Add-UICanvasButton 'Ping' -Async -Action { Test-Connection $server -Count 1 }

# ✅ Correct - read the value from a control inside the block, write the result back
Add-UICanvasButton 'Ping' -Async -Action {
    $server = Get-UICanvasValue -Name server
    $ok = Test-Connection $server -Count 1 -Quiet
    Set-UICanvasValue -Name status -Value ("{0}: {1}" -f $server, $ok)
}
```

### The job failed silently
Every error in an async job is logged under the job's name and the first one is shown as a toast. Look for
the job's name in `PoshUI.log` (see [Where are the logs?](#where-are-the-logs)).

---

## Data Grid or Tree Shows Nothing

### Symptom
`Add-UICanvasDataGrid` opens empty, or shows one column of type names.

### Common Causes

**Columns don't match the rows:**
```powershell
# ❌ Wrong - no such property on a process object
Add-UICanvasDataGrid -Name procs -Columns Name, Memory -Items (Get-Process)

# ✅ Correct - name properties the rows have; each row is projected to these columns
Add-UICanvasDataGrid -Name procs -Columns Name, Id, WorkingSet -Items (Get-Process)
```
Without `-Columns`, the first row's properties become the columns.

**Empty input:**
```powershell
# ✅ Guard the query so the grid always gets rows
$rows = @(Get-Service | Where-Object Status -eq 'Running' | Select-Object Name, DisplayName)
if (-not $rows) { $rows = @([pscustomobject]@{ Name = '(none)'; DisplayName = '' }) }
Add-UICanvasDataGrid -Name svc -Items $rows
```

**A value nested too deep:** a `-Properties` value may nest up to 16 levels. Deeper than that (an object graph
with cycles, a whole process table) is left out with a warning naming the control and the key.

---

## Chart Data Not Displaying

### Symptom
The chart card shows but no data appears.

### Common Causes

**Labels and values don't line up:**
```powershell
# ✅ One label per value
Add-UICanvasChartCard 'Disk usage' -Type Donut -Labels @('Used','Free','Cache') -Values @(220,140,60)
```

**Wrong dataset shape** for a multi-series chart. Each dataset is a hashtable with `Name`, `Color` and
`Values`; labels are shared:
```powershell
Add-UICanvasChartCard 'Requests vs errors' -Type Bar -Labels @('00','04','08','12') -Datasets @(
    @{ Name = 'Requests'; Color = '#38BDF8'; Values = @(38, 22, 64, 91) }
    @{ Name = 'Errors';   Color = '#F87171'; Values = @(2, 1, 5, 7) }
)
```

See [Charts](./agent/04-charts.md) for every type and the reactive `-Bind` form.

---

## Performance Issues

### Symptom
The app is slow to open, or a refreshed value lags.

### Diagnostic Steps

1. **Time the work:**
   ```powershell
   Measure-Command { Get-Process | Sort-Object CPU -Descending | Select-Object -First 100 }
   ```

2. **Count what you hand to the UI:**
   ```powershell
   $data = Get-Process
   Write-Host "Returning $($data.Count) items"
   ```

### Solutions

**Limit data size:**
```powershell
# ❌ Slow - every process with every property
Add-UICanvasDataGrid -Name procs -Items (Get-Process)

# ✅ Fast - the rows and columns the page needs
Add-UICanvasDataGrid -Name procs -Columns Name, CPU, WorkingSet `
    -Items (Get-Process | Sort-Object CPU -Descending | Select-Object -First 20)
```

**Query once, reuse:**
```powershell
$os  = Get-CimInstance Win32_OperatingSystem
$cpu = Get-CimInstance Win32_Processor
Add-UICanvasMetricCard 'CPU'    -Value $cpu.LoadPercentage -Unit '%'
Add-UICanvasMetricCard 'Memory' -Value ([math]::Round($os.FreePhysicalMemory / 1MB, 1)) -Unit 'GB free'
```

**Keep `-Refresh` intervals sensible.** Every tick runs in the app's own session; polling a WMI query every
second costs more than it shows. Five to ten seconds is enough for most values.

**Move long work off the UI session** with `-Async`, `Add-UICanvasScriptCard` or a workflow.

---

## Canvas Apps

### Script breaks or shows garbled text
**Cause:** The script has a non-ASCII character (an em dash, a bullet, an emoji, an accented letter) and was saved as UTF-8 *without* a BOM. Windows PowerShell 5.1 reads that as ANSI and the script falls apart, often with confusing parse errors.
**Solution:** Save the `.ps1` as **UTF-8 with BOM**. In VS Code, click the encoding in the status bar and pick "Save with Encoding" → "UTF-8 with BOM".

### Accent buttons are pale grey with white text
**Cause:** `-Style Accent` takes its colour from the theme, and without a `Set-UITheme` call the base palette has no proper accent.
**Solution:** Call `Set-UITheme` right after `New-PoshUICanvas`:
```powershell
New-PoshUICanvas -Title 'My App' -Theme Dark
Set-UITheme -Preset Slate -Accent Sky
```

### A XAML island is replaced by a chip, or logs a warning
**Cause:** The markup contains something that can reach code (`x:Code`, `ObjectDataProvider`, `clr-namespace:`,
`x:FactoryMethod`, `x:Static`). At default trust the island is built and the log carries a warning; under
strict trust (`POSHUI_TRUST=strict`, or `"Trust": "Strict"` in the app's `.app.json`) it is refused with a
chip and an audit entry.
**Solution:** Keep islands to plain markup. Under strict trust, island and markdown `-Path` reads must also stay
inside the app folder, and the reflection fallback of `Set-UICanvasProperty` is off.

### The engine refuses to start
**Cause:** `POSHUI_SIGNATURE_MODE=Enforce` is set and the engine is unsigned or its signature is invalid.
**Solution:** Use the signed release engine, or unset the variable for a development build.

### A definition saved by 1.5.3 won't open
It should: the engine ignores keys it doesn't know, so an older definition still loads. If the file itself is
bad, the engine's reader says so with the position of the problem; nesting deeper than 64 levels or a file
over 10 MB is refused.

### Where are the logs?
- **A script run with `Show-PoshUICanvas`:** `PoshUI.log` and `CommandLog.txt` in the `logs` folder beside `PoshUI.exe` (normally `PoshUI\bin\logs\`).
- **An app exe made with `New-PoshUIApp`:** the folder named by `LogDirectory` in `<App>.app.json`, or `logs` beside the exe if it isn't set. If that folder can't be written (an install under Program Files, for example), the logs go to `%LOCALAPPDATA%\PoshUI\<App name>\logs` instead. Besides `PoshUI.log`, you'll find `<App name>.log` there, which holds your script's own output.

---

## Getting Help

### Enable Verbose Output
```powershell
# See detailed execution information
Add-UICanvasDataGrid -Name procs -Items (Get-Process) -Verbose
```

### Check Error Details
```powershell
# View last error with full details
$Error[0] | Format-List * -Force
```

### Check the Definition Without Opening a Window
```powershell
# Builds the definition, parses it back and returns where it was written
$check = Show-PoshUICanvas -Validate
$check.Pages; $check.Bytes; $check.JsonPath
```

### Test in Isolation
```powershell
# Create minimal test case
New-PoshUICanvas -Title 'Test' -Theme Dark
Set-UITheme -Preset Slate -Accent Sky | Out-Null
Add-UICanvasPage -Title 'Test' -Layout VStack
Add-UICanvasLabel 'It works'
Show-PoshUICanvas
```

---

## Common Error Messages

### "No canvas active. Call New-PoshUICanvas first."
**Cause:** A control was added before the canvas existed  
**Solution:** Call `New-PoshUICanvas -Title 'YourTitle'` first

### "'X' is still running"
**Cause:** The async job named X was started again before it ended  
**Solution:** Wait, or stop it with `Stop-UICanvasAsync -Name X`

### "The term 'X' is not recognized"
**Cause:** Cmdlet not available or typo  
**Solution:** Verify cmdlet name, check if module is loaded

---

## Still Having Issues?

1. **Check Examples:** Review working examples in `PoshUI\Examples\`
2. **Enable Verbose:** Use `-Verbose` on all cmdlets
3. **Test Components:** Test scriptblocks and data independently
4. **Simplify:** Create minimal reproduction case
5. **Check Logs:** Review `PoshUI.log` in the `logs` folder beside `PoshUI.exe` (normally `PoshUI\bin\logs\`). For an app exe, see [Where are the logs?](#where-are-the-logs)

For additional help, see:
- [Patterns, Gotchas & Recipes](./agent/07-patterns-gotchas-recipes.md)
- [Cmdlet Reference](./cmdlet-reference.md)
- [Runtime & Interactivity](./agent/03-runtime-and-interactivity.md)

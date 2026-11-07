# Best Practices

These practices help you build PoshUI apps that are professional, reliable and pleasant to use.

## General principles

### 1. One script, clear parts
Keep the page definitions (what the app shows) apart from the work (what it does). Put the work in functions or a
dot-sourced library, and keep actions short: they call into it. The Launchpad example shows the layout:
[Structuring an App](../agent/17-structuring-an-app.md).

### 2. Hashtable splatting
For cmdlets with many parameters, use splatting for cleaner, more readable code.

```powershell
$textBoxParams = @{
    Name        = 'ServerName'
    Placeholder = 'SRV-01'
    Tooltip     = 'The server to configure'
    Width       = 320
}
Add-UICanvasTextBox @textBoxParams
```

### 3. Name what you read
Give every control you read or change a `-Name`. Names are one registry for the whole app: the module warns when
a second control takes a name already in use.

---

## Keep the window responsive

### 1. Slow work goes on the async lane
The gate runs one action at a time. Anything over about 100 ms (a network call, a scan, an install) belongs on
the async lane: `-Async` on the control, or `Start-UICanvasAsync` from an action.

```powershell
Add-UICanvasButton 'Scan' -Name scan -Async -Action {
    $rows = Get-ChildItem C:\Logs -File | Select-Object Name, Length
    Set-UICanvasProperty -Name grid -Property ItemsSource -Value $rows
}
```

A job starts in a fresh runspace: read values inside it with `Get-UICanvasValue` / `Get-UICanvasState`, and send
results back with `Set-UICanvasState` / `Set-UICanvasValue` / `Set-UICanvasProperty`.

### 2. Refresh intervals
Keep `-Refresh` hooks to milliseconds of work and their interval no shorter than you need: 5-10 seconds is enough
for most KPIs. A page's timers pause while the page is off screen.

---

## Wizards

### 1. Handle cancellation
Check the result of `Show-PoshUICanvas` before you go on: it is `$null` when the window closed without a submit.

```powershell
$result = Show-PoshUICanvas
if ($null -eq $result) { return }
```

### 2. Group logically
Three pages of four fields beat one page of twelve. Gate each page with `Add-UICanvasWizardNav -Require`.

---

## Workflows

### 1. Small, atomic steps
Break a run into several `Add-UICanvasWorkflowStep`s rather than one giant one: progress is clearer and a
resumed run picks up closer to where it stopped.

### 2. Use the engine executor for long runs
`Add-UICanvasWorkflow -Engine` runs steps on their own runspace with per-step `-Retry`, `-TimeoutSeconds` and
`-SkipWhen`, and reboot-resume with `-StateFile`.

---

## Security

### 1. Passwords stay secret
Use `Add-UICanvasPassword` for sensitive input. The value travels DPAPI-protected and arrives as a `SecureString`.

### 2. Don't build code from input
Actions and XAML islands run with the script's full rights. Never build an action or island markup from text a
user or a file supplied. Use strict trust (`POSHUI_TRUST=strict`, or `"Trust": "Strict"` in an app's `.app.json`)
for an app that renders markup it does not author.

### 3. Ship the signed engine
Package apps with `New-PoshUIApp` from the signed release, so every app exe carries the same signature.

### 4. Least privilege
Run your apps with the minimum rights the work needs; set `RequireAdmin` only when it truly does.

Next: [Building from Source](../development/building-from-source.md)

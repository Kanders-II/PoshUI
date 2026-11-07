# Validation

Canvas validates input where you decide it should: on the page that collects it, before the user moves on.

## Required fields and custom checks

`Add-UICanvasWizardNav` renders Back and Next (or Finish) and **gates** Next: it checks that every `-Require`d
control is non-empty, runs an optional `-Validate` scriptblock, and advances only when both pass. Otherwise it
shows the message inline under the page.

```powershell
Add-UICanvasPage -Title 'Account' -Layout VStack
Add-UICanvasTextBox -Name ComputerName -Placeholder 'Computer name'
Add-UICanvasPassword -Name AdminPass -Placeholder 'Administrator password'
Add-UICanvasWizardNav -Next 'Drivers' -Require 'ComputerName', 'AdminPass' -Validate {
    # Output a non-empty string to block, with that message.
    if ((Get-UICanvasValue -Name ComputerName) -notmatch '^[A-Z]{3}-[0-9]{3}$') { 'Format must be AAA-000 (e.g. SRV-101).' }
}
```

`-NoBack` locks navigation once Next succeeds, so a committed page cannot be returned to.

## Ranges and choices

- `Add-UICanvasNumber -Minimum -Maximum` keeps a number inside its bounds.
- `Add-UICanvasDropdown` and `Add-UICanvasListBox` restrict the user to their `-Choices` (or the options an
  `-OptionsScript` computes from other fields).

## Live feedback

Validate as the user types with `-OnChange`: read the value, then show a message or change a colour.

```powershell
Add-UICanvasTextBox -Name Email -OnChange {
    $ok = (Get-UICanvasValue -Name Email) -match '^[^@\s]+@[^@\s]+$'
    Set-UICanvasProperty -Name emailHint -Property Visible -Value (-not $ok)
}
Add-UICanvasLabel 'Enter an address like user@example.com' -Name emailHint -Foreground '#F87171' -Visible $false
```

## Check again where it matters

UI validation catches typing mistakes. Check what your automation depends on in the action that uses it, and
report a failure with a toast (since 2.0 an action's first error is toasted for you as well):

```powershell
Add-UICanvasButton 'Deploy' -Async -Action {
    $server = Get-UICanvasValue -Name ServerName
    if (-not (Test-Connection $server -Count 1 -Quiet)) {
        Show-UICanvasToast -Message "Server $server is not reachable." -Severity error
        return
    }
    # ...
}
```

Next: [Branding (Configuration)](../configuration/branding.md)

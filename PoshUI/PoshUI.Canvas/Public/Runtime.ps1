# Authoring-time stubs for the in-app runtime cmdlets. When a canvas Action/OnChange runs inside
# the live app, the engine injects real implementations (bound to the UI bridge) that shadow these.
# Called at authoring time (outside the app) they simply warn.

function Set-UICanvasValue {
    [CmdletBinding()] param([Parameter(Mandatory, Position = 0)][string]$Name, [Parameter(Position = 1)]$Value, [switch]$Quiet)
    if (-not $script:_AuthorEval) { Write-Warning "Set-UICanvasValue runs only inside a canvas action (in the running app)." }
}
function Set-UICanvasProperty {
    [CmdletBinding()] param([Parameter(Mandatory, Position = 0)][string]$Name, [Parameter(Mandatory, Position = 1)][string]$Property, [Parameter(Position = 2)]$Value, [switch]$Quiet)
    if (-not $script:_AuthorEval) { Write-Warning "Set-UICanvasProperty runs only inside a canvas action (in the running app)." }
}
function Get-UICanvasValue {
    [CmdletBinding()] param([Parameter(Mandatory, Position = 0)][string]$Name)
    if (-not $script:_AuthorEval) { Write-Warning "Get-UICanvasValue runs only inside a canvas action (in the running app)." }
}
function Show-UICanvasPage {
    [CmdletBinding()] param([Parameter(Mandatory, Position = 0)]$Page)
    if (-not $script:_AuthorEval) { Write-Warning "Show-UICanvasPage runs only inside a canvas action (in the running app)." }
}
function Submit-UICanvas {
    [CmdletBinding()] param()
    if (-not $script:_AuthorEval) { Write-Warning "Submit-UICanvas runs only inside a canvas action (in the running app)." }
}
function Lock-UICanvasNavigation {
    [CmdletBinding()] param()
    if (-not $script:_AuthorEval) { Write-Warning "Lock-UICanvasNavigation runs only inside a canvas action (in the running app)." }
}
function Unlock-UICanvasNavigation {
    [CmdletBinding()] param()
    if (-not $script:_AuthorEval) { Write-Warning "Unlock-UICanvasNavigation runs only inside a canvas action (in the running app)." }
}
function Select-UICanvasFolder {
    [CmdletBinding()] param([string]$Description)
    if (-not $script:_AuthorEval) { Write-Warning "Select-UICanvasFolder runs only inside a canvas action (in the running app)." }
}
function Select-UICanvasFile {
    [CmdletBinding()] param([string]$Title, [string]$Filter)
    if (-not $script:_AuthorEval) { Write-Warning "Select-UICanvasFile runs only inside a canvas action (in the running app)." }
}
function Set-UICanvasAnimate {
    [CmdletBinding()] param([Parameter(Mandatory, Position = 0)][string]$Name, [Parameter(Mandatory, Position = 1)][string]$Property, [Parameter(Position = 2)][double]$To, $From, [double]$Duration = 250, [string]$Easing = 'CubicOut')
    if (-not $script:_AuthorEval) { Write-Warning "Set-UICanvasAnimate runs only inside a canvas action (in the running app)." }
}
function Start-UICanvasAsync {
    <#
    .SYNOPSIS
    Runs a scriptblock as a background job: its own runspace and thread, so the UI and the gated actions stay
    responsive. Runtime only (inside an action, hook or job).
    .DESCRIPTION
    The contract (the same for a control's -Async):
      - The block travels as TEXT to a fresh runspace. It sees none of the action runspace's variables, no
        closures, no $using:. Bake values in with [scriptblock]::Create or read them with Get-UICanvasState /
        Get-UICanvasValue inside the job.
      - Results come back only through Set-UICanvasState, Set-UICanvasValue and Set-UICanvasProperty.
      - One job per -Name: a second start while it runs is refused with a toast. Unnamed jobs are unique.
      - Errors never vanish: every error record is logged, and the first one is toasted.
      - Stop-UICanvasAsync is cooperative (interrupts Start-Sleep and cmdlets, not a process the job started);
        closing the window stops every job the same way, without waiting.
    .PARAMETER Name
    The job's name, for Stop-UICanvasAsync and Get-UICanvasAsync, and for the one-at-a-time rule.
    .PARAMETER Label
    What the toasts call the job (default: its name).
    .PARAMETER PassThru
    Return the job's name (null when the start was refused).
    #>
    [CmdletBinding()] param([Parameter(Mandatory, Position = 0)][scriptblock]$Script, [string]$Name, [string]$Label, [switch]$PassThru)
    if (-not $script:_AuthorEval) { Write-Warning "Start-UICanvasAsync runs only inside a canvas action (in the running app)." }
}
function Stop-UICanvasAsync {
    <#
    .SYNOPSIS
    Asks a background job (Start-UICanvasAsync -Name, or a control's -Async job, named after the control) to stop.
    Cooperative: returns at once; the job ends at its next interruptible point. Runtime only.
    #>
    [CmdletBinding()] param([Parameter(Mandatory, Position = 0)][string]$Name)
    if (-not $script:_AuthorEval) { Write-Warning "Stop-UICanvasAsync runs only inside a canvas action (in the running app)." }
}
function Get-UICanvasAsync {
    <#
    .SYNOPSIS
    The running background jobs, oldest first: Name, Label, Started (UTC), Seconds, Stopping. Runtime only.
    #>
    [CmdletBinding()] param()
    if (-not $script:_AuthorEval) { Write-Warning "Get-UICanvasAsync runs only inside a canvas action (in the running app)." }
}
function Show-UICanvasToast {
    [CmdletBinding()] param([Parameter(Mandatory, Position = 0)][string]$Message, [string]$Severity = 'info', [int]$Duration = 3000)
    if (-not $script:_AuthorEval) { Write-Warning "Show-UICanvasToast runs only inside a canvas action (in the running app)." }
}
function Show-UICanvasDialog {
    [CmdletBinding()] param([Parameter(Mandatory, Position = 0)][string]$Message, [string]$Title = 'Confirm', [switch]$Prompt, [string]$DefaultValue, [string]$OkLabel = 'OK', [string]$CancelLabel = 'Cancel')
    if (-not $script:_AuthorEval) { Write-Warning "Show-UICanvasDialog runs only inside a canvas action (in the running app)." }
}
function Show-UICanvasFlyout {
    [CmdletBinding()] param([string]$Target, [string[]]$Items, [string]$Title, [string]$Message, [ValidateSet('Bottom', 'Top', 'Left', 'Right', 'Mouse')][string]$Placement = 'Bottom')
    if (-not $script:_AuthorEval) { Write-Warning "Show-UICanvasFlyout runs only inside a canvas action (in the running app)." }
}
function Show-UICanvasWindow {
    [CmdletBinding()] param([Parameter(Mandatory, Position = 0)][string]$Name)
    if (-not $script:_AuthorEval) { Write-Warning "Show-UICanvasWindow runs only inside a canvas action (in the running app)." }
}
function Close-UICanvasWindow {
    [CmdletBinding()] param()
    if (-not $script:_AuthorEval) { Write-Warning "Close-UICanvasWindow runs only inside a canvas action (in the running app)." }
}
function Set-UICanvasState {
    [CmdletBinding()] param([Parameter(Mandatory, Position = 0)][string]$Name, [Parameter(Position = 1)]$Value)
    if (-not $script:_AuthorEval) { Write-Warning "Set-UICanvasState runs only inside a canvas action (in the running app)." }
}
function Get-UICanvasState {
    [CmdletBinding()] param([Parameter(Position = 0)][string]$Name)
    if (-not $script:_AuthorEval) { Write-Warning "Get-UICanvasState runs only inside a canvas action (in the running app)." }
}
function Set-UICanvasTheme {
    [CmdletBinding()] param([Parameter(Mandatory, Position = 0)][ValidateSet('Light', 'Dark', 'Toggle')][string]$Mode)
    if (-not $script:_AuthorEval) { Write-Warning "Set-UICanvasTheme runs only inside a canvas action (in the running app). To choose the starting theme, use New-PoshUICanvas -Theme." }
}
function Get-UICanvasTheme {
    [CmdletBinding()] param()
    if (-not $script:_AuthorEval) { Write-Warning "Get-UICanvasTheme runs only inside a canvas action (in the running app)." }
}

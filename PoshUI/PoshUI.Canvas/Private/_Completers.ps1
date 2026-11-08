# Tab completion for the runtime cmdlets (2.0), in any host that asks PowerShell for completions: the console, VS Code's
# PowerShell extension, the ISE. The values come from the script being edited - the whole file when the editor passes
# it (VS Code does), the current line in a console - so `Set-UICanvasProperty <Tab>` offers the controls this script
# names, `Set-UICanvasState <Tab>` its state keys, `Show-UICanvasPage <Tab>` its pages. Fixed lists (the properties the
# engine sets by name, toast severities, easings) come from the engine's own switch statements.
#
# A completer only reads the syntax tree: nothing in the script runs. Names built at run time ("${w}_grid") cannot be
# known here and are left out.

# The properties CanvasBridge.SetProperty handles by name; anything else goes through the reflection fallback.
$script:_RuntimeProperties = @('Visible', 'Enabled', 'Value', 'Text', 'Label', 'Content', 'AppendLine', 'Clear', 'X', 'Y',
    'Width', 'Height', 'Opacity', 'Background', 'Foreground', 'Color', 'Source', 'Image', 'ImageSource', 'BackgroundImage', 'Spin')
# CanvasBridge.ResolveAnimatable.
$script:_AnimatableProperties = @('Opacity', 'Width', 'Height', 'X', 'Y', 'Left', 'Top')
# CanvasBridge.Ease: a curve and a mode.
$script:_Easings = foreach ($c in 'Cubic', 'Quad', 'Sine', 'Back', 'Bounce', 'Elastic') { foreach ($m in 'Out', 'In', 'InOut') { $c + $m } }
$script:_Severities = @('info', 'success', 'warning', 'error')

function script:_CompletionRoot($commandAst) {
    $root = $commandAst
    while ($root.Parent) { $root = $root.Parent }
    $root
}

# Constant string values of one parameter, over every call of the given commands in the tree. PowerShell's own static
# binder decides which argument a parameter got, positional ones included.
function script:_ConstantArguments($root, [string[]]$commands, [string]$parameter) {
    $found = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    $calls = $root.FindAll({ param($n) $n -is [System.Management.Automation.Language.CommandAst] }, $true)
    foreach ($call in $calls) {
        $name = $call.GetCommandName()
        if (-not $name -or $commands -notcontains $name) { continue }
        try { $bound = [System.Management.Automation.Language.StaticParameterBinder]::BindCommand($call, $true).BoundParameters } catch { continue }
        if (-not $bound.ContainsKey($parameter)) { continue }
        $v = $bound[$parameter].Value
        if ($v -is [System.Management.Automation.Language.StringConstantExpressionAst]) { [void]$found.Add($v.Value) }
        elseif ($v -is [System.Management.Automation.Language.HashtableAst]) {
            # a map such as Add-UICanvasXaml -Bind @{ part = 'key' }: its string values
            foreach ($kv in $v.KeyValuePairs) {
                $e = $kv.Item2
                if ($e -is [System.Management.Automation.Language.PipelineAst] -and $e.PipelineElements.Count -eq 1) { $e = $e.PipelineElements[0].Expression }
                if ($e -is [System.Management.Automation.Language.StringConstantExpressionAst]) { [void]$found.Add($e.Value) }
            }
        }
    }
    $found
}

# The keys of every New-UICanvasState @{ ... } literal.
function script:_StateInitKeys($root) {
    $keys = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    $calls = $root.FindAll({ param($n) $n -is [System.Management.Automation.Language.CommandAst] -and $n.GetCommandName() -eq 'New-UICanvasState' }, $true)
    foreach ($call in $calls) {
        foreach ($h in $call.FindAll({ param($n) $n -is [System.Management.Automation.Language.HashtableAst] }, $false)) {
            if ($h.Parent -ne $call -and $h.Parent.Parent -ne $call) { continue }   # the state table itself, not a nested value
            foreach ($kv in $h.KeyValuePairs) { if ($kv.Item1 -is [System.Management.Automation.Language.StringConstantExpressionAst]) { [void]$keys.Add($kv.Item1.Value) } }
        }
    }
    $keys
}

function script:_CompletionResults([string]$wordToComplete, $values, [string]$tooltip) {
    $prefix = $wordToComplete.Trim("'", '"')
    foreach ($v in @($values | Sort-Object -Unique)) {
        if (-not $v -or -not $v.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { continue }
        $text = if ($v -match '^[\w.-]+$') { $v } else { "'" + ($v -replace "'", "''") + "'" }
        [System.Management.Automation.CompletionResult]::new($text, $v, 'ParameterValue', $tooltip)
    }
}

function script:_AuthoringCommands {
    @(Get-Command -Module PoshUI.Canvas -Name 'Add-UICanvas*', 'New-UICanvasWindow' -ErrorAction SilentlyContinue | ForEach-Object Name)
}

function script:_ControlNames($root) {
    _ConstantArguments $root (_AuthoringCommands) 'Name'
}

$script:_CompleteControl = {
    param($commandName, $parameterName, $wordToComplete, $commandAst, $fakeBoundParameters)
    _CompletionResults $wordToComplete (_ControlNames (_CompletionRoot $commandAst)) 'A control this script names'
}
$script:_CompleteWindow = {
    param($commandName, $parameterName, $wordToComplete, $commandAst, $fakeBoundParameters)
    _CompletionResults $wordToComplete (_ConstantArguments (_CompletionRoot $commandAst) @('New-UICanvasWindow') 'Name') 'A window this script declares'
}
$script:_CompletePage = {
    param($commandName, $parameterName, $wordToComplete, $commandAst, $fakeBoundParameters)
    _CompletionResults $wordToComplete (_ConstantArguments (_CompletionRoot $commandAst) @('Add-UICanvasPage') 'Title') 'A page of this script'
}
$script:_CompleteState = {
    param($commandName, $parameterName, $wordToComplete, $commandAst, $fakeBoundParameters)
    $root = _CompletionRoot $commandAst
    $keys = @(_StateInitKeys $root) +
        @(_ConstantArguments $root @('Set-UICanvasState', 'Get-UICanvasState') 'Name') +
        @(_ConstantArguments $root @('Watch-UICanvasState') 'Key') +
        @(_ConstantArguments $root @('Add-UICanvasDataGrid') 'BindItems') +
        @(_ConstantArguments $root (_AuthoringCommands) 'Bind')
    _CompletionResults $wordToComplete $keys 'A state key this script uses'
}
$script:_CompleteAsync = {
    param($commandName, $parameterName, $wordToComplete, $commandAst, $fakeBoundParameters)
    _CompletionResults $wordToComplete (_ConstantArguments (_CompletionRoot $commandAst) @('Start-UICanvasAsync') 'Name') 'A background job this script starts'
}
$script:_CompleteProperty = {
    param($commandName, $parameterName, $wordToComplete, $commandAst, $fakeBoundParameters)
    if ($commandName -eq 'Set-UICanvasAnimate') { _CompletionResults $wordToComplete $script:_AnimatableProperties 'Animatable property' }
    else { _CompletionResults $wordToComplete $script:_RuntimeProperties 'Set by name by the engine' }
}
$script:_CompleteSeverity = {
    param($commandName, $parameterName, $wordToComplete, $commandAst, $fakeBoundParameters)
    _CompletionResults $wordToComplete $script:_Severities 'Toast severity'
}
$script:_CompleteEasing = {
    param($commandName, $parameterName, $wordToComplete, $commandAst, $fakeBoundParameters)
    _CompletionResults $wordToComplete $script:_Easings 'Easing curve and mode'
}

Register-ArgumentCompleter -CommandName 'Set-UICanvasProperty', 'Set-UICanvasValue', 'Get-UICanvasValue', 'Set-UICanvasAnimate' -ParameterName 'Name' -ScriptBlock $script:_CompleteControl
Register-ArgumentCompleter -CommandName 'Show-UICanvasFlyout' -ParameterName 'Target' -ScriptBlock $script:_CompleteControl
Register-ArgumentCompleter -CommandName 'Show-UICanvasWindow' -ParameterName 'Name' -ScriptBlock $script:_CompleteWindow
Register-ArgumentCompleter -CommandName 'Show-UICanvasPage' -ParameterName 'Page' -ScriptBlock $script:_CompletePage
Register-ArgumentCompleter -CommandName 'Set-UICanvasState', 'Get-UICanvasState' -ParameterName 'Name' -ScriptBlock $script:_CompleteState
Register-ArgumentCompleter -CommandName 'Watch-UICanvasState' -ParameterName 'Key' -ScriptBlock $script:_CompleteState
Register-ArgumentCompleter -CommandName 'Stop-UICanvasAsync' -ParameterName 'Name' -ScriptBlock $script:_CompleteAsync
Register-ArgumentCompleter -CommandName 'Set-UICanvasProperty', 'Set-UICanvasAnimate' -ParameterName 'Property' -ScriptBlock $script:_CompleteProperty
Register-ArgumentCompleter -CommandName 'Show-UICanvasToast' -ParameterName 'Severity' -ScriptBlock $script:_CompleteSeverity
Register-ArgumentCompleter -CommandName 'Set-UICanvasAnimate' -ParameterName 'Easing' -ScriptBlock $script:_CompleteEasing

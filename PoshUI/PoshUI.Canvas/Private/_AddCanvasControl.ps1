# Shared internal helper: the one hot path every Add-UICanvas* cmdlet ends in. Builds the control
# hashtable from the cmdlet's bound parameters (-Bound, normally its $PSBoundParameters) plus the typed
# property bag the cmdlet assembled (-Props), serialises Action/OnChange scriptblocks to text, and adds the
# control to the active target - the current container's Children list (inside a -Children block) or the
# current canvas page's Controls list.
#
# Keys read from -Bound: Name, Label, Value, X, Y, Width, Height, ZIndex, Choices, Action, Async, OnChange, Tooltip,
# Visible, Enabled, Children, XamlActions, Properties, Refresh, Bind. Everything else (FontSize, Style...) is
# the cmdlet's business: it folds those into -Props before calling. Label/Value/Choices may be scriptblocks,
# evaluated here at authoring time; Value/Label + -Refresh also becomes a live ValueScript re-run in-app.
# Action/OnChange stay scriptblocks (run in-app via the injected runtime cmdlets).
#
# PERFORMANCE: on Windows PowerShell 5.1 every function invocation costs 0.1-0.2 ms (new scope + parameter
# binding) before the body runs, and a real app has thousands of controls. A control used to pass through
# four invocations (cmdlet -> _FwdCanvas -> _ResolveValue -> this helper with 18 typed parameters) plus a
# Where-Object pipeline and a recursive scriptblock per property; now it is the cmdlet plus this one call.
# Keep it that way: untyped parameters, no helper calls, pipelines or scriptblock invocations on the common
# path. The control hashtable is filled in the same key order as before so the JSON is unchanged.

function script:_AddCanvasControl {
    param([string]$Type, $Bound, $Props)

    $ctx = $Global:_PoshUICanvas
    if (-not $ctx -or -not $ctx.CurrentStep) {
        throw "No canvas page active. Call New-PoshUICanvas or Add-UICanvasPage first."
    }
    if ($null -eq $Bound) { $Bound = @{} }
    if ($null -eq $Props) { $Props = @{} }

    # Author-time scriptblocks. $sb remembers the live one (Value wins over Label) for -Refresh below.
    $sb = $null
    $hasLabel = $Bound.ContainsKey('Label')
    $hasValue = $Bound.ContainsKey('Value')
    if ($hasValue -and $Bound['Value'] -is [scriptblock]) { $sb = $Bound['Value'] }
    elseif ($hasLabel -and $Bound['Label'] -is [scriptblock]) { $sb = $Bound['Label'] }
    $label = $null; $value = $null; $choices = $null
    if ($hasLabel) {
        $label = $Bound['Label']
        if ($label -is [scriptblock]) { $script:_AuthorEval = $true; try { $label = & $label } finally { $script:_AuthorEval = $false } }
        # A label is one string. A scriptblock that emits several values (or an array) is an authoring mistake,
        # refused as before (the helper's old [string] parameter rejected multi-element collections) rather
        # than silently space-joined by the [string] cast below.
        if ($label -is [System.Collections.IList] -and $label.Count -gt 1) {
            throw ("PoshUI: -Label on {0}{1} resolved to {2} values; a label must be a single string (join them first)." -f $Type, $(if ($Bound['Name']) { " '$($Bound['Name'])'" }), $label.Count)
        }
    }
    # A -Refresh hook's body runs once here for its first value, outside the app: the runtime cmdlets it calls are
    # stubs that would warn on every hook (2.0: they stay quiet while $script:_AuthorEval is set).
    if ($hasValue) { $value = $Bound['Value']; if ($value -is [scriptblock]) { $script:_AuthorEval = $true; try { $value = & $value } finally { $script:_AuthorEval = $false } } }
    if ($Bound.ContainsKey('Choices')) { $choices = $Bound['Choices']; if ($choices -is [scriptblock]) { $script:_AuthorEval = $true; try { $choices = & $choices } finally { $script:_AuthorEval = $false } }; $choices = [string[]]$choices }

    $name = [string]$Bound['Name']
    $dupPage = $null; $dupOf = $null
    $ctrl = @{ Type = $Type }
    if ($name) {
        $ctrl.Name = $name
        # The app keeps ONE registry of names: a second control with the same -Name silently replaces the first for
        # Get/Set-UICanvasValue and actions. Say so here, naming both places; a hashtable lookup, nothing more.
        if (-not $ctx.ContainsKey('Names')) { $ctx.Names = @{} }
        if (-not $ctx.ContainsKey('NameCtrls')) { $ctx.NameCtrls = @{} }
        $names = $ctx.Names
        $where = $ctx.CurrentStep.Title
        if ($names.ContainsKey($name)) { $dupPage = $names[$name]; $dupOf = $ctx.NameCtrls[$name] }   # judged below, once complete
        else { $names[$name] = $where; $ctx.NameCtrls[$name] = $null }
    }
    if ($hasLabel)                               { $ctrl.Label = [string]$label }
    if ($null -ne $Bound['X'])                   { $ctrl.X = [double]$Bound['X'] }
    if ($null -ne $Bound['Y'])                   { $ctrl.Y = [double]$Bound['Y'] }
    if ($null -ne $Bound['Width'])               { $ctrl.Width = [double]$Bound['Width'] }
    if ($null -ne $Bound['Height'])              { $ctrl.Height = [double]$Bound['Height'] }
    if ($null -ne $Bound['ZIndex'])              { $ctrl.ZIndex = [int]$Bound['ZIndex'] }
    if ($choices)                                { $ctrl.Choices = $choices }
    $tooltip = [string]$Bound['Tooltip']
    if ($tooltip)                                { $ctrl.Tooltip = $tooltip }
    if ($null -ne $Bound['Visible'])             { $ctrl.Visible = [bool]$Bound['Visible'] }
    if ($null -ne $Bound['Enabled'])             { $ctrl.Enabled = [bool]$Bound['Enabled'] }
    $children = $Bound['Children']
    if ($children)                               { $ctrl.Children = $children }
    if ($null -ne $value)                        { $ctrl.Default = $value }

    $action = $Bound['Action']
    if ($null -ne $action) {
        $ctrl.Action = $action.ToString().Trim()
        # -Async (2.0): the action runs as a background job named after the control, off the gated runspace.
        if ($Bound['Async']) { $ctrl.Async = $true }
    }
    $onChange = $Bound['OnChange']
    if ($null -ne $onChange) { $ctrl.OnChange = $onChange.ToString().Trim() }

    $xamlActions = $Bound['XamlActions']
    if ($null -ne $xamlActions) {
        $map = @{}
        foreach ($k in $xamlActions.Keys) { $map[$k] = ([scriptblock]$xamlActions[$k]).ToString().Trim() }
        $ctrl.XamlActions = $map
    }

    if ($sb -and $Bound.ContainsKey('Refresh') -and [int]$Bound['Refresh'] -gt 0) {
        $Props['ValueScript']     = $sb.ToString()
        $Props['RefreshInterval'] = [int]$Bound['Refresh']
    }
    if ($Bound.ContainsKey('Bind')) { $Props['Bind'] = $Bound['Bind'] }   # reactive state binding
    $extra = $Bound['Properties']                                          # the cmdlet's -Properties bag
    if ($null -ne $extra) {
        foreach ($k in $extra.Keys) {
            $v = $extra[$k]
            if ($v -is [scriptblock]) { $v = & $v }
            $Props[$k] = $v
        }
    }

    if ($Props.Count -gt 0) {
        # The bag goes into the control as a fresh copy (that copy fixes the key order the JSON comes out in).
        # Nested values are fine since 2.0 - the engine reads objects - up to a depth the definition can carry;
        # deeper than 16 levels is a mistake (an object graph with cycles, a whole process table) and is left
        # out with a warning. Scalars, the vast majority, are settled inline; only a collection pays the walk.
        $bag = @{}
        foreach ($k in $Props.Keys) {
            $v = $Props[$k]
            if ($null -ne $v -and $v -isnot [string] -and $v -isnot [ValueType] -and (_NestingDepth $v 0) -gt 16) {
                Write-Warning (("PoshUI: -Properties['{0}'] on {1}{2} nests deeper than 16 levels; the definition " +
                    "cannot carry it, so it is left out.") -f $k, $Type, $(if ($name) { " '$name'" }))
                continue
            }
            $bag[$k] = $v
        }
        $ctrl.Properties = $bag
    }

    # The same declaration again - a step window declared on every page that runs its workflow, say - is a deliberate
    # re-declaration, not a collision: the page shown last owns the name and both copies behave alike. Only a second
    # control that DIFFERS is reported. The comparison runs on a collision only, never on the common path.
    if ($name) {
        if ($null -ne $dupPage) {
            # The first declaration's fingerprint is taken once and kept: a step window re-declared on 39 pages
            # costs 40 fingerprints, not 78.
            if ($null -eq $dupOf) { $differs = $true }
            else {
                if ($dupOf -isnot [string]) { $dupOf = _Fingerprint $dupOf; $ctx.NameCtrls[$name] = $dupOf }
                $differs = $dupOf -cne (_Fingerprint $ctrl)
            }
            if ($differs) {
                Write-Warning ("PoshUI: a control named '{0}' already exists on page '{1}'; this {2} on page '{3}' is a different control and replaces it at run time (Get/Set-UICanvasValue and actions reach only the last one). Give it another -Name." -f $name, $dupPage, $Type, $where)
            }
        } else { $ctx.NameCtrls[$name] = $ctrl }
    }

    $stack = $ctx.TargetStack
    if ($stack -and $stack.Count -gt 0) { $stack.Peek().Add($ctrl) }
    else                                { $ctx.CurrentStep.Controls.Add($ctrl) }
    $ctrl
}

# A control's content as one string, keys sorted at every level, for comparing two declarations of one name.
# Called only when a name collides, but a re-declared window can hold hundreds of controls with dozens of values
# each. A PowerShell function call costs more than the work done per value, so this is ONE function: an explicit
# stack instead of recursion, a StringBuilder, and no pipelines. Closing brackets and key prefixes travel on the
# stack as Tuple[string] markers (a control never holds a Tuple itself).
function script:_Fingerprint($x) {
    $sb = New-Object System.Text.StringBuilder 8192
    $stack = New-Object 'System.Collections.Generic.Stack[object]'
    $endDict = [Tuple]::Create('}'); $endList = [Tuple]::Create(']')
    $stack.Push($x)
    while ($stack.Count) {
        $v = $stack.Pop()
        if ($null -eq $v) { [void]$sb.Append('~|'); continue }
        if ($v -is [Tuple[string]]) { [void]$sb.Append($v.Item1); continue }
        if ($v -is [string] -or $v -is [ValueType]) { [void]$sb.Append('s:').Append(([string]$v).Replace('|', '||')).Append('|'); continue }
        if ($v -is [scriptblock]) { [void]$sb.Append('b:').Append($v.ToString().Replace('|', '||')).Append('|'); continue }
        if ($v -is [System.Collections.IDictionary]) {
            $keys = [string[]]@($v.Keys)
            [Array]::Sort($keys, [StringComparer]::Ordinal)
            [void]$sb.Append('{'); $stack.Push($endDict)
            for ($i = $keys.Length - 1; $i -ge 0; $i--) { $stack.Push($v[$keys[$i]]); $stack.Push([Tuple]::Create($keys[$i].Replace('|', '||') + '=')) }
            continue
        }
        if ($v -is [System.Collections.IEnumerable]) {
            $items = @($v)
            [void]$sb.Append('['); $stack.Push($endList)
            for ($i = $items.Length - 1; $i -ge 0; $i--) { $stack.Push($items[$i]) }
            continue
        }
        [void]$sb.Append('o:').Append(([string]$v).Replace('|', '||')).Append('|')
    }
    $sb.ToString()
}

# Shared internal helper: the one hot path every Add-UICanvas* cmdlet ends in. Builds the control
# hashtable from the cmdlet's bound parameters (-Bound, normally its $PSBoundParameters) plus the typed
# property bag the cmdlet assembled (-Props), serialises Action/OnChange scriptblocks to text, and adds the
# control to the active target - the current container's Children list (inside a -Children block) or the
# current canvas page's Controls list.
#
# Keys read from -Bound: Name, Label, Value, X, Y, Width, Height, ZIndex, Choices, Action, OnChange, Tooltip,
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
        if ($label -is [scriptblock]) { $label = & $label }
        # A label is one string. A scriptblock that emits several values (or an array) is an authoring mistake,
        # refused as before (the helper's old [string] parameter rejected multi-element collections) rather
        # than silently space-joined by the [string] cast below.
        if ($label -is [System.Collections.IList] -and $label.Count -gt 1) {
            throw ("PoshUI: -Label on {0}{1} resolved to {2} values; a label must be a single string (join them first)." -f $Type, $(if ($Bound['Name']) { " '$($Bound['Name'])'" }), $label.Count)
        }
    }
    if ($hasValue) { $value = $Bound['Value']; if ($value -is [scriptblock]) { $value = & $value } }
    if ($Bound.ContainsKey('Choices')) { $choices = $Bound['Choices']; if ($choices -is [scriptblock]) { $choices = & $choices }; $choices = [string[]]$choices }

    $name = [string]$Bound['Name']
    $ctrl = @{ Type = $Type }
    if ($name) {
        $ctrl.Name = $name
        # The app keeps ONE registry of names: a second control with the same -Name silently replaces the first for
        # Get/Set-UICanvasValue and actions. Say so here, naming both places; a hashtable lookup, nothing more.
        if (-not $ctx.ContainsKey('Names')) { $ctx.Names = @{} }
        $names = $ctx.Names
        $where = $ctx.CurrentStep.Title
        if ($names.ContainsKey($name)) {
            Write-Warning ("PoshUI: a control named '{0}' already exists on page '{1}'; this {2} on page '{3}' replaces it at run time (Get/Set-UICanvasValue and actions reach only the last one). Give it another -Name." -f $name, $names[$name], $Type, $where)
        } else { $names[$name] = $where }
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
        $ctrl.Events = @('Clicked')
    }
    $onChange = $Bound['OnChange']
    if ($null -ne $onChange) {
        $ctrl.OnChange = $onChange.ToString().Trim()
        if ($null -ne $action) { $ctrl.Events = @('Clicked', 'ValueChanged') } else { $ctrl.Events = @('ValueChanged') }
    }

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
        # Author-time validation: nested objects do not survive serialisation into the definition. Flat arrays
        # of scalars DO (Columns/Labels/Values are folded into the bag by the card cmdlets), so only a
        # dictionary or object - at any depth - is flagged. Warnings only - never terminating - so an
        # unusual-but-deliberate call still works. Scalars (the vast majority) are settled inline; only a
        # collection pays for the recursive walk. The same pass copies the bag into the control (a fresh
        # hashtable, as it always was: that copy fixes the key order the JSON comes out in).
        $bag = @{}
        foreach ($k in $Props.Keys) {
            $v = $Props[$k]
            $bag[$k] = $v
            if ($null -eq $v -or $v -is [string] -or $v -is [ValueType]) { continue }
            if (_TestNestedValue $v) {
                Write-Warning ((
                    "PoshUI: -Properties['{0}'] on {1}{2} is a nested object. Nested values do not " +
                    "round-trip through the UI definition; use the dedicated parameter " +
                    "(-Nodes/-Datasets/-Items/-Choices) instead.") -f $k, $Type, $(if ($name) { " '$name'" }))
            }
        }
        $ctrl.Properties = $bag
    }

    $stack = $ctx.TargetStack
    if ($stack -and $stack.Count -gt 0) { $stack.Peek().Add($ctrl) }
    else                                { $ctx.CurrentStep.Controls.Add($ctrl) }
    $ctrl
}

# True when a property value is (or contains, at any depth) a dictionary or object that the definition's
# flat Properties bag cannot carry. Called only for collection values; scalars never get here.
function script:_TestNestedValue($x) {
    if ($x -is [System.Collections.IDictionary] -or $x -is [System.Management.Automation.PSCustomObject]) { return $true }
    if ($x -is [System.Collections.IEnumerable] -and $x -isnot [string]) {
        foreach ($e in $x) { if (_TestNestedValue $e) { return $true } }
    }
    $false
}

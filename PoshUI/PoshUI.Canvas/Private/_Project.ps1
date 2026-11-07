# Shapes the data wrappers hand the engine as objects (2.0): a grid row, a tree node, and the depth guard the bag
# applies. Private; dot-sourced by the module like the rest of Private\.

# One grid row as an ordered table of scalars: the -Columns named, or every property of the row when none are.
# A row from Import-Csv, Get-Process or a hashtable all come out the same, and nothing but scalars lands in the
# definition (a process object would otherwise drag its whole graph into the JSON).
function script:_ProjectRow($row, [string[]]$columns) {
    $o = [ordered]@{}
    if ($row -is [System.Collections.IDictionary]) {
        $keys = if ($columns -and $columns.Count -gt 0) { $columns } else { @($row.Keys) }
        foreach ($k in $keys) { $o[[string]$k] = _Scalar $row[$k] }
    }
    else {
        $keys = if ($columns -and $columns.Count -gt 0) { $columns } else { @($row.PSObject.Properties | ForEach-Object Name) }
        foreach ($k in $keys) { $p = $row.PSObject.Properties[[string]$k]; $o[[string]$k] = if ($p) { _Scalar $p.Value } else { $null } }
    }
    $o
}

function script:_Scalar($v) {
    if ($null -eq $v -or $v -is [string] -or $v -is [ValueType]) { return $v }
    if ($v -is [System.Collections.IEnumerable]) { return [string]($(foreach ($e in $v) { [string]$e }) -join ', ') }
    [string]$v
}

# A tree node: Text, Expanded and its Children, nothing else, at any depth.
function script:_ProjectNode($n) {
    $o = [ordered]@{ Text = [string]$n.Text }
    if ($null -ne $n.Expanded) { $o.Expanded = [bool]$n.Expanded }
    if ($n.Icon) { $o.Icon = [string]$n.Icon }
    if ($n.Children) { $o.Children = @(foreach ($c in $n.Children) { _ProjectNode $c }) }
    $o
}

# How deep a value nests (dictionaries and lists); scalars are depth 0. Stops counting past the limit.
function script:_NestingDepth($x, [int]$d) {
    if ($d -gt 16 -or $null -eq $x -or $x -is [string] -or $x -is [ValueType]) { return $d }
    $max = $d
    if ($x -is [System.Collections.IDictionary]) {
        foreach ($v in $x.Values) { $m = _NestingDepth $v ($d + 1); if ($m -gt $max) { $max = $m } }
    }
    elseif ($x -is [System.Management.Automation.PSCustomObject]) {
        foreach ($p in $x.PSObject.Properties) { $m = _NestingDepth $p.Value ($d + 1); if ($m -gt $max) { $max = $m } }
    }
    elseif ($x -is [System.Collections.IEnumerable]) {
        foreach ($e in $x) { $m = _NestingDepth $e ($d + 1); if ($m -gt $max) { $max = $m } }
    }
    $max
}

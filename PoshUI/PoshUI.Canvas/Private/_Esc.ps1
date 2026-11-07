# The one escape for every value the module bakes into generated code (2.0). Generated code puts a value inside
# a single-quoted PowerShell literal, where only the quote itself needs doubling: a page title, a dialog caption,
# a file filter or a field name can then carry anything and still arrive as ONE string constant. Every
# [scriptblock]::Create site that interpolates a value goes through here.
function script:_Esc([string]$s) {
    if ($null -eq $s) { return '' }
    $s -replace "'", "''"
}

# Control names the composite cmdlets (wizard nav, workflow, script card) bake into generated code as
# '<name>_status' lookups. A quote or a line break there would change the code, so such a name is refused.
function script:_AssertName([string]$name, [string]$cmdlet) {
    if ($name -match "['\r\n]") {
        throw "PoshUI: $cmdlet -Name '$name' must not contain a quote or a line break (the name is used inside generated code)."
    }
}

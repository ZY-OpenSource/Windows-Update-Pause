# Static checks only. Never import or run the administrative scripts.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
foreach ($name in 'Install.ps1','Refresh-Pause.ps1','Undo.ps1') {
    $path = Join-Path $root $name
    $tokens = $null
    $errors = $null
    $ast = [System.Management.Automation.Language.Parser]::ParseFile($path, [ref]$tokens, [ref]$errors)
    if ($errors.Count) { throw ($errors -join [Environment]::NewLine) }
    $commands = $ast.FindAll({
        param($node)
        $node -is [System.Management.Automation.Language.CommandAst]
    }, $true)
    foreach ($command in $commands) {
        if ($command.GetCommandName() -eq 'New-Item' -and $command.CommandElements.ParameterName -contains 'Force') {
            throw "Review forced item creation in $name"
        }
    }
    Write-Output "OK $name"
}

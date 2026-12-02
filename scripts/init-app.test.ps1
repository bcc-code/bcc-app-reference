#Requires -Version 7.0
<#
.SYNOPSIS
    Runs init-app.ps1 on a copy of the repository and checks that it renamed the app and left other languages' keywords alone.

.DESCRIPTION
    The first app made from the template got a Terraform file whose Cloud Run `template { }` block had become `core { }`, so
    every apply failed. This test copies the tracked files (with uncommitted changes) to a temporary folder, runs the script
    there with -Name Probe, and compares the result with the original:

      - each keyword in $keywords occurs as often after the run as before;
      - nothing named after the template is left (BccCode.Template, bcc-template) outside the files the script skips.

    CI runs it in the infra job. Run it locally with: pwsh scripts/init-app.test.ps1
#>
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path

# Keywords that contain "template" and are not the app's name: each must survive the run unchanged. Keep in step with
# $protected in init-app.ps1.
$keywords = [ordered]@{
    'Terraform template block'     = @{ Glob = '*.tf'; Pattern = '(?m)^[ \t]*template[ \t]*\{' }
    'Terraform template reference' = @{ Glob = '*.tf'; Pattern = '\btemplate\[\d+\]' }
    'Postgres is_template'         = @{ Glob = '*.cs'; Pattern = 'is_template' }
    'Postgres create ... template' = @{ Glob = '*.cs'; Pattern = '\\" template \\"' }
    'Route endpoint .Template'     = @{ Glob = '*.cs'; Pattern = '(?<=\b[a-z]\w*\.)Template\b' }
    'Vue template tag'             = @{ Glob = '*.vue'; Pattern = '</?template\b' }
}

# Names of the template that must all be gone. The lock files and these two scripts are not converted (init-app.ps1).
$leftovers = 'BccCode\.Template', 'bcc-template'
$skipped = 'pnpm-lock.yaml', 'packages.lock.json', '.terraform.lock.hcl', 'init-app.ps1', 'init-app.test.ps1'

function Get-Files([string]$dir, [string]$glob) {
    Get-ChildItem -LiteralPath $dir -Recurse -File -Filter $glob |
        Where-Object { $_.FullName -notmatch '[\\/](node_modules|\.git|bin|obj|\.terraform)[\\/]' }
}

function Measure-Pattern([string]$dir, [string]$glob, [string]$pattern) {
    $count = 0
    foreach ($file in Get-Files $dir $glob) {
        $count += [regex]::Matches([System.IO.File]::ReadAllText($file.FullName), $pattern).Count
    }
    return $count
}

$copy = Join-Path ([System.IO.Path]::GetTempPath()) "init-app-test-$([guid]::NewGuid().ToString('N'))"
try {
    Write-Host "Copying the tracked files to $copy"
    $files = git -C $root ls-files --cached --others --exclude-standard
    if ($LASTEXITCODE -ne 0) { throw 'git ls-files failed.' }
    foreach ($relative in $files) {
        $source = Join-Path $root $relative
        if (-not (Test-Path -LiteralPath $source -PathType Leaf)) { continue } # deleted in the working tree
        $target = Join-Path $copy $relative
        New-Item -ItemType Directory -Force -Path (Split-Path $target) | Out-Null
        Copy-Item -LiteralPath $source -Destination $target
    }

    $before = [ordered]@{}
    foreach ($name in $keywords.Keys) { $before[$name] = Measure-Pattern $copy $keywords[$name].Glob $keywords[$name].Pattern }

    # The copy has no .git folder, so the script's clean-tree guard does not apply. Its output is not needed here.
    & (Join-Path $copy 'scripts/init-app.ps1') -Name Probe -PortBase 17000 6>$null 3>$null | Out-Null

    $failures = [System.Collections.Generic.List[string]]::new()
    foreach ($name in $keywords.Keys) {
        $after = Measure-Pattern $copy $keywords[$name].Glob $keywords[$name].Pattern
        if ($before[$name] -eq 0) { $failures.Add("$name`: the template has no occurrence, so the check proves nothing; update the test.") }
        elseif ($after -ne $before[$name]) { $failures.Add("$name`: $($before[$name]) before the run, $after after it.") }
    }
    foreach ($file in Get-Files $copy '*') {
        if ($skipped -contains $file.Name) { continue }
        $text = [System.IO.File]::ReadAllText($file.FullName)
        foreach ($pattern in $leftovers) {
            if ($text -cmatch $pattern) { $failures.Add("$([System.IO.Path]::GetRelativePath($copy, $file.FullName)) still contains $pattern.") }
        }
    }
    if (Test-Path (Join-Path $copy 'BccCode.Template.slnx')) { $failures.Add('BccCode.Template.slnx was not renamed.') }

    if ($failures.Count -gt 0) {
        $failures | ForEach-Object { Write-Host "FAIL $_" -ForegroundColor Red }
        exit 1
    }
    Write-Host "init-app.ps1 renamed the app and kept $($keywords.Count) kinds of keyword ($(($before.Values | Measure-Object -Sum).Sum) occurrences)."
}
finally {
    Remove-Item -LiteralPath $copy -Recurse -Force -ErrorAction SilentlyContinue
}

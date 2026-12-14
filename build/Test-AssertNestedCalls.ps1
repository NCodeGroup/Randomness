# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7.6
<#
.SYNOPSIS
    Tests build/Assert-NestedCalls.ps1 against fixture repositories, offline.
.DESCRIPTION
    Each case builds a Git repository whose first commit, tagged base, holds src/Sample.cs with a nested call on line
    9, changes that file or adds one, and runs the check with -Base base. A line added with no nested call passes, and
    line 9, which the change leaves as it was, is not reported; a call, a new X(...), an object initializer, a
    target-typed new(...), an operand and an interpolation hole in an added argument each fail; a lambda's body,
    nameof(...) and a field's initializer pass; a committed change fails as an uncommitted one does, and so does a
    change to a file whose name has a space; a file Git does not track is checked whole; and a file that does not
    parse, no commit to compare with and a folder that is not a repository each fail. Each case checks the exit code
    and every line the check prints. Exits 1 on the first failed check. build/gate.ps1 runs it before the check.
#>
$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot 'Assert-NestedCalls.ps1'
$utf8 = [Text.UTF8Encoding]::new($false)
$sample = @(
    'namespace Fixture;'
    ''
    'internal sealed class Sample'
    '{'
    '    private static readonly int Field = 1;'
    ''
    '    public void Run(int[] parts)'
    '    {'
    '        Use(Build(1));'
    '    }'
    '}'
    ''
) -join "`n"
$older = '        Use(Build(1));'
$hint = 'nests a call; hoist it into a named local'

# Runs git in the fixture, and stops the case when it fails.
function Invoke-Git([string]$Root) {
    $null = git -C $Root -c user.name=Fixture -c user.email=fixture@example.test -c commit.gpgsign=false @args 2>&1
    if ($LASTEXITCODE) { throw "git $($args -join ' ') failed" }
}

# $Find and $Replace change src/<SampleName> after the base commit, src/Sample.cs unless -SampleName names another
# file; $File and $Text add a file Git does not track; -Commit commits the change. -NoBase runs the check without
# -Base, and -NoRepository runs it on a plain folder. In $Problems, <root> stands for the fixture's folder.
function Invoke-Case {
    param(
        [string]$Name,
        [string]$Find = '',
        [string]$Replace = '',
        [string]$SampleName = 'Sample.cs',
        [string]$File = '',
        [string]$Text = '',
        [string[]]$Problems = @(),
        [switch]$Commit,
        [switch]$NoBase,
        [switch]$NoRepository
    )
    $root = Join-Path ([IO.Path]::GetTempPath()) "nested-calls-test-$([guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory -Path (Join-Path $root 'src') -Force | Out-Null
    try {
        $path = Join-Path $root "src/$SampleName"
        [IO.File]::WriteAllText($path, $sample, $utf8)
        if (-not $NoRepository) {
            Invoke-Git $root init -q
            Invoke-Git $root add -A
            Invoke-Git $root commit -q -m base
            Invoke-Git $root tag base
        }
        if ($Find) {
            $content = [IO.File]::ReadAllText($path)
            if (-not $content.Contains($Find)) { throw "the fixture has no '$Find'" }
            [IO.File]::WriteAllText($path, $content.Replace($Find, $Replace), $utf8)
        }
        if ($File) { [IO.File]::WriteAllText((Join-Path $root $File), $Text, $utf8) }
        if ($Commit) {
            Invoke-Git $root add -A
            Invoke-Git $root commit -q -m change
        }

        $arguments = @('-NoProfile', '-NonInteractive', '-File', $script, '-Root', $root)
        if (-not $NoBase) { $arguments += '-Base', 'base' }
        # A child pwsh, as build/Test-AssertApiMap.ps1 runs its check: the check's exit stays out of this session, and
        # its exit code is the process's. Only its output is compared: what it writes to stderr is shown when a case
        # fails.
        $stderr = [Collections.Generic.List[string]]::new()
        $printed = @(pwsh @arguments 2>&1 | ForEach-Object {
                if ($_ -is [Management.Automation.ErrorRecord]) { $stderr.Add("$_") } else { "$_" }
            })
        $code = $LASTEXITCODE
        $shown = if ($stderr.Count) { "`nstderr:`n$($stderr -join "`n")" } else { '' }
        $expectedCode = if ($Problems) { 1 } else { 0 }
        if ($code -ne $expectedCode) { throw "exited $code instead of $expectedCode, printing:`n$($printed -join "`n")$shown" }
        $expected = if ($Problems) { @('Nested calls: FAILED.') + @($Problems | ForEach-Object { $_.Replace('<root>', $root) }) } else { @() }
        if (($printed -join "`n") -cne ($expected -join "`n")) { throw "printed:`n$($printed -join "`n")$shown" }
    }
    catch { Write-Host "FAILED: $Name`n$_"; exit 1 }
    finally { Remove-Item -LiteralPath $root -Recurse -Force }
    Write-Host "ok: $Name"
}

# The change that adds $Line after the older nested call, as line 10.
function Add-Line([string]$Line) { @{ Find = $older; Replace = "$older`n        $Line" } }

$case = Add-Line 'var size = Build(2);'
Invoke-Case 'an added line with no nested call passes, and the older one is not reported' @case
$case = Add-Line 'Assert.Equal(expected, Build(2));'
Invoke-Case 'a call in an argument fails' @case -Problems "Nested calls: src/Sample.cs:10: the argument Build(2) $hint"
$case = Add-Line 'Use(new Widget(2));'
Invoke-Case 'a new X(...) in an argument fails' @case -Problems "Nested calls: src/Sample.cs:10: the argument new Widget(2) $hint"
$case = Add-Line 'Use(new Widget { Size = 2 });'
Invoke-Case 'an object initializer in an argument fails' @case `
    -Problems "Nested calls: src/Sample.cs:10: the argument new Widget { Size = 2 } $hint"
$case = Add-Line 'Use<Widget>(new(2));'
Invoke-Case 'a target-typed new(...) in an argument fails' @case -Problems "Nested calls: src/Sample.cs:10: the argument new(2) $hint"
$case = Add-Line 'Use("80" + new string(''0'', 94));'
Invoke-Case 'an operand in an argument fails' @case `
    -Problems "Nested calls: src/Sample.cs:10: the argument `"80`" + new string('0', 94) $hint"
$case = Add-Line 'Use($"{string.Join(" ", parts)}");'
Invoke-Case 'an interpolation hole in an argument fails' @case `
    -Problems "Nested calls: src/Sample.cs:10: the argument `$`"{string.Join(`" `", parts)}`" $hint"
$case = Add-Line 'Use(() => Build(Make(2)));'
Invoke-Case 'a lambda''s body is left alone' @case
$case = Add-Line 'Use(nameof(Build));'
Invoke-Case 'nameof is no call' @case
Invoke-Case 'a field''s initializer is left alone' -Find 'Field = 1;' -Replace 'Field = Use(Build(1));'
$case = Add-Line 'Use(Build(2));'
Invoke-Case 'a committed change fails' @case -Commit -Problems "Nested calls: src/Sample.cs:10: the argument Build(2) $hint"
Invoke-Case 'a changed file whose name has a space is checked' @case -SampleName 'Sample copy.cs' `
    -Problems "Nested calls: src/Sample copy.cs:10: the argument Build(2) $hint"
$added = "namespace Fixture;`n`ninternal static class Added`n{`n    public static void Run() => Use(Build(3));`n}`n"
Invoke-Case 'a file Git does not track is checked whole' -File 'src/Added.cs' -Text $added `
    -Problems "Nested calls: src/Added.cs:5: the argument Build(3) $hint"
$case = Add-Line 'Use(;'
Invoke-Case 'a file that does not parse fails' @case `
    -Problems 'Nested calls: src/Sample.cs does not parse, so its arguments were not checked'
Invoke-Case 'no commit to compare with fails' -NoBase `
    -Problems 'Nested calls: there is no origin/HEAD or origin/main or origin/master to compare with: fetch the default branch, or name a commit with -Base'
Invoke-Case 'a folder that is not a repository fails' -NoRepository `
    -Problems 'Nested calls: <root> is not the root of a Git repository'
# Every case passed. The last one left the check's exit code, 1, in $LASTEXITCODE, which a caller may read.
exit 0

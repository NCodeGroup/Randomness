# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7.6
<#
.SYNOPSIS
    Tests build/Assert-NestedCalls.ps1 against fixture repositories, offline.
.DESCRIPTION
    Each case builds a Git repository whose one commit holds src/Sample.cs, which nests no call, and a .gitignore that
    ignores *.g.cs, then changes that file, deletes it or adds one, and runs the check. A file with no nested call
    passes; a call, a new X(...), an object initializer, a target-typed new(...), an anonymous object, an operand and an
    interpolation hole in an argument each fail; a lambda's body, an anonymous method's body, a query expression,
    nameof(...), a field's initializer and a constructor's base(...) arguments pass; a nested call in a committed file
    fails as one in a changed file does, and so does one in a file whose name has a space; a file Git does not track is
    checked, and a file Git ignores and a tracked file deleted from the working tree are left alone; and a file that
    does not parse, a file name git quotes, a git ls-files that fails, a folder that is not a repository, one inside a
    repository but not its root, one that does not exist and a repository with no C# file each fail, and a failed git
    command is shown with what git printed. A case puts the name git quotes in the index alone, since no Windows file
    system can hold it, and makes git ls-files fail with an index git can't read. Each case checks the exit code and
    every line the check prints. Exits 1 on the first failed check. build/gate.ps1 runs it before the check.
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
    '        Use(1);'
    '    }'
    '}'
    ''
) -join "`n"
$anchor = '        Use(1);'
$hint = 'nests a call; hoist it into a named local'

# Runs git in the fixture, and stops the case when it fails.
function Invoke-Git([string]$Root) {
    $null = git -C $Root -c user.name=Fixture -c user.email=fixture@example.test -c commit.gpgsign=false @args 2>&1
    if ($LASTEXITCODE) { throw "git $($args -join ' ') failed" }
}

# $Find and $Replace change src/<SampleName> after the commit, src/Sample.cs unless -SampleName names another file;
# -Delete deletes it; $File and $Text add a file Git does not track; -Commit commits the change. $Quoted adds a file
# whose name git quotes to the index alone, since no Windows file system can hold such a name; -CorruptIndex replaces
# the index with text git can't read, so git ls-files fails while git rev-parse, which doesn't read it, passes.
# -NoRepository runs the check on a plain folder, -Missing on a folder that does not exist and -Subfolder on the
# fixture's src folder, inside the repository but not its root. $Git names a git command, without git itself, that the
# case runs in that folder before the check. In $Problems, <root> stands for the folder the check runs on, and <git>
# for what that command prints to stderr, on one line, as the check shows it.
function Invoke-Case {
    param(
        [string]$Name,
        [string]$Find = '',
        [string]$Replace = '',
        [string]$SampleName = 'Sample.cs',
        [string]$File = '',
        [string]$Text = '',
        [string]$Quoted = '',
        [string[]]$Git = @(),
        [string[]]$Problems = @(),
        [switch]$Delete,
        [switch]$Commit,
        [switch]$CorruptIndex,
        [switch]$NoRepository,
        [switch]$Missing,
        [switch]$Subfolder
    )
    $root = Join-Path ([IO.Path]::GetTempPath()) "nested-calls-test-$([guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory -Path (Join-Path $root 'src') -Force | Out-Null
    try {
        $path = Join-Path $root "src/$SampleName"
        [IO.File]::WriteAllText($path, $sample, $utf8)
        [IO.File]::WriteAllText((Join-Path $root '.gitignore'), "*.g.cs`n", $utf8)
        if (-not $NoRepository) {
            Invoke-Git $root init -q
            Invoke-Git $root add -A
            Invoke-Git $root commit -q -m base
        }
        if ($Find) {
            $content = [IO.File]::ReadAllText($path)
            if (-not $content.Contains($Find)) { throw "the fixture has no '$Find'" }
            [IO.File]::WriteAllText($path, $content.Replace($Find, $Replace), $utf8)
        }
        if ($Delete) { Remove-Item -LiteralPath $path }
        if ($File) { [IO.File]::WriteAllText((Join-Path $root $File), $Text, $utf8) }
        if ($Commit) {
            Invoke-Git $root add -A
            Invoke-Git $root commit -q -m change
        }
        if ($Quoted) {
            $blob = git -C $root rev-parse "HEAD:src/$SampleName"
            Invoke-Git $root -c core.protectNTFS=false update-index --add --cacheinfo "100644,$blob,$Quoted"
        }
        if ($CorruptIndex) { [IO.File]::WriteAllText((Join-Path $root '.git/index'), 'not an index', $utf8) }
        $checked = if ($Missing) { Join-Path $root 'missing' } elseif ($Subfolder) { Join-Path $root 'src' } else { $root }
        $said = ''
        if ($Git) {
            $said = @(git -C $checked @Git 2>&1 | Where-Object { $_ -is [Management.Automation.ErrorRecord] } |
                    ForEach-Object { "$_".Trim() } | Where-Object { $_ }) -join ' '
        }

        $arguments = @('-NoProfile', '-NonInteractive', '-File', $script, '-Root', $checked)
        # A child pwsh, as build/Test-AssertMarkdown.ps1 runs its check: the check's exit stays out of this session, and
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
        $expected = if ($Problems) { @('Nested calls: FAILED.') + @($Problems | ForEach-Object { $_.Replace('<root>', $checked).Replace('<git>', $said) }) } else { @() }
        if (($printed -join "`n") -cne ($expected -join "`n")) { throw "printed:`n$($printed -join "`n")$shown" }
    }
    catch { Write-Host "FAILED: $Name`n$_"; exit 1 }
    finally { Remove-Item -LiteralPath $root -Recurse -Force }
    Write-Host "ok: $Name"
}

# The change that adds $Line after the sample's call, as line 10.
function Add-Line([string]$Line) { @{ Find = $anchor; Replace = "$anchor`n        $Line" } }

Invoke-Case 'a file with no nested call passes'
$case = Add-Line 'var size = Build(2);'
Invoke-Case 'a call outside an argument passes' @case
$case = Add-Line 'Assert.Equal(expected, Build(2));'
Invoke-Case 'a call in an argument fails' @case -Problems "Nested calls: src/Sample.cs:10: the argument Build(2) $hint"
$case = Add-Line 'Use(new Widget(2));'
Invoke-Case 'a new X(...) in an argument fails' @case -Problems "Nested calls: src/Sample.cs:10: the argument new Widget(2) $hint"
$case = Add-Line 'Use(new Widget { Size = 2 });'
Invoke-Case 'an object initializer in an argument fails' @case `
    -Problems "Nested calls: src/Sample.cs:10: the argument new Widget { Size = 2 } $hint"
$case = Add-Line 'Use<Widget>(new(2));'
Invoke-Case 'a target-typed new(...) in an argument fails' @case -Problems "Nested calls: src/Sample.cs:10: the argument new(2) $hint"
$case = Add-Line 'Use(new { Size = 2 });'
Invoke-Case 'an anonymous object in an argument fails' @case `
    -Problems "Nested calls: src/Sample.cs:10: the argument new { Size = 2 } $hint"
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
$case = Add-Line 'Use(delegate { Build(Make(2)); });'
Invoke-Case 'an anonymous method''s body is left alone' @case
$case = Add-Line 'Use(from part in parts select Build(Make(part)));'
Invoke-Case 'a query expression is left alone' @case
Invoke-Case 'a constructor''s base(...) arguments are left alone' -Find 'Field = 1;' `
    -Replace "Field = 1;`n`n    public Sample() : base(Build(1)) { }"
$case = Add-Line 'Use(Build(2));'
Invoke-Case 'a committed file is checked' @case -Commit -Problems "Nested calls: src/Sample.cs:10: the argument Build(2) $hint"
Invoke-Case 'a file whose name has a space is checked' @case -Commit -SampleName 'Sample copy.cs' `
    -Problems "Nested calls: src/Sample copy.cs:10: the argument Build(2) $hint"
$added = "namespace Fixture;`n`ninternal static class Added`n{`n    public static void Run() => Use(Build(3));`n}`n"
Invoke-Case 'a file Git does not track is checked' -File 'src/Added.cs' -Text $added `
    -Problems "Nested calls: src/Added.cs:5: the argument Build(3) $hint"
Invoke-Case 'a file Git ignores is left alone' -File 'src/Added.g.cs' -Text $added
Invoke-Case 'a tracked file deleted from the working tree is left alone' -Delete -File 'src/Other.cs' -Text $sample
$case = Add-Line 'Use(;'
Invoke-Case 'a file that does not parse fails' @case `
    -Problems 'Nested calls: src/Sample.cs does not parse, so its arguments were not checked'
Invoke-Case 'a file name git quotes fails' -Quoted 'src/Sample"quoted.cs' `
    -Problems 'Nested calls: git ls-files names a file it quotes, "src/Sample\"quoted.cs": rename it'
Invoke-Case 'a failed git ls-files fails' -CorruptIndex -Git 'ls-files' -Problems 'Nested calls: git ls-files failed: <git>'
Invoke-Case 'a repository with no C# file fails' -SampleName 'Sample.txt' `
    -Problems 'Nested calls: <root> holds no C# file that Git tracks, or neither tracks nor ignores, so nothing was checked'
Invoke-Case 'a folder that is not a repository fails' -NoRepository -Git 'rev-parse', '--show-prefix' `
    -Problems 'Nested calls: <root> is not the root of a Git repository: <git>'
Invoke-Case 'a folder inside a repository, not its root, fails' -Subfolder `
    -Problems 'Nested calls: <root> is not the root of a Git repository'
Invoke-Case 'a folder that does not exist fails' -Missing -Problems 'Nested calls: <root> is not a folder'
# Every case passed. The last one left the check's exit code, 1, in $LASTEXITCODE, which a caller may read.
exit 0

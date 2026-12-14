# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7.6
<#
.SYNOPSIS
    Checks that no line a branch adds or changes in a C# file nests a call inside another call's arguments.
.DESCRIPTION
    The template's rule against nesting a call inside another call's arguments (csharp.instructions.md), in every form
    AGENTS.md names, read from each file's syntax tree with the Roslyn parser that PowerShell 7.6 ships, so no package
    or project is needed. An argument of a call, a new X(...) or a new(...) fails when it holds a call or an object
    creation (new X(...), new X { ... } or new(...)) anywhere in it, such as in an operand or an interpolation hole, and
    any line of it is one the branch adds or changes. nameof(...) is no call. A lambda or an anonymous method is left
    alone, and so is a query expression; so is an argument where no local can be declared, such as a field's
    initializer or a constructor's base(...) call.

    The lines a branch adds or changes are those git diff gives from the merge base of HEAD and the default branch
    (origin/HEAD, else origin/main or origin/master), or -Base, to the working tree, and every line of a C# file Git
    neither tracks nor ignores. A line older than the merge base passes until a change touches it.

    Prints nothing when no argument fails; otherwise prints 'Nested calls: FAILED.' and each problem, and exits 1. Also
    fails, saying why, when the folder is not a Git repository, there is no commit to compare with, a git command
    fails, git names a changed file with a quote, which it does for a name that holds a quote or a backslash, or a
    changed file does not parse. build/gate.ps1 runs it, after build/Test-AssertNestedCalls.ps1, which tests it.
.PARAMETER Root
    The repository root; build/Test-AssertNestedCalls.ps1 points it at a fixture repository.
.PARAMETER Base
    A commit to compare with instead of the default branch; the check takes the merge base of it and HEAD.
#>
[CmdletBinding()]
param([string]$Root = (Split-Path -Parent $PSScriptRoot), [string]$Base)
$ErrorActionPreference = 'Stop'

# Prints the failure and its reason, and stops the check.
function Stop-Check([string]$Reason) {
    'Nested calls: FAILED.'
    "Nested calls: $Reason"
    exit 1
}

try { Add-Type -AssemblyName Microsoft.CodeAnalysis, Microsoft.CodeAnalysis.CSharp }
catch { Stop-Check "PowerShell's C# parser, Microsoft.CodeAnalysis.CSharp, did not load: $_" }

# Whether an argument is one the rule covers: a lambda's body and a query are left alone, and an argument outside a
# body, such as a field's initializer or a base(...) call, has no place for a local.
function Test-Covered([Microsoft.CodeAnalysis.SyntaxNode]$Argument) {
    if ($Argument.Parent -isnot [Microsoft.CodeAnalysis.CSharp.Syntax.ArgumentListSyntax]) { return $false }
    $inBody = $false
    foreach ($ancestor in $Argument.Ancestors()) {
        if ($ancestor -is [Microsoft.CodeAnalysis.CSharp.Syntax.AnonymousFunctionExpressionSyntax] -or
            $ancestor -is [Microsoft.CodeAnalysis.CSharp.Syntax.QueryExpressionSyntax]) { return $false }
        if ($inBody) { continue }
        if ($ancestor -is [Microsoft.CodeAnalysis.CSharp.Syntax.BlockSyntax] -or
            $ancestor -is [Microsoft.CodeAnalysis.CSharp.Syntax.ArrowExpressionClauseSyntax] -or
            $ancestor -is [Microsoft.CodeAnalysis.CSharp.Syntax.GlobalStatementSyntax]) { $inBody = $true }
        elseif ($ancestor -is [Microsoft.CodeAnalysis.CSharp.Syntax.MemberDeclarationSyntax]) { return $false }
    }
    $inBody
}

# Whether a node is a call or an object creation; nameof(...) is neither.
function Test-Call([Microsoft.CodeAnalysis.SyntaxNode]$Node) {
    if ($Node -is [Microsoft.CodeAnalysis.CSharp.Syntax.BaseObjectCreationExpressionSyntax]) { return $true }
    if ($Node -isnot [Microsoft.CodeAnalysis.CSharp.Syntax.InvocationExpressionSyntax]) { return $false }
    $callee = $Node.Expression
    -not ($callee -is [Microsoft.CodeAnalysis.CSharp.Syntax.IdentifierNameSyntax] -and $callee.Identifier.ValueText -ceq 'nameof')
}

# Whether an argument holds a call, without looking inside a lambda or a query.
function Test-HoldsCall([Microsoft.CodeAnalysis.SyntaxNode]$Node) {
    if (Test-Call $Node) { return $true }
    if ($Node -is [Microsoft.CodeAnalysis.CSharp.Syntax.AnonymousFunctionExpressionSyntax] -or
        $Node -is [Microsoft.CodeAnalysis.CSharp.Syntax.QueryExpressionSyntax]) { return $false }
    foreach ($child in $Node.ChildNodes()) { if (Test-HoldsCall $child) { return $true } }
    $false
}

if (-not (Test-Path -LiteralPath $Root -PathType Container)) { Stop-Check "$Root is not a folder" }
Push-Location -LiteralPath $Root
try {
    $prefix = git rev-parse --show-prefix 2>$null
    if ($LASTEXITCODE -or $prefix) { Stop-Check "$Root is not the root of a Git repository" }
    $candidates = if ($Base) { @($Base) } else { @('origin/HEAD', 'origin/main', 'origin/master') }
    $target = $null
    foreach ($candidate in $candidates) {
        $null = git rev-parse --quiet --verify "$candidate^{commit}" 2>$null
        if (-not $LASTEXITCODE) { $target = $candidate; break }
    }
    if (-not $target) { Stop-Check "there is no $($candidates -join ' or ') to compare with: fetch the default branch, or name a commit with -Base" }
    $mergeBase = git merge-base HEAD $target 2>$null
    if ($LASTEXITCODE -or -not $mergeBase) { Stop-Check "HEAD has no merge base with $target, as in a shallow clone: fetch its history" }

    # The lines each changed file adds or changes, by path; $null stands for every line of a file Git does not track.
    $changed = @{}
    $diff = @(git -c core.quotePath=false diff --no-color --no-ext-diff --unified=0 --diff-filter=d $mergeBase -- '*.cs')
    if ($LASTEXITCODE) { Stop-Check "git diff $mergeBase failed" }
    $path = $null
    $inHeader = $false
    foreach ($line in $diff) {
        if ($line.StartsWith('diff --git ')) { $inHeader = $true; $path = $null; continue }
        if ($inHeader -and $line.StartsWith('+++ ')) {
            if (-not $line.StartsWith('+++ b/')) { Stop-Check "git diff names a file it quotes, $($line.Substring(4)): rename it" }
            # Git ends the name of a file whose name has a space with a tab, so the name stays unambiguous.
            $path = $line.Substring(6).TrimEnd([char]9)
            $changed[$path] = [Collections.Generic.HashSet[int]]::new()
            continue
        }
        if ($line -match '^@@ -[0-9,]+ \+([0-9]+)(?:,([0-9]+))? @@') {
            $inHeader = $false
            $start = [int]$Matches[1]
            $count = if ($Matches[2]) { [int]$Matches[2] } else { 1 }
            for ($number = $start; $number -lt $start + $count; $number++) { $null = $changed[$path].Add($number) }
        }
    }
    $untracked = @(git -c core.quotePath=false ls-files --others --exclude-standard -- '*.cs')
    if ($LASTEXITCODE) { Stop-Check 'git ls-files failed' }
    foreach ($file in $untracked) {
        if ($file.StartsWith('"')) { Stop-Check "git ls-files names a file it quotes, ${file}: rename it" }
        $changed[$file] = $null
    }

    $options = [Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::new([Microsoft.CodeAnalysis.CSharp.LanguageVersion]::Preview)
    [string[]]$files = @($changed.Keys)
    [Array]::Sort($files, [StringComparer]::Ordinal)
    $problems = foreach ($file in $files) {
        $lines = $changed[$file]
        if ($null -ne $lines -and $lines.Count -eq 0) { continue }
        $text = [string](Get-Content -LiteralPath $file -Raw)
        $tree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($text, $options, $file)
        $errors = @($tree.GetDiagnostics() | Where-Object Severity -EQ ([Microsoft.CodeAnalysis.DiagnosticSeverity]::Error))
        if ($errors) { "Nested calls: $file does not parse, so its arguments were not checked"; continue }
        foreach ($node in $tree.GetRoot().DescendantNodes()) {
            if ($node -isnot [Microsoft.CodeAnalysis.CSharp.Syntax.ArgumentSyntax]) { continue }
            if (-not (Test-Covered $node) -or -not (Test-HoldsCall $node.Expression)) { continue }
            $span = $node.GetLocation().GetLineSpan()
            $first = $span.StartLinePosition.Line + 1
            $last = $span.EndLinePosition.Line + 1
            $touched = $null -eq $lines -or @($first..$last | Where-Object { $lines.Contains($_) }).Count -gt 0
            if (-not $touched) { continue }
            $shown = ($node.ToString() -replace '\s+', ' ').Trim()
            "Nested calls: ${file}:${first}: the argument $shown nests a call; hoist it into a named local"
        }
    }
    if ($problems) { 'Nested calls: FAILED.'; $problems; exit 1 }
}
finally { Pop-Location }

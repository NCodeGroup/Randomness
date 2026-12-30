# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7.6
<#
.SYNOPSIS
    Checks that no C# file of the repository nests a call inside another call's arguments.
.DESCRIPTION
    The template's rule against nesting a call inside another call's arguments (csharp.instructions.md), in every form
    AGENTS.md names, read from each file's syntax tree with the Roslyn parser that PowerShell 7.6 ships, so no package
    or project is needed. An argument of a call, a new X(...) or a new(...) fails when it holds a call or an object
    creation (new X(...), new X { ... }, new(...) or an anonymous new { ... }) anywhere in it, such as in an operand or
    an interpolation hole. nameof(...) is no call. A lambda or an anonymous method is left alone, and so is a query
    expression; so is an argument where no local can be declared, such as a field's initializer or a constructor's
    base(...) call.

    It reads every line of each C# file in the working tree that Git tracks, or neither tracks nor ignores, so a file
    Git ignores, such as one a build generates under obj/, is left alone, and so is a tracked file deleted from the
    working tree.

    Prints nothing when no argument fails; otherwise prints 'Nested calls: FAILED.' and each problem, and exits 1. Also
    fails, saying why, when the folder does not exist or is not the root of a Git repository, a git command fails,
    which it shows with what git printed, git names a file with a quote, which it does for a name that holds a quote or
    a backslash, it finds no C# file to read, or a file does not parse. build/gate.ps1 runs it, after
    build/Test-AssertNestedCalls.ps1, which tests it.
.PARAMETER Root
    The repository root; build/Test-AssertNestedCalls.ps1 points it at a fixture repository.
#>
[CmdletBinding()]
param([string]$Root = (Split-Path -Parent $PSScriptRoot))
$ErrorActionPreference = 'Stop'

# Prints the failure and its reason, and stops the check.
function Stop-Check([string]$Reason) {
    'Nested calls: FAILED.'
    "Nested calls: $Reason"
    exit 1
}

# What git printed to stderr, which 2>&1 merges into its output as error records, on one line: why it failed, in its
# own words.
function Get-GitError([object[]]$Printed) {
    $said = @($Printed | Where-Object { $_ -is [Management.Automation.ErrorRecord] } | ForEach-Object { "$_".Trim() } |
            Where-Object { $_ })
    if ($said) { $said -join ' ' } else { 'git printed nothing to say why' }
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
    if ($Node -is [Microsoft.CodeAnalysis.CSharp.Syntax.BaseObjectCreationExpressionSyntax] -or
        $Node -is [Microsoft.CodeAnalysis.CSharp.Syntax.AnonymousObjectCreationExpressionSyntax]) { return $true }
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
    # git's stderr is merged into what it prints, so a failure can say why in git's own words; its output is the
    # strings among what it printed.
    $printed = @(git rev-parse --show-prefix 2>&1)
    if ($LASTEXITCODE) { Stop-Check "$Root is not the root of a Git repository: $(Get-GitError $printed)" }
    $prefix = $printed | Where-Object { $_ -is [string] }
    if ($prefix) { Stop-Check "$Root is not the root of a Git repository" }

    # Every C# file Git tracks, or neither tracks nor ignores, once each: Git lists a file with a merge conflict once
    # per side.
    $printed = @(git -c core.quotePath=false ls-files --cached --others --exclude-standard -- '*.cs' 2>&1)
    if ($LASTEXITCODE) { Stop-Check "git ls-files failed: $(Get-GitError $printed)" }
    $listed = @($printed | Where-Object { $_ -is [string] })
    $found = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($file in $listed) {
        if ($file.StartsWith('"')) { Stop-Check "git ls-files names a file it quotes, ${file}: rename it" }
        # A tracked file deleted from the working tree has no argument left to check.
        if (Test-Path -LiteralPath $file -PathType Leaf) { $null = $found.Add($file) }
    }

    # No file left to read means a wrong root or pathspec, never a pass.
    if (-not $found.Count) {
        Stop-Check "$Root holds no C# file that Git tracks, or neither tracks nor ignores, so nothing was checked"
    }

    $options = [Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::new([Microsoft.CodeAnalysis.CSharp.LanguageVersion]::Preview)
    [string[]]$files = @($found)
    [Array]::Sort($files, [StringComparer]::Ordinal)
    $problems = foreach ($file in $files) {
        $text = [string](Get-Content -LiteralPath $file -Raw)
        $tree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($text, $options, $file)
        $errors = @($tree.GetDiagnostics() | Where-Object Severity -EQ ([Microsoft.CodeAnalysis.DiagnosticSeverity]::Error))
        if ($errors) { "Nested calls: $file does not parse, so its arguments were not checked"; continue }
        foreach ($node in $tree.GetRoot().DescendantNodes()) {
            if ($node -isnot [Microsoft.CodeAnalysis.CSharp.Syntax.ArgumentSyntax]) { continue }
            if (-not (Test-Covered $node) -or -not (Test-HoldsCall $node.Expression)) { continue }
            $first = $node.GetLocation().GetLineSpan().StartLinePosition.Line + 1
            $shown = ($node.ToString() -replace '\s+', ' ').Trim()
            "Nested calls: ${file}:${first}: the argument $shown nests a call; hoist it into a named local"
        }
    }
    if ($problems) { 'Nested calls: FAILED.'; $problems; exit 1 }
}
finally { Pop-Location }

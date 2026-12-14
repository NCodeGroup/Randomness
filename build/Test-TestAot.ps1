# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7
<#
.SYNOPSIS
    Proves that build/Test-Aot.ps1 passes only when the publish and the published executable both succeed, and names
    the failed stage otherwise.
.DESCRIPTION
    Copies build/Test-Aot.ps1 into a fixture in a temporary folder and runs it with a fake dotnet first on PATH, which
    records its arguments and, as each case asks, fails, writes nothing, or writes a program that exits 0 or non-zero as
    the platform's executable. Prints "Test-TestAot: PASSED" and exits 0 when every case holds, else names each failed
    case and exits 1. Needs no native toolchain, so build/gate.ps1 runs it.
.EXAMPLE
    ./build/Test-TestAot.ps1
#>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$testAot = Join-Path $PSScriptRoot 'Test-Aot.ps1'
$fixture = Join-Path ([IO.Path]::GetTempPath()) "test-testaot-$([guid]::NewGuid().ToString('N'))"
$bin = Join-Path $fixture 'bin'
$fakes = Join-Path $fixture 'fakes'
$extension = if ($IsWindows) { '.exe' } else { '' }
$passing = Join-Path $fakes "passing$extension"
$failing = Join-Path $fakes "failing$extension"
$output = Join-Path $fixture 'artifacts/aot'
$executable = Join-Path $output "NCode.Randomness.AotSmoke$extension"
$project = Join-Path $fixture 'tests/NCode.Randomness.AotSmoke/NCode.Randomness.AotSmoke.csproj'
$publish = "publish $project --configuration Release --output $output --nologo"
$path = $env:PATH
$failures = @()

function Invoke-TestAot([string]$Mode) {
    Set-Content -LiteralPath (Join-Path $fixture 'mode.txt') -Value $Mode
    Remove-Item -LiteralPath (Join-Path $fixture 'calls.txt') -Force -ErrorAction SilentlyContinue
    $lines = @(pwsh -NoProfile -File (Join-Path $fixture 'build/Test-Aot.ps1') 2>&1 | ForEach-Object { "$_" })
    $calls = Join-Path $fixture 'calls.txt'
    [pscustomobject]@{
        ExitCode = $LASTEXITCODE
        Lines    = $lines
        Calls    = @(if (Test-Path -LiteralPath $calls) { Get-Content -LiteralPath $calls })
    }
}

New-Item -ItemType Directory -Path (Join-Path $fixture 'build'), $bin, $fakes | Out-Null
try {
    Copy-Item -LiteralPath $testAot -Destination (Join-Path $fixture 'build/Test-Aot.ps1')
    if ($IsWindows) {
        Copy-Item -LiteralPath (Join-Path ([Environment]::SystemDirectory) 'hostname.exe') -Destination $passing
        Copy-Item -LiteralPath (Join-Path ([Environment]::SystemDirectory) 'where.exe') -Destination $failing
    }
    else {
        Set-Content -LiteralPath $passing -Value "#!/bin/sh`nexit 0"
        Set-Content -LiteralPath $failing -Value "#!/bin/sh`nexit 3"
        chmod +x $passing $failing
    }
    Set-Content -LiteralPath (Join-Path $bin 'dotnet.ps1') -Value @'
$fixture = Split-Path -Parent $PSScriptRoot
Add-Content -LiteralPath (Join-Path $fixture 'calls.txt') -Value ($args -join ' ')
$mode = (Get-Content -Raw -LiteralPath (Join-Path $fixture 'mode.txt')).Trim()
if ($mode -eq 'publish-fails') { exit 1 }
if ($mode -eq 'no-executable') { exit 0 }
$output = $args[[array]::IndexOf($args, '--output') + 1]
$extension = if ($IsWindows) { '.exe' } else { '' }
New-Item -ItemType Directory -Path $output -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $fixture "fakes/$mode$extension") -Destination (Join-Path $output "NCode.Randomness.AotSmoke$extension")
exit 0
'@
    & $failing *> $null
    $failingExit = $LASTEXITCODE
    if (-not $failingExit) { throw 'Test-TestAot: the failing fake exits 0.' }
    $env:PATH = $bin + [IO.Path]::PathSeparator + $path
    $fakeDotnet = Join-Path $bin 'dotnet.ps1'
    $resolvedDotnet = Get-Command -Name dotnet -CommandType ExternalScript, Application | Select-Object -First 1
    if ($resolvedDotnet.Source -ne $fakeDotnet) {
        throw "Test-TestAot: dotnet resolves to $($resolvedDotnet.Source), not the fake $fakeDotnet."
    }

    $noExecutable = "Test-Aot: FAILED: the publish wrote no $executable."
    $cases = @(
        @{ Name = 'A publish and a run that succeed pass after one publish'; Mode = 'passing'; Exit = 0; Line = 'Test-Aot: PASSED'; Calls = $publish },
        @{ Name = "An executable that exits $failingExit fails and names its exit code"; Mode = 'failing'; Exit = 1; Line = "Test-Aot: FAILED: the published smoke application exited with $failingExit." },
        @{ Name = 'A failed publish fails and says so'; Mode = 'publish-fails'; Exit = 1; Line = 'Test-Aot: FAILED: publishing the smoke application with PublishAot failed.' },
        @{ Name = 'A publish that writes no executable fails and names it'; Mode = 'no-executable'; Exit = 1; Line = $noExecutable },
        @{ Name = 'A publish that writes no executable fails over one an earlier run left'; Mode = 'no-executable'; Exit = 1; Line = $noExecutable; Stale = $true }
    )
    foreach ($case in $cases) {
        Remove-Item -LiteralPath $output -Recurse -Force -ErrorAction SilentlyContinue
        if ($case.Stale) {
            New-Item -ItemType Directory -Path $output -Force | Out-Null
            Copy-Item -LiteralPath $passing -Destination $executable
        }
        $result = Invoke-TestAot $case.Mode
        $callsMatch = -not $case.Calls -or ($result.Calls -join '|') -eq $case.Calls
        if ($result.ExitCode -ne $case.Exit -or $result.Lines -cnotcontains $case.Line -or -not $callsMatch) {
            $failures += "$($case.Name): exit $($result.ExitCode), calls $($result.Calls -join '|')`n$($result.Lines -join "`n")"
        }
    }
}
finally {
    $env:PATH = $path
    Remove-Item -LiteralPath $fixture -Recurse -Force
}

if ($failures) {
    foreach ($failure in $failures) { "FAILED: $failure" }
    exit 1
}
'Test-TestAot: PASSED'
exit 0

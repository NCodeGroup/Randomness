# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7
<#
.SYNOPSIS
    Publishes the smoke application with native AOT and runs it, so a trim or AOT warning in any package, or a failure
    at run time under AOT, fails the check.
.DESCRIPTION
    Publishes tests/NCode.Randomness.AotSmoke with PublishAot into artifacts/aot, in Release. Warnings are errors, so
    each trim, AOT or single-file warning for the application or the four packages fails the publish. It then runs the
    published executable, which exits 1 when one result is wrong. Needs the platform's native toolchain: the C++ build
    tools on Windows, clang and zlib1g-dev on Linux. CI's aot job runs it; ADR-1023 records why build/gate.ps1 does not.

    Prints "Test-Aot: PASSED" and exits 0 when the publish and the run succeed, else names the failed stage and exits 1.
.EXAMPLE
    ./build/Test-Aot.ps1
#>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'tests/NCode.Randomness.AotSmoke/NCode.Randomness.AotSmoke.csproj'
$output = Join-Path $root 'artifacts/aot'
$executable = Join-Path $output $(if ($IsWindows) { 'NCode.Randomness.AotSmoke.exe' } else { 'NCode.Randomness.AotSmoke' })

if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output -Recurse -Force }

dotnet publish $project --configuration Release --output $output --nologo
if ($LASTEXITCODE) {
    'Test-Aot: FAILED: publishing the smoke application with PublishAot failed.'
    exit 1
}

if (-not (Test-Path -LiteralPath $executable)) {
    "Test-Aot: FAILED: the publish wrote no $executable."
    exit 1
}

& $executable
if ($LASTEXITCODE) {
    "Test-Aot: FAILED: the published smoke application exited with $LASTEXITCODE."
    exit 1
}

'Test-Aot: PASSED'
exit 0

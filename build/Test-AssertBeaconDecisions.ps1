# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7
<#
.SYNOPSIS
    Tests build/Assert-BeaconDecisions.ps1 against fixture folders, offline.
.DESCRIPTION
    Covers data whose every link shows its record's title; a title that is not the record's; a link whose text shows
    another number than its record's; a link to a record that does not exist; an adr written as the bare number; a
    beacon without an adr; a record whose first line is not its heading; a record whose heading shows another number
    than its file name; a record with CRLF line endings, which passes; no data file; and data with no beacon. Each
    fixture is a folder under the temp path, not a repository, that holds two records and the data. Each case checks
    the exit code and every line the check prints. Exits 1 on the first failed check. build/gate.ps1 runs it before
    the check.
#>
$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot 'Assert-BeaconDecisions.ps1'
$utf8 = [Text.UTF8Encoding]::new($false)
$dataPath = 'docs/site/_components/data/beacons.json'
$web = 'https://github.com/NCodeGroup/Randomness/blob/main/docs/decisions'
$first = '1003-curby-pulses-are-checked.md'
$second = '1010-drand-rounds-are-checked.md'

# A beacon of the data, with its adr, or with none when $Adr is $null.
function Beacon([string]$Id, [AllowNull()][string]$Adr) {
    $beacon = [ordered]@{ id = $Id }
    if ($null -ne $Adr) { $beacon.adr = $Adr }
    $beacon
}

# $Beacons is the data's beacons, or $null for no data file. The fixture holds the record $first, titled
# 'CURBy pulses are checked', and the record $second, whose first line is $SecondHeading and whose every line ends
# with $SecondLineEnding.
function Invoke-Case {
    param(
        [string]$Name,
        [Collections.IDictionary[]]$Beacons,
        [string[]]$Problems = @(),
        [string]$SecondHeading = '# 1010. drand rounds are checked',
        [string]$SecondLineEnding = "`n"
    )
    $root = Join-Path ([IO.Path]::GetTempPath()) "beacon-decisions-test-$([guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory -Path (Join-Path $root 'docs/decisions') -Force | Out-Null
    try {
        [IO.File]::WriteAllText((Join-Path $root "docs/decisions/$first"), "# 1003. CURBy pulses are checked`n`nText.`n", $utf8)
        [IO.File]::WriteAllText((Join-Path $root "docs/decisions/$second"), (@($SecondHeading, '', 'Text.', '') -join $SecondLineEnding), $utf8)
        if ($null -ne $Beacons) {
            $data = Join-Path $root $dataPath
            New-Item -ItemType Directory -Path (Split-Path -Parent $data) -Force | Out-Null
            $json = [ordered]@{ beacons = @($Beacons) } | ConvertTo-Json -Depth 5
            [IO.File]::WriteAllText($data, "$json`n", $utf8)
        }

        # A child pwsh, as build/Test-AssertApiMap.ps1 runs its check: the check's exit, a throw and its preferences
        # stay out of this session, and its exit code is the process's. Only its output is compared: what it writes to
        # stderr is shown when a case fails.
        $stderr = [Collections.Generic.List[string]]::new()
        $printed = @(pwsh -NoProfile -NonInteractive -File $script -Root $root 2>&1 | ForEach-Object {
                if ($_ -is [Management.Automation.ErrorRecord]) { $stderr.Add("$_") } else { "$_" }
            })

        $code = $LASTEXITCODE
        $shown = if ($stderr.Count) { "`nstderr:`n$($stderr -join "`n")" } else { '' }
        $expectedCode = if ($Problems) { 1 } else { 0 }
        if ($code -ne $expectedCode) { throw "exited $code instead of $expectedCode$shown" }
        $expected = if ($Problems) { @('Beacon decisions: FAILED.') + $Problems } else { @() }
        if (($printed -join "`n") -cne ($expected -join "`n")) { throw "printed:`n$($printed -join "`n")$shown" }
    }
    catch { Write-Host "FAILED: $Name`n$_"; exit 1 }
    finally { Remove-Item -LiteralPath $root -Recurse -Force }
    Write-Host "ok: $Name"
}

$curby = Beacon 'curby' "[ADR-1003: CURBy pulses are checked]($web/$first)"
$drand = Beacon 'drand' "[ADR-1010: drand rounds are checked]($web/$second)"
Invoke-Case 'every link shows its record''s title' -Beacons $curby, $drand
Invoke-Case 'a title that is not the record''s' -Beacons $curby, (Beacon 'drand' "[ADR-1010: drand rounds are verified]($web/$second)") `
    -Problems "Beacon decisions: beacon drand shows 'drand rounds are verified', but docs/decisions/$second is titled 'drand rounds are checked'"
Invoke-Case 'a number that is not the record''s' -Beacons $curby, (Beacon 'drand' "[ADR-1003: drand rounds are checked]($web/$second)") `
    -Problems "Beacon decisions: beacon drand shows ADR-1003 for docs/decisions/$second"
Invoke-Case 'a record that does not exist' -Beacons $curby, (Beacon 'nist' "[ADR-1009: NIST pulses are checked]($web/1009-nist-pulses-are-checked.md)") `
    -Problems 'Beacon decisions: beacon nist links docs/decisions/1009-nist-pulses-are-checked.md, which does not exist'
Invoke-Case 'the bare number' -Beacons (Beacon 'curby' "[ADR-1003]($web/$first)"), $drand `
    -Problems "Beacon decisions: beacon curby has no adr written [ADR-<number>: <title>](<the record's URL on main>)"
Invoke-Case 'a beacon without an adr' -Beacons $curby, (Beacon 'drand' $null) `
    -Problems "Beacon decisions: beacon drand has no adr written [ADR-<number>: <title>](<the record's URL on main>)"
Invoke-Case 'a record without its heading' -Beacons $curby, $drand -SecondHeading 'drand rounds are checked' `
    -Problems "Beacon decisions: docs/decisions/$second does not start with its heading, '# 1010. <title>'"
Invoke-Case 'a heading with another number than its record''s' -Beacons $curby, $drand -SecondHeading '# 1011. drand rounds are checked' `
    -Problems "Beacon decisions: docs/decisions/$second does not start with its heading, '# 1010. <title>'"
Invoke-Case 'a record with CRLF line endings' -Beacons $curby, $drand -SecondLineEnding "`r`n"
Invoke-Case 'no data file' -Beacons $null -Problems "Beacon decisions: $dataPath does not exist"
Invoke-Case 'no beacon' -Beacons @() -Problems "Beacon decisions: $dataPath holds no beacon"
# Every case passed. The last one left the check's exit code, 1, in $LASTEXITCODE, which a caller may read.
exit 0

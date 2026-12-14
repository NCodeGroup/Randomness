# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7
<#
.SYNOPSIS
    Checks that each beacon's decision link in the beacon matrix's data shows its decision record's title.
.DESCRIPTION
    The matrix on /reference/beacons/ draws docs/site/_components/data/beacons.json with BeaconMatrix.astro. Each
    beacon's adr is a link to its decision record that shows the record's number and title, as the pages' Related
    lists do: [ADR-<number>: <title>](https://github.com/NCodeGroup/Randomness/blob/main/docs/decisions/<record>).
    The title is the one on the record's first line, # <number>. <title>, compared as an ordinal string.

    Reports, in this order: the data file is missing, or holds no beacon, which stops the check; then, for each beacon
    in file order, the first of these that holds: its adr is missing or not such a link; the link's text shows another
    number than the record's file name; the record does not exist; the record's first line is not its heading with
    its own number; the link's title is not the record's. Prints nothing when none holds; otherwise prints
    'Beacon decisions: FAILED.' and each problem, and exits 1. build/gate.ps1 runs it, after
    build/Test-AssertBeaconDecisions.ps1, which tests it.
.PARAMETER Root
    The repository root; build/Test-AssertBeaconDecisions.ps1 points it at a fixture folder.
#>
[CmdletBinding()]
param([string]$Root = (Split-Path -Parent $PSScriptRoot))
$ErrorActionPreference = 'Stop'
# A link to a record on the default branch, its text the record's number and title.
$link = '^\[ADR-(?<shown>[0-9]+): (?<title>[^\]]+)\]\(https://github\.com/NCodeGroup/Randomness/blob/main/docs/decisions/(?<file>(?<number>[0-9]{4})-[a-z0-9-]+\.md)\)\z'
Push-Location -LiteralPath $Root
try {
    $dataPath = 'docs/site/_components/data/beacons.json'
    if (-not (Test-Path -LiteralPath $dataPath -PathType Leaf)) {
        'Beacon decisions: FAILED.'
        "Beacon decisions: $dataPath does not exist"
        exit 1
    }
    $data = Get-Content -LiteralPath $dataPath -Raw | ConvertFrom-Json -AsHashtable
    $beacons = @($data['beacons'] | Where-Object { $_ -is [Collections.IDictionary] })
    # A misread file yields no beacon, and a matrix checked against nothing would pass.
    if ($beacons.Count -eq 0) {
        'Beacon decisions: FAILED.'
        "Beacon decisions: $dataPath holds no beacon"
        exit 1
    }
    $problems = foreach ($beacon in $beacons) {
        $id = $beacon['id']
        $adr = $beacon['adr']
        $match = if ($adr -is [string]) { [regex]::Match($adr, $link) } else { $null }
        if (-not $match -or -not $match.Success) {
            "Beacon decisions: beacon $id has no adr written [ADR-<number>: <title>](<the record's URL on main>)"
            continue
        }
        $number = $match.Groups['number'].Value
        $shown = $match.Groups['shown'].Value
        $file = "docs/decisions/$($match.Groups['file'].Value)"
        if ($shown -cne $number) {
            "Beacon decisions: beacon $id shows ADR-$shown for $file"
            continue
        }
        if (-not (Test-Path -LiteralPath $file -PathType Leaf)) {
            "Beacon decisions: beacon $id links $file, which does not exist"
            continue
        }
        $heading = [regex]::Match([string](Get-Content -LiteralPath $file -TotalCount 1), '^# ([0-9]+)\. (\S.*)\z')
        if (-not $heading.Success -or $heading.Groups[1].Value -cne $number) {
            "Beacon decisions: $file does not start with its heading, '# $number. <title>'"
            continue
        }
        $title = $heading.Groups[2].Value.Trim()
        if ($match.Groups['title'].Value -cne $title) {
            "Beacon decisions: beacon $id shows '$($match.Groups['title'].Value)', but $file is titled '$title'"
        }
    }
    if ($problems) { 'Beacon decisions: FAILED.'; $problems; exit 1 }
}
finally { Pop-Location }

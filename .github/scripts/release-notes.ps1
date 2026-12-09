<#
.SYNOPSIS
Drafts a release's notes from the Conventional Commits on main since the previous v* tag.

.DESCRIPTION
Lists feat commits under "What's new" and fix commits under "Fixed", oldest first. Every other type (ci, build,
docs, refactor, test, chore...) is left out, since it doesn't change what the user gets. Commits marked breaking
(feat!: or a BREAKING CHANGE footer) are also listed under "Breaking changes". The notes are a draft: the Release
workflow puts them in a draft release, to be reworded before it is published.

.EXAMPLE
./.github/scripts/release-notes.ps1 -Tag v1.1.0 -OutFile notes.md
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Tag,
    [Parameter(Mandatory)] [string] $OutFile
)

$ErrorActionPreference = 'Stop'
# git writes UTF-8; without this PowerShell decodes it with the console's code page and mangles "—" and the like.
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)

$version = $Tag -replace '^v', ''

# The previous release tag reachable from this one; none for the first release.
# git fails when there is none; Windows PowerShell would turn its stderr into a terminating error under Stop.
$ErrorActionPreference = 'Continue'
$previous = git describe --tags --abbrev=0 --match 'v*' "$Tag^" 2>$null
if ($LASTEXITCODE -ne 0) { $previous = $null }
$ErrorActionPreference = 'Stop'
$range = if ($previous) { "$previous..$Tag" } else { $Tag }

# main has a linear history of squash merges, one commit per pull request. %x1f and %x1e separate the fields and
# the commits, so a body may hold any text.
$log = git log --first-parent --reverse --format='%s%x1f%b%x1e' $range
if ($LASTEXITCODE -ne 0) { throw "git log $range failed." }

$features = [System.Collections.Generic.List[string]]::new()
$fixes = [System.Collections.Generic.List[string]]::new()
$breaking = [System.Collections.Generic.List[string]]::new()

foreach ($commit in (($log -join "`n") -split [char]0x1e)) {
    $subject, $body = $commit.Trim() -split [char]0x1f, 2
    if ($subject -notmatch '^(?<type>feat|fix)(\([^)]*\))?(?<bang>!)?:\s*(?<text>.+)$') { continue }
    $type = $Matches.type
    $isBreaking = $Matches.bang -or $body -match '(?m)^BREAKING[ -]CHANGE:'

    $text = $Matches.text.Trim()
    $line = '- ' + $text.Substring(0, 1).ToUpperInvariant() + $text.Substring(1)

    if ($type -eq 'feat') { $features.Add($line) } else { $fixes.Add($line) }
    if ($isBreaking) { $breaking.Add($line) }
}

$upgrade = if ($previous) { "It upgrades $($previous -replace '^v', '') in place and keeps your settings." } else { '' }

$notes = [System.Text.StringBuilder]::new()
[void]$notes.AppendLine('TODO: one line on what this release is about.')
[void]$notes.AppendLine()
[void]$notes.AppendLine('## Install')
[void]$notes.AppendLine()
[void]$notes.AppendLine(("Download ``HardwareMeter-$version-setup.exe`` below and run it. It needs Windows 10 2004 or later " +
    "(x64) and administrator rights; .NET doesn't need to be installed. $upgrade").TrimEnd())

foreach ($section in @(
        @{ Title = 'Breaking changes'; Lines = $breaking },
        @{ Title = "What's new"; Lines = $features },
        @{ Title = 'Fixed'; Lines = $fixes })) {
    if ($section.Lines.Count -eq 0) { continue }
    [void]$notes.AppendLine()
    [void]$notes.AppendLine("## $($section.Title)")
    [void]$notes.AppendLine()
    foreach ($line in $section.Lines) { [void]$notes.AppendLine($line) }
}

if ($previous) {
    [void]$notes.AppendLine()
    [void]$notes.AppendLine("**Full changes:** https://github.com/$env:GITHUB_REPOSITORY/compare/$previous...$Tag")
}

# UTF-8 without a byte order mark, in both Windows PowerShell and PowerShell 7.
[System.IO.File]::WriteAllText($OutFile, $notes.ToString(), [System.Text.UTF8Encoding]::new($false))

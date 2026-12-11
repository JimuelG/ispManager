<#
.SYNOPSIS
    Checks that the IspManager development tools are installed and usable.
.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\tools\Verify-DevTools.ps1
#>
[CmdletBinding()]
param()

$results = New-Object System.Collections.Generic.List[object]

function Add-Result {
    param([string]$Tool, [bool]$Ok, [string]$Detail)
    $results.Add([pscustomobject]@{
        Tool   = $Tool
        Status = $(if ($Ok) { 'OK' } else { 'FIX' })
        Detail = $Detail
    })
}

function Invoke-Tool {
    # Returns the tool's output as one string, or $null if the tool is missing or exits with an error.
    param([string]$Command, [string[]]$Arguments)
    if (-not (Get-Command $Command -ErrorAction SilentlyContinue)) { return $null }
    $output = & $Command @Arguments 2>&1 | Out-String
    if ($LASTEXITCODE -ne 0) { return $null }
    return $output.Trim()
}

# 1. Visual Studio 2026 (major version 18 or later) with the .NET desktop development workload.
#    -prerelease also finds Insiders installs; the Detail column says so when that is what was found.
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$vs = $null
if (Test-Path $vswhere) {
    $json = & $vswhere -all -prerelease -products * -requires Microsoft.VisualStudio.Workload.ManagedDesktop -format json | Out-String
    if ($json.Trim()) {
        # Parentheses make Windows PowerShell 5.1 send the JSON array's items down the pipeline one by one.
        $vs = ($json | ConvertFrom-Json) |
            Where-Object { $_.installationVersion -and ([version]$_.installationVersion).Major -ge 18 } |
            Sort-Object { [version]$_.installationVersion } -Descending |
            Select-Object -First 1
    }
}
$vsDetail = 'Install VS 2026 with the ".NET desktop development" workload'
if ($vs) {
    $channel = $(if ($vs.isPrerelease) { ' (Insiders/preview channel)' } else { '' })
    $vsDetail = "$($vs.displayName) $($vs.installationVersion)$channel"
}
Add-Result 'Visual Studio 2026 + .NET desktop' ([bool]$vs) $vsDetail

# 2. .NET 10 SDK
$sdks = Invoke-Tool 'dotnet' @('--list-sdks')
$net10 = $(if ($sdks) { $sdks -split "`r?`n" | Where-Object { $_ -match '^10\.' } | Select-Object -Last 1 })
Add-Result '.NET 10 SDK' ([bool]$net10) $(if ($net10) { $net10 } else { 'winget install --id Microsoft.DotNet.SDK.10 --exact' })

# 3. dotnet-ef pinned to major version 10
$ef = Invoke-Tool 'dotnet' @('ef', '--version')
$efVersion = $(if ($ef) { $ef -split "`r?`n" | Where-Object { $_ -match '^\d+\.\d+' } | Select-Object -Last 1 })
$efOk = [bool]($efVersion -and $efVersion -match '^10\.')
Add-Result 'dotnet-ef 10.x' $efOk $(if ($efVersion) { $efVersion } else { 'dotnet tool install --global dotnet-ef --version "10.*"' })

# 4. Git (the commit identity is set per repository, not globally)
$git = Invoke-Tool 'git' @('--version')
Add-Result 'Git' ([bool]$git) $(if ($git) { $git } else { 'winget install --id Git.Git --exact' })

# 5. PostgreSQL client tools (psql) version 17 or later
$psql = Invoke-Tool 'psql' @('--version')
$pgMajor = 0
if ($psql -and $psql -match 'PostgreSQL\)\s+(\d+)') { $pgMajor = [int]$Matches[1] }
Add-Result 'psql 17+ on PATH' ($pgMajor -ge 17) $(if ($psql) { $psql } else { 'Add C:\Program Files\PostgreSQL\17\bin to PATH' })

# 6. PostgreSQL Windows service running
$svc = Get-Service -Name 'postgresql*' -ErrorAction SilentlyContinue | Select-Object -First 1
$svcOk = [bool]($svc -and $svc.Status -eq 'Running')
Add-Result 'PostgreSQL service running' $svcOk $(if ($svc) { "$($svc.Name): $($svc.Status)" } else { 'No postgresql* service found' })

# 7. pgAdmin 4 (bundled with PostgreSQL or installed on its own)
$pgAdminOk = (Test-Path "$env:ProgramFiles\PostgreSQL\*\pgAdmin 4\runtime\pgAdmin4.exe") -or
             (Test-Path "$env:ProgramFiles\pgAdmin 4\runtime\pgAdmin4.exe")
Add-Result 'pgAdmin 4' $pgAdminOk $(if ($pgAdminOk) { 'Installed' } else { 'Re-run the PostgreSQL installer and tick pgAdmin 4' })

$results | Format-Table -AutoSize -Wrap

$failed = @($results | Where-Object Status -ne 'OK').Count
if ($failed -gt 0) {
    Write-Host "$failed item(s) need attention." -ForegroundColor Yellow
    exit 1
}
Write-Host 'All tools are ready.' -ForegroundColor Green
# === SPLA NuGet Pack (Embeddable Engine) ===
# PowerShell 5.1 compatible.
# Discovers every project under src/ that explicitly opts in with <IsPackable>true</IsPackable>
# and packs them into -OutputDir (default: C:\GitKOE\local\nuget) for local consumption via
# <PackageReference> before publishing to NuGet.org.
param(
    [string] $OutputDir = 'C:\GitKOE\local\nuget',
    [string] $Configuration = 'Release',
    [string] $VersionBuild = '',
    [string] $VersionSuffix = '',
    [switch] $ClearCache,
    [switch] $NoBuild
)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$sw = [System.Diagnostics.Stopwatch]::StartNew()

function Fail($msg) { Write-Host "ERROR: $msg" -ForegroundColor Red; exit 1 }

$propsPath = Join-Path $PSScriptRoot 'Directory.Build.props'
if (-not (Test-Path -LiteralPath $propsPath)) { Fail "Missing $propsPath" }
[xml] $propsXml = Get-Content -LiteralPath $propsPath -Raw
$pg = $propsXml.Project.PropertyGroup | Select-Object -First 1

$major = $pg.VersionMajor
$minor = $pg.VersionMinor
$buildText = if ($pg.VersionBuild -is [System.Xml.XmlElement]) { $pg.VersionBuild.InnerText } else { [string]$pg.VersionBuild }
$build = if ($VersionBuild) { $VersionBuild } else { $buildText.Trim() }
if (-not $major -or -not $minor -or -not $build) { Fail 'Could not resolve version parts from Directory.Build.props.' }

$versionPrefix = "$major.$minor.$build"
$fullVersion = if ($VersionSuffix) { "$versionPrefix-$VersionSuffix" } else { $versionPrefix }

# Discover packable projects directly from csproj opt-in so there is one source of truth.
$packableProjects = @(
    Get-ChildItem -Path (Join-Path $PSScriptRoot 'src') -Recurse -Filter '*.csproj' |
    Where-Object {
        [xml] $projXml = Get-Content -LiteralPath $_.FullName -Raw
        $isPackableNodes = @($projXml.Project.PropertyGroup | ForEach-Object { $_.IsPackable } | Where-Object { $_ })
        $isPackableNodes -contains 'true'
    } |
    Sort-Object FullName
)

if ($packableProjects.Count -eq 0) {
    Fail 'No projects with <IsPackable>true</IsPackable> found under src/.'
}

New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
$resolvedOutput = (Resolve-Path -LiteralPath $OutputDir).Path

Write-Host "=== SPLA NuGet Pack ($Configuration, version $fullVersion) ===" -ForegroundColor Cyan
Write-Host "Output feed: $resolvedOutput"
Write-Host "Packable projects ($($packableProjects.Count)):"
foreach ($p in $packableProjects) {
    Write-Host "  - $($p.BaseName)"
}

$msbuildArgs = @()
if ($VersionBuild) { $msbuildArgs += "-p:VersionBuild=$VersionBuild" }
if ($VersionSuffix) { $msbuildArgs += "-p:VersionSuffix=$VersionSuffix" }
if ($NoBuild) { $msbuildArgs += '--no-build' }

# Remove stale artifacts for this exact version so an updated build replaces them cleanly.
foreach ($p in $packableProjects) {
    foreach ($ext in '.nupkg', '.snupkg') {
        $existing = Join-Path $resolvedOutput "$($p.BaseName).$fullVersion$ext"
        if (Test-Path -LiteralPath $existing) {
            Remove-Item -LiteralPath $existing -Force
        }
    }
}

foreach ($p in $packableProjects) {
    Write-Host "Packing $($p.BaseName)..." -ForegroundColor Yellow
    $packArgs = @('pack', $p.FullName, '-c', $Configuration, '-o', $resolvedOutput, '--nologo') + $msbuildArgs
    dotnet @packArgs
    if ($LASTEXITCODE -ne 0) { Fail "dotnet pack failed for $($p.BaseName)." }
}

if ($ClearCache) {
    $localsLine = (& dotnet nuget locals global-packages --list 2>$null | Out-String).Trim()
    if ($localsLine -match 'global-packages:\s*(.+)$') {
        $globalCache = $Matches[1].Trim()
        if (Test-Path -LiteralPath $globalCache) {
            Write-Host "Clearing global-packages cache entries for version $fullVersion..."
            foreach ($p in $packableProjects) {
                $pkgDir = Join-Path $globalCache (Join-Path $p.BaseName.ToLowerInvariant() $fullVersion)
                if (Test-Path -LiteralPath $pkgDir) {
                    Remove-Item -LiteralPath $pkgDir -Recurse -Force
                    Write-Host "  cleared $pkgDir"
                }
            }
        }
    }
}

$sw.Stop()
Write-Host ("=== Packed {0} package(s) in {1:mm\:ss} ===" -f $packableProjects.Count, $sw.Elapsed) -ForegroundColor Green
Get-ChildItem -Path $resolvedOutput -Filter "*.$fullVersion.nupkg" | Sort-Object Name | Format-Table Name, Length -AutoSize

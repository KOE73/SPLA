# === SPLA Publish All ===
# PowerShell 5.1 compatible. Strategy:
#   1. one solution build (MSBuild parallelizes internally, no obj/ races),
#   2. plugin publishes reuse the solution build and run in parallel jobs,
#      each writing to its own folder,
#   3. UI/CLI publish sequentially into the shared .publish/work. Their single-file
#      publishes require RID-specific outputs that the solution build does not produce.
param(
    # CI run number, becomes the last part of the product version (0.2.<n>). Left empty when run
    # by hand — PublishAll.cmd passes no arguments at all — and the build then falls back to 0
    # via Directory.Build.props, same as any other local build.
    [string] $VersionBuild = ''
)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$sw = [System.Diagnostics.Stopwatch]::StartNew()

$versionArgs = @()
if ($VersionBuild) { $versionArgs += "-p:VersionBuild=$VersionBuild" }

function Fail($msg) { Write-Host "ERROR: $msg" -ForegroundColor Red; exit 1 }

Write-Host '=== SPLA Publish All ===' -ForegroundColor Cyan

. "$PSScriptRoot\EnsureNodeJs.ps1"
. "$PSScriptRoot\CopySkills.ps1"

$publishDir = Join-Path $PSScriptRoot '.publish\work'
Write-Host 'Stopping running processes from this publish folder...'
# Stop the UI first, so it cannot start another CLI while the folder is being cleaned.
foreach ($name in 'SPLA.UI.Avalonia', 'SPLA.CLI') {
    $exePath = Join-Path $publishDir "$name.exe"
    $processes = Get-Process -Name $name -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exePath }
    foreach ($process in $processes) {
        try {
            Stop-Process -InputObject $process -Force -ErrorAction Stop
        } catch {
            if (-not $process.HasExited) { throw }
        }
        if (-not $process.WaitForExit(10000)) {
            Fail "Timed out waiting for $exePath (PID $($process.Id)) to exit."
        }
    }
}

Write-Host 'Cleaning publish folder...'
for ($attempt = 1; (Test-Path -LiteralPath $publishDir); $attempt++) {
    try {
        Remove-Item -LiteralPath $publishDir -Recurse -Force
        break
    } catch [System.IO.IOException], [System.UnauthorizedAccessException] {
        # Windows may still be releasing file handles after the processes exit.
        if ($attempt -eq 5) {
            Fail "Could not clean '$publishDir'. Check for open handles or insufficient permissions. $($_.Exception.Message)"
        }
        Start-Sleep -Milliseconds 500
    }
}
New-Item -ItemType Directory -Force $publishDir | Out-Null

Write-Host 'Rebuilding web client (Vue) so UI and CLI embed the fresh bundle...'
$webDir = Join-Path $PSScriptRoot 'web'
if (Test-Path "$webDir\dist") { Remove-Item "$webDir\dist" -Recurse -Force }
# Unconditionally, not "only when node_modules is missing". That condition is true exactly once per
# checkout, so a dependency added after someone's first install never reaches them: the build then
# fails naming a package that IS in package.json, and the only cure is knowing to run npm install by
# hand. A publish is not the place to save the couple of seconds this costs when nothing changed.
#
# A real Push-Location, not --prefix. Confirmed by direct test (npx npm@10.9.8, run twice: once
# with --prefix and an absolute path, once with a plain cd): on npm 10.9.8 -- the version the
# GitHub-hosted runner's actions/setup-node installs for Node 22 -- `--prefix <dir> install` still
# reads package.json from the process's CWD, not from the prefix directory. npm 11.9.0 (this
# machine's default) does not have that behavior, which is why the earlier --prefix fix "worked"
# locally and still failed in CI. Changing the actual working directory has no such version
# dependency to get wrong.
Push-Location $webDir
try {
    npm install
    if ($LASTEXITCODE -ne 0) { Fail 'npm install failed.' }

    npm run build
    if ($LASTEXITCODE -ne 0) { Fail 'web client build failed.' }
}
finally {
    Pop-Location
}

Write-Host 'Building solution (Release, single pass)...'
dotnet build SPLA.slnx -c Release --nologo @versionArgs
if ($LASTEXITCODE -ne 0) { Fail 'solution build failed.' }

# Plugin name -> project path + extra payload copied next to the dll.
$plugins = @(
    @{ Name = 'network';            Proj = 'src/plugins/SPLA.Plugins.Network/SPLA.Plugins.Network.csproj';
       Extras = @(@{ From = 'src\plugins\SPLA.Skills.Network\skills'; To = 'skills' }) }
    @{ Name = 'test';               Proj = 'src/plugins/SPLA.Plugins.Test/SPLA.Plugins.Test.csproj' }
    @{ Name = 'onec';               Proj = 'src/plugins/SPLA.Plugins.OneC/SPLA.Plugins.OneC.csproj' }
    @{ Name = 'sql';                Proj = 'src/plugins/SPLA.Plugins.Sql/SPLA.Plugins.Sql.csproj' }
    @{ Name = 'documents';          Proj = 'src/plugins/SPLA.Plugins.Documents/SPLA.Plugins.Documents.csproj';
       Extras = @(@{ From = 'src\plugins\SPLA.Skills.Documents\skills'; To = 'skills' }) }
    @{ Name = 'pdf';                Proj = 'src/plugins/SPLA.Plugins.Pdf/SPLA.Plugins.Pdf.csproj' }
    @{ Name = 'roslyn';             Proj = 'src/plugins/SPLA.Plugins.Roslyn/SPLA.Plugins.Roslyn.csproj' }
    @{ Name = 'browser';            Proj = 'src/plugins/SPLA.Plugins.Browser/SPLA.Plugins.Browser.csproj' }
    @{ Name = 'ssh';                Proj = 'src/plugins/SPLA.Plugins.Ssh/SPLA.Plugins.Ssh.csproj' }
    @{ Name = 'android';            Proj = 'src/plugins/SPLA.Plugins.Android/SPLA.Plugins.Android.csproj' }
    @{ Name = 'geometry';           Proj = 'src/plugins/SPLA.Plugins.Geometry/SPLA.Plugins.Geometry.csproj';
       Extras = @(@{ From = 'src\plugins\SPLA.Skills.Geometry\skills'; To = 'skills' }) }
    @{ Name = 'browser_screencast'; Proj = 'src/plugins/SPLA.Plugins.Browser.Screencast/SPLA.Plugins.Browser.Screencast.csproj' }
)

Write-Host "Publishing $($plugins.Count) plugins in parallel..."
$jobs = foreach ($p in $plugins) {
    Start-Job -Name $p.Name -ArgumentList $PSScriptRoot, $p, $versionArgs -ScriptBlock {
        param($root, $p, $versionArgs)
        Set-Location $root
        $out = ".publish/work/plugins/$($p.Name)"
        $publishArguments = @('publish', $p.Proj, '-c', 'Release', '-o', $out, '--nologo', '-v', 'q', '--no-build') + $versionArgs
        dotnet @publishArguments 2>&1 | Out-String | Write-Output
        if ($LASTEXITCODE -ne 0) { throw "publish failed for $($p.Name)" }
        $metaDir = Split-Path $p.Proj -Parent
        Copy-Item (Join-Path $metaDir 'meta.yaml') $out -Force
        # Plugins may pin a runtime manifest next to their dll (android: runtime-manifest.json with
        # the pinned component URLs and SHA-256). Copy it when the project ships one.
        $runtimeManifest = Join-Path $metaDir 'runtime-manifest.json'
        if (Test-Path $runtimeManifest) { Copy-Item $runtimeManifest $out -Force }

        # Skill trees go through the shared helper — one definition of what a skills folder is.
        # Jobs run in their own runspace, so it has to be dot-sourced again here.
        . (Join-Path $root 'CopySkills.ps1')
        foreach ($e in @($p.Extras)) {
            if ($e) { Copy-Skills -From $e.From -To (Join-Path $out $e.To) | Out-Null }
        }
        "plugin $($p.Name): OK"
    }
}

# Apps publish while plugin jobs run: they write to the shared root, plugins to their own subfolders.
Write-Host 'Publishing SPLA.UI.Avalonia (SingleFile profile)...'
dotnet publish src/apps/SPLA.UI.Avalonia/SPLA.UI.Avalonia.csproj -p:PublishProfile=SingleFile -c Release -o .publish/work --nologo @versionArgs
if ($LASTEXITCODE -ne 0) { Fail 'UI publish failed.' }

# Same SingleFile profile shape as the UI, and for the same reason: the UI spawns this exe as its
# service child, so the two must have the same runtime requirements. A self-contained shell over a
# framework-dependent child means the window opens on a machine without the runtime and nothing behind
# it works.
Write-Host 'Publishing SPLA.CLI (SingleFile profile)...'
dotnet publish src/apps/SPLA.CLI/SPLA.CLI.csproj -p:PublishProfile=SingleFile -c Release -o .publish/work --nologo @versionArgs
if ($LASTEXITCODE -ne 0) { Fail 'CLI publish failed.' }

Write-Host 'Waiting for plugin jobs...'
$failed = @()
foreach ($j in $jobs) {
    try {
        Receive-Job -Job $j -Wait -ErrorAction Stop | ForEach-Object { Write-Host "  $_" }
    } catch {
        Write-Host "  plugin $($j.Name): FAILED -- $_" -ForegroundColor Red
        $failed += $j.Name
    }
    Remove-Job -Job $j -Force
}
if ($failed.Count -gt 0) { Fail ("plugin publish failed: " + ($failed -join ', ')) }

# Skills that ship with the product, laid out beside plugins/ where the runtime looks for them
# (SkillSourceRegistry appends <install>/skills as the lowest-priority source, so a project's own
# skills/ folder overrides a shipped skill by reusing its id).
Write-Host 'Copying shipped skills...'
$skillCount = Copy-Skills -From 'skills' -To '.publish\work\skills' -Clean
Write-Host "  $skillCount skill file(s)"

Write-Host 'Cleaning debug and documentation artifacts...'
Get-ChildItem .publish\work -Recurse -Include *.pdb, *.xml | Remove-Item -Force

# Stamped so the running build can tell the client which branch it was published from (ClientConnection
# reads this next to the exe and puts it on the welcome frame) — and so registration below always points
# Explorer at whichever folder was built last, not whichever was built first.
# Best-effort, and it has to stay that way: git is not needed to BUILD anything here, so a publish
# must not die because it is missing from PATH or because this tree is not a repository (an extracted
# zip, a copied folder). The reader already treats a missing branch.txt as a dev build and shows no
# banner — see SystemOps.ReadBuildBranch — so saying nothing is a state it understands.
$branch = ''
if (Get-Command git -ErrorAction SilentlyContinue) {
    $branch = (& git rev-parse --abbrev-ref HEAD 2>$null | Out-String).Trim()
    if ($LASTEXITCODE -ne 0) { $branch = '' }
}

if ($branch) {
    Set-Content -Path '.publish\work\branch.txt' -Value $branch -NoNewline
    Write-Host "Branch stamp: $branch"
}
else {
    Write-Host '  (no branch stamp: git unavailable or not a repository)' -ForegroundColor Yellow
    # Clear git's exit code so a failure we deliberately ignored cannot be read as the next step's.
    $global:LASTEXITCODE = 0
}

Write-Host 'Registering .spla file association to this build...'
& '.publish\work\SPLA.CLI.exe' system register-association
if ($LASTEXITCODE -ne 0) { Write-Host '  (non-fatal: association not registered)' -ForegroundColor Yellow }

Write-Host 'Creating ZIP package...'
if (Test-Path .publish\zip) { Remove-Item .publish\zip -Recurse -Force }
New-Item -ItemType Directory -Force .publish\zip | Out-Null
Compress-Archive -Path '.publish\work\*' -DestinationPath '.publish\zip\SPLA.zip' -Force

$sw.Stop()
Write-Host ("=== Publish Complete in {0:mm\:ss} ===" -f $sw.Elapsed) -ForegroundColor Green
Get-ChildItem .publish\work | Format-Table Name, Length -AutoSize
Write-Host 'ZIP package:'
Get-ChildItem .publish\zip

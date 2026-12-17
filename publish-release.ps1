param(
    [Parameter(Mandatory = $true)]
    [string]$Version,
    [switch]$SkipBuild,
    [switch]$SkipPush
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

if ($Version -notmatch '^v?\d+\.\d+\.\d+$') {
    throw "Use a version like 1.0.1 or v1.0.1."
}
if (-not $Version.StartsWith("v")) { $Version = "v$Version" }

if (-not (Test-Path (Join-Path $root ".git"))) {
    throw "This folder is not a git repository yet. Run git init first."
}
$remote = git remote get-url origin 2>$null
if (-not $remote) {
    throw "No 'origin' remote. Create a GitHub repository, then run: git remote add origin https://github.com/<user>/<repo>.git"
}
if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
    throw "GitHub CLI (gh) is not installed. Install it from https://cli.github.com/"
}

if (-not $SkipBuild) {
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root "installer\build.ps1")
    if ($LASTEXITCODE -ne 0) { throw "Build failed." }
}

$setup = Join-Path $root "FreedomPheonixSetup.exe"
if (-not (Test-Path $setup)) {
    throw "FreedomPheonixSetup.exe was not found. Run the build first."
}

$hash = (Get-FileHash $setup -Algorithm SHA256).Hash.ToLowerInvariant()
$notes = Join-Path $env:TEMP "freedompheonix-release-notes.md"
@"
FreedomPheonix $Version

Download FreedomPheonixSetup.exe below and run it. Your plugins, settings and login data stay in place.

SHA-256: $hash
"@ | Set-Content -Path $notes -Encoding UTF8

if (git tag -l $Version) {
    throw "Tag $Version already exists. Use a new version number."
}
git tag $Version
if ($LASTEXITCODE -ne 0) { throw "Could not create tag $Version." }
if (-not $SkipPush) {
    git push origin HEAD
    if ($LASTEXITCODE -ne 0) { throw "Could not push commits to origin." }
    git push origin $Version
    if ($LASTEXITCODE -ne 0) { throw "Could not push tag $Version." }
}

gh release create $Version $setup --title "FreedomPheonix $Version" --notes-file $notes
if ($LASTEXITCODE -ne 0) { throw "Release was not created. Run 'gh release create $Version $setup' again." }
Write-Host "Published FreedomPheonix $Version"

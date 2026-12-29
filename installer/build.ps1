param(
    [string]$PhoenixSource = $env:PHOENIX_SRC,
    [string]$EngineSource = $env:PHOECORD_SRC,
    [switch]$ReusePayload,
    [switch]$CompileOnly
)

$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$root = Split-Path -Parent $here
$work = Join-Path $env:TEMP "discord-installer-build"

if (-not $PhoenixSource) {
    $cand = Join-Path $env:LOCALAPPDATA "PhoeCord\phoenix-2.0.102170"
    if (Test-Path (Join-Path $cand "Discord.exe")) { $PhoenixSource = $cand }
}
if (-not $EngineSource) {
    $cand = Join-Path $env:LOCALAPPDATA "PhoeCord"
    if (Test-Path (Join-Path $cand "phoecord.exe")) { $EngineSource = $cand }
}
if (-not $PhoenixSource -or -not (Test-Path (Join-Path $PhoenixSource "Discord.exe"))) {
    throw "Phoenix 2.0.102170 source not found. Set PHOENIX_SRC to a folder that holds Discord.exe."
}
if (-not $EngineSource -or -not (Test-Path (Join-Path $EngineSource "phoecord.exe"))) {
    throw "PhoeCord 1.6.21 source not found. Set PHOECORD_SRC to a folder that holds phoecord.exe and loader\version.dll."
}
$pcVersion = (& (Join-Path $EngineSource "phoecord.exe") --version 2>&1 | Out-String).Trim()
if ($pcVersion -notmatch "1\.6\.21") {
    throw "PhoeCord source is not 1.6.21 (found: $pcVersion)."
}

$expectedPhoenixHash = "603a3b6a4b431b7249705f63b1ecaad4e4c4655caa3a886cdf420afd86270a10"
$phxHash = (Get-FileHash (Join-Path $PhoenixSource "Discord.exe") -Algorithm SHA256).Hash.ToLowerInvariant()
if ($phxHash -ne $expectedPhoenixHash) {
    throw "Phoenix Discord.exe is not the unmodified official 2.0.102170 build (SHA-256 $phxHash)."
}

New-Item -ItemType Directory -Force -Path $work, (Join-Path $here "assets") | Out-Null

# ---------------------------------------------------------------- Vencord catalog
$vencordJson = Join-Path $here "vendor\vencord-plugins.json"
try {
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    $wc = New-Object Net.WebClient
    $wc.Headers.Add("User-Agent", "DiscordSetupBuilder")
    $fresh = $wc.DownloadString("https://raw.githubusercontent.com/Vencord/builds/main/plugins.json")
    $null = $fresh | ConvertFrom-Json
    [IO.File]::WriteAllText($vencordJson, $fresh, (New-Object Text.UTF8Encoding($false)))
    Write-Host "Vencord plugin list: downloaded fresh from the official builds feed"
} catch {
    Write-Host "Vencord plugin list: using the bundled snapshot ($($_.Exception.Message))"
}

$probeRoot = Join-Path $work "plugprobe"
New-Item -ItemType Directory -Force -Path (Join-Path $probeRoot "engine") | Out-Null
Copy-Item (Join-Path $EngineSource "phoecord.exe") (Join-Path $probeRoot "engine\phoecord.exe") -Force
[IO.File]::WriteAllText((Join-Path $probeRoot "portable.txt"), "")
$pluginOut = & (Join-Path $probeRoot "engine\phoecord.exe") plugins 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) { throw "Could not list PhoeCord plugins" }

$pcRows = New-Object System.Collections.Generic.List[object]
foreach ($line in ($pluginOut -split "`r?`n")) {
    if ($line -notmatch '^(on|off)\s+(\S+)\s+(.*)$') { continue }
    $engId = $Matches[2]
    $rest = $Matches[3].Trim()
    $ven = $null
    $m = [regex]::Match($rest, '\s+\(Vencord:\s*([^)]+)\)\s*$')
    if ($m.Success) {
        $ven = $m.Groups[1].Value.Trim()
        $desc = $rest.Substring(0, $m.Index).Trim()
    } else {
        $desc = $rest
    }
    $pcRows.Add([pscustomobject]@{ Id = $engId; Desc = $desc; Vencord = $ven })
}

$venPlugins = Get-Content $vencordJson -Raw -Encoding UTF8 | ConvertFrom-Json
$map = @{}
foreach ($r in $pcRows) { if ($r.Vencord) { $map[$r.Vencord.ToLowerInvariant()] = $r } }
$venNames = @{}
foreach ($p in $venPlugins) { $venNames[$p.name.ToLowerInvariant()] = $true }

$avail = New-Object System.Collections.Generic.List[object]
$unavail = New-Object System.Collections.Generic.List[object]
foreach ($p in ($venPlugins | Where-Object { -not $_.required })) {
    $key = $p.name.ToLowerInvariant()
    $authors = (@($p.authors | ForEach-Object { $_.name }) -join ", ")
    $tags = (@($p.tags) -join ", ")
    $d = [string]$p.description
    if ($map.ContainsKey($key)) {
        $avail.Add([pscustomobject]@{ Name = [string]$p.name; Desc = $d; Authors = $authors; Tags = $tags; Id = $map[$key].Id; Kind = "vencord" })
    } else {
        $unavail.Add([pscustomobject]@{ Name = [string]$p.name; Desc = $d; Authors = $authors; Tags = $tags; Id = ""; Kind = "unavailable" })
    }
}
$extras = New-Object System.Collections.Generic.List[object]
foreach ($r in $pcRows) {
    if ($r.Id -eq "no_track") { continue }
    if ($r.Vencord -and $venNames.ContainsKey($r.Vencord.ToLowerInvariant())) { continue }
    $extras.Add([pscustomobject]@{ Name = $r.Id; Desc = $r.Desc; Authors = ""; Tags = "Phoenix extra"; Id = $r.Id; Kind = "extra" })
}

function Clean-Field([string]$s) {
    if ($null -eq $s) { return "" }
    return (($s -replace "`t", " ") -replace "`r?`n", " ").Trim()
}

$catalogLines = New-Object System.Collections.Generic.List[string]
foreach ($x in (@($avail | Sort-Object Name) + @($unavail | Sort-Object Name) + @($extras | Sort-Object Name))) {
    $catalogLines.Add(((Clean-Field $x.Name) + "`t" + (Clean-Field $x.Desc) + "`t" + (Clean-Field $x.Authors) + "`t" + (Clean-Field $x.Tags) + "`t" + (Clean-Field $x.Id) + "`t" + $x.Kind))
}
$catalogPath = Join-Path $here "assets\catalog.tsv"
[IO.File]::WriteAllLines($catalogPath, $catalogLines, (New-Object Text.UTF8Encoding($false)))
Write-Host ("Catalog: {0} plugins ({1} Vencord available, {2} not on Phoenix, {3} Phoenix extras)" -f $catalogLines.Count, $avail.Count, $unavail.Count, $extras.Count)

if (-not (Test-Path (Join-Path $here "assets\logo.png"))) {
    throw "Missing installer\assets\logo.png"
}
if (-not (Test-Path (Join-Path $here "assets\freedom-logo.png"))) {
    throw "Missing installer\assets\freedom-logo.png"
}
if (-not (Test-Path (Join-Path $here "assets\freedom.ico"))) {
    throw "Missing installer\assets\freedom.ico"
}

# ---------------------------------------------------------------- Compile apps
$outDir = Join-Path $work "compile"
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$fx = Split-Path -Parent $csc
$wpf = Join-Path $fx "WPF"
$src = Join-Path $here "src"
$icon = Join-Path $here "assets\freedom.ico"
$launcherOut = Join-Path $outDir "Discord.exe"
$uninstallerOut = Join-Path $outDir "Uninstall.exe"
$installerOut = Join-Path $outDir "DiscordSetup.exe"
$autoPatchOut = Join-Path $outDir "AutoPatch.exe"

& $csc /nologo /target:winexe /platform:anycpu /optimize+ "/win32icon:$icon" "/out:$launcherOut" /r:System.dll /r:System.Windows.Forms.dll (Join-Path $src "Launcher.cs")
if ($LASTEXITCODE -ne 0) { throw "Launcher compile failed" }

$autoPatchRefs = @(
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:$(Join-Path $fx 'System.Numerics.dll')",
    "/r:$(Join-Path $fx 'System.IO.Compression.dll')",
    "/r:$(Join-Path $fx 'System.Web.Extensions.dll')"
)
& $csc /nologo /target:winexe /platform:anycpu /optimize+ "/win32icon:$icon" "/out:$autoPatchOut" @autoPatchRefs (Join-Path $src "AutoPatcher.cs")
if ($LASTEXITCODE -ne 0) { throw "AutoPatcher compile failed" }

$wpfRefs = @(
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:$(Join-Path $wpf 'PresentationFramework.dll')",
    "/r:$(Join-Path $wpf 'PresentationCore.dll')",
    "/r:$(Join-Path $wpf 'WindowsBase.dll')",
    "/r:$(Join-Path $fx 'System.Xaml.dll')",
    "/r:$(Join-Path $fx 'System.Web.Extensions.dll')"
)
& $csc /nologo /target:winexe /platform:anycpu /optimize+ "/win32icon:$icon" "/out:$uninstallerOut" @wpfRefs (Join-Path $src "Uninstaller.cs") "/resource:$(Join-Path $here 'assets\logo.png'),logo.png" "/resource:$(Join-Path $here 'assets\freedom-logo.png'),freedom-logo.png"
if ($LASTEXITCODE -ne 0) { throw "Uninstaller compile failed" }

$resources = @(
    "/resource:$launcherOut,launcher.bin",
    "/resource:$uninstallerOut,uninstaller.bin",
    "/resource:$autoPatchOut,autopatcher.bin",
    "/resource:$catalogPath,catalog.tsv",
    "/resource:$(Join-Path $here 'assets\logo.png'),logo.png",
    "/resource:$(Join-Path $here 'assets\freedom-logo.png'),freedom-logo.png",
    "/resource:$(Join-Path $here 'assets\freedom.ico'),freedom.ico",
    "/resource:$(Join-Path $here 'assets\notice.txt'),notice.txt",
    "/resource:$(Join-Path $here 'vendor\7zr.exe'),7zr.exe"
)
& $csc /nologo /target:winexe /platform:anycpu /optimize+ "/win32icon:$icon" "/out:$installerOut" @wpfRefs (Join-Path $src "Installer.cs") (Join-Path $src "InstallerUi.cs") @resources
if ($LASTEXITCODE -ne 0) { throw "Installer compile failed" }
Write-Host "Compiled launcher, uninstaller and installer UI"

if ($CompileOnly) {
    Write-Host "CompileOnly: skipped payload. UI exe: $installerOut"
    exit 0
}

# ---------------------------------------------------------------- Payload (Phoenix + engine)
$payloadDir = Join-Path $work "payload"
$archive = Join-Path $work "payload.7z"
if (-not $ReusePayload -or -not (Test-Path $archive)) {
    if (Test-Path $payloadDir) { Remove-Item -Recurse -Force $payloadDir }
    $engDst = Join-Path $payloadDir "engine"
    $licDst = Join-Path $engDst "licenses"
    $phxDst = Join-Path $payloadDir "phoenix\DiscordPhoenix\app"
    New-Item -ItemType Directory -Force -Path (Join-Path $engDst "loader"), $licDst, $phxDst | Out-Null
    Copy-Item (Join-Path $EngineSource "phoecord.exe") (Join-Path $engDst "engine.exe") -Force
    Copy-Item (Join-Path $EngineSource "loader\version.dll") (Join-Path $engDst "loader\version.dll") -Force
    foreach ($lic in @("LICENSE", "NOTICE", "TERMS.md", "TERMS.ru.md")) {
        $p = Join-Path $EngineSource $lic
        if (Test-Path $p) { Copy-Item $p (Join-Path $licDst $lic) -Force }
    }
    $extraLic = Join-Path $EngineSource "LICENSES"
    if (Test-Path $extraLic) {
        Get-ChildItem -Path $extraLic -File | ForEach-Object { Copy-Item $_.FullName (Join-Path $licDst $_.Name) -Force }
    }
    $sourceTxt = "PhoeCord 1.6.21 - GPL-3.0-or-later`r`nCopyright Nanda070 and contributors`r`nSource code: https://github.com/Nanda070/phoecord/tree/v1.6.21`r`nBundled unmodified; the binary is renamed to engine.exe for the app's runtime.`r`n"
    [IO.File]::WriteAllText((Join-Path $licDst "SOURCE.txt"), $sourceTxt, (New-Object Text.UTF8Encoding($false)))
    Write-Host "Copying Phoenix 2.0.102170 files..."
    Copy-Item (Join-Path $PhoenixSource "*") $phxDst -Recurse -Force
    $sevenZip = "C:\Program Files\7-Zip\7z.exe"
    if (-not (Test-Path $sevenZip)) { throw "7-Zip not found at $sevenZip" }
    if (Test-Path $archive) { Remove-Item -Force $archive }
    Write-Host "Compressing payload with 7-Zip (about 1-2 minutes)..."
    Push-Location $payloadDir
    try {
        & $sevenZip a -t7z -mx=5 -mmt=on -bsp0 $archive "engine" "phoenix" | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "7-Zip compression failed" }
    } finally { Pop-Location }
}
if (-not (Test-Path $archive)) { throw "Payload archive missing" }

# ---------------------------------------------------------------- Append payload to installer
$final = Join-Path $root "FreedomPheonixSetup.exe"
Copy-Item $installerOut $final -Force
$payloadLen = (Get-Item $archive).Length
$outFs = [IO.File]::Open($final, [IO.FileMode]::Append, [IO.FileAccess]::Write, [IO.FileShare]::None)
try {
    $inFs = [IO.File]::OpenRead($archive)
    try { $inFs.CopyTo($outFs, 1048576) } finally { $inFs.Close() }
    $outFs.Write([Text.Encoding]::ASCII.GetBytes("DCSETUP1"), 0, 8)
    $outFs.Write([BitConverter]::GetBytes([int64]$payloadLen), 0, 8)
    $outFs.Flush()
} finally { $outFs.Close() }

$info = Get-Item $final
$hash = (Get-FileHash $final -Algorithm SHA256).Hash.ToLowerInvariant()
Write-Host ("Built {0} ({1:N1} MB), SHA-256 {2}" -f $final, ($info.Length / 1MB), $hash)

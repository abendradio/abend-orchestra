# Abend Orchestra: sound setup for Windows.
# Downloads the Sonatina Symphonic Orchestra (418 MB) from MuseScore's soundfont mirror into soundfonts\Sonatina,
# checks it, and writes its licence next to it. Checks that FluidSynth and ffmpeg can be found.
#
#   powershell -ExecutionPolicy Bypass -File setup-sounds.ps1            (asks before downloading)
#   powershell -ExecutionPolicy Bypass -File setup-sounds.ps1 -Yes       (no question)
#   powershell -ExecutionPolicy Bypass -File setup-sounds.ps1 -InstallFfmpeg   (also installs ffmpeg with winget)
#   powershell -ExecutionPolicy Bypass -File setup-sounds.ps1 -OrchestraB      (also Orchestra B: downloads VSCO 2,
#                                                                               2.3 GB, and builds soundfonts\VSCO2)
param([switch]$Yes, [switch]$InstallFfmpeg, [switch]$OrchestraB)
$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"

$root = $PSScriptRoot
$sounds = Join-Path $root "soundfonts"
$target = Join-Path $sounds "Sonatina"
$url = "https://ftp.osuosl.org/pub/musescore/soundfont/Sonatina_Symphonic_Orchestra_SF2.zip"
$sf2Name = "Sonatina_Symphonic_Orchestra.sf2"
$sf2Sha256 = "c95351ccc95947687ec78478cd45127d00e3adf75db887b767a48acdad236761"

function Say($text) { Write-Host $text }

# ---------- Sonatina ----------
$have = Join-Path $target $sf2Name
if ((Test-Path $have) -and ((Get-FileHash $have -Algorithm SHA256).Hash.ToLower() -eq $sf2Sha256)) {
    Say "Sonatina Symphonic Orchestra: already installed ($have)."
} else {
    Say "Sonatina Symphonic Orchestra (the orchestra for --library sonatina)"
    Say "  file:    Sonatina_Symphonic_Orchestra_SF2.zip, about 418 MB (472 MB unpacked)"
    Say "  from:    $url (MuseScore's soundfont mirror)"
    Say "  by:      Mattias Westlund; SF2 conversion by Symphony2 (musescore.org)"
    Say "  licence: Creative Commons Sampling Plus 1.0"
    if (-not $Yes) {
        $a = Read-Host "Download it now? (y/n)"
        if ($a -notmatch '^[yY]') { Say "Skipped. Run this script again when you want it."; $skip = $true }
    }
    if (-not $skip) {
        $tmp = Join-Path ([IO.Path]::GetTempPath()) ("abend-sonatina-" + [Guid]::NewGuid().ToString("N").Substring(0, 8))
        New-Item -ItemType Directory -Force $tmp | Out-Null
        try {
            $zip = Join-Path $tmp "sonatina.zip"
            Say "Downloading (this takes a while)..."
            $curl = Get-Command curl.exe -ErrorAction SilentlyContinue
            if ($curl) { & $curl.Source -fL --retry 3 -o $zip $url; if ($LASTEXITCODE -ne 0) { throw "Download failed." } }
            else { Invoke-WebRequest -Uri $url -OutFile $zip -UseBasicParsing }
            Say "Unpacking..."
            try { Expand-Archive -Path $zip -DestinationPath (Join-Path $tmp "x") -Force } catch { throw "The download is not a complete zip file (try again later). Nothing was installed." }
            $found = Get-ChildItem (Join-Path $tmp "x") -Recurse -Filter *.sf2 | Select-Object -First 1
            if (-not $found) { throw "The download has no .sf2 file in it." }
            $hash = (Get-FileHash $found.FullName -Algorithm SHA256).Hash.ToLower()
            if ($hash -ne $sf2Sha256) { throw "The downloaded soundfont is not the tested one (SHA-256 $hash). Nothing was installed." }
            New-Item -ItemType Directory -Force $target | Out-Null
            Move-Item -Force $found.FullName (Join-Path $target $sf2Name)
            $readme = Get-ChildItem (Join-Path $tmp "x") -Recurse -Filter README* | Select-Object -First 1
            if ($readme) { Copy-Item -Force $readme.FullName (Join-Path $target "README") }
            Set-Content -Encoding UTF8 (Join-Path $target "LICENSE.txt") @"
Sonatina Symphonic Orchestra
by Mattias Westlund (http://sso.mattiaswestlund.net/), SF2 conversion by "Symphony2" (musescore.org).
Downloaded from $url

Licence: Creative Commons Sampling Plus 1.0
https://creativecommons.org/licenses/sampling+/1.0/

You may make new music with these samples, also commercially. When you publish music rendered with them,
show this credit and the licence link. The samples may not be used to advertise anything other than the work.
"@
            Say "Sonatina installed in $target."
        } finally { Remove-Item -Recurse -Force $tmp -ErrorAction SilentlyContinue }
    }
}

# ---------- Orchestra B (optional): VSCO 2 Community Edition, built together with Sonatina ----------
$obDir = Join-Path $sounds "VSCO2"
$obFile = Join-Path $obDir "Orchestra-B.sf2"
$obUrl = "https://codeload.github.com/sgossner/VSCO-2-CE/zip/refs/tags/1.1.0"
$obZipSha256 = "4a4446628df0e1a12aaee58e9f65f8fa7cde51971e961abb1b43083a6d3a8ab7"
$obSha256 = "2810f5295e258bdacbad23d0f450bca46fea8c13cbc75340a33362c87ec1ad89"   # the tested build
if (Test-Path $obFile) { Say "Orchestra B: already built ($obFile)." }
elseif (-not $OrchestraB) { Say "Orchestra B (--library vsco2, optional): not set up. Run this script with -OrchestraB to download VSCO 2 (2.3 GB) and build it." }
elseif (-not (Test-Path (Join-Path $target $sf2Name))) { Say "Orchestra B needs the Sonatina orchestra first (it fills in what VSCO lacks). Run this script again and download Sonatina." }
else {
    Say "Orchestra B (the smaller, closer orchestra for --library vsco2)"
    Say "  file:    VSCO 2 Community Edition 1.1.0, about 2.3 GB (3.1 GB unpacked; about 7 GB of free disk space while it builds)"
    Say "  from:    $obUrl (Versilian Studios' own repository on GitHub)"
    Say "  by:      Versilian Studios (Sam Gossner)"
    Say "  licence: CC0 1.0 (public domain)"
    Say "  then:    abendc builds soundfonts\VSCO2\Orchestra-B.sf2 (1.2 GB) from it and Sonatina; the download is deleted afterwards"
    $go = $true
    if (-not $Yes) { $a = Read-Host "Download and build it now? (y/n)"; if ($a -notmatch '^[yY]') { Say "Skipped."; $go = $false } }
    if ($go) {
        $tmp = Join-Path ([IO.Path]::GetTempPath()) ("abend-vsco2-" + [Guid]::NewGuid().ToString("N").Substring(0, 8))
        New-Item -ItemType Directory -Force $tmp | Out-Null
        try {
            $zip = Join-Path $tmp "vsco2.zip"
            Say "Downloading (this takes a while)..."
            $curl = Get-Command curl.exe -ErrorAction SilentlyContinue
            if ($curl) { & $curl.Source -fL --retry 3 -o $zip $obUrl; if ($LASTEXITCODE -ne 0) { throw "Download failed." } }
            else { Invoke-WebRequest -Uri $obUrl -OutFile $zip -UseBasicParsing }
            $hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()
            if ($hash -ne $obZipSha256) { throw "The download is not the tested VSCO 2 1.1.0 zip (SHA-256 $hash). Nothing was built." }
            Say "Unpacking..."
            $x = Join-Path $tmp "x"
            $tar = Join-Path $env:WINDIR "System32\tar.exe"
            if (Test-Path $tar) { New-Item -ItemType Directory -Force $x | Out-Null; & $tar -x -f $zip -C $x; if ($LASTEXITCODE -ne 0) { throw "Could not unpack the download." } }
            else { Expand-Archive -Path $zip -DestinationPath $x -Force }
            $abendc = Join-Path $root "abendc.exe"
            if (-not (Test-Path $abendc)) { throw "abendc.exe not found next to this script." }
            & $abendc build-orchestra-b $x --tools $root --out $obFile
            if ($LASTEXITCODE -ne 0) { throw "Building Orchestra B failed." }
            if ((Get-FileHash $obFile -Algorithm SHA256).Hash.ToLower() -eq $obSha256) { Say "Orchestra B built in $obDir (it matches the tested build)." }
            else { Say "Orchestra B built in $obDir (it differs from the tested build; that can happen on another system and is fine)." }
            Set-Content -Encoding UTF8 (Join-Path $obDir "LICENSE.txt") @"
Orchestra B (abendc --library vsco2) was built on this computer from:
  VSCO 2 Community Edition 1.1.0, Versilian Studios: CC0 1.0 (public domain). $obUrl
  Sonatina Symphonic Orchestra (Mattias Westlund; SF2 conversion by "Symphony2"): Creative Commons Sampling Plus 1.0,
  https://creativecommons.org/licenses/sampling+/1.0/ . Sonatina plays what VSCO lacks and the keys outside its ranges.
When you publish music rendered with Orchestra B, show Sonatina's credit and licence link, as its licence asks.
"@
        } finally { Remove-Item -Recurse -Force $tmp -ErrorAction SilentlyContinue }
    }
}

# ---------- the bundled sounds (in the release download) ----------
foreach ($item in @(@("GeneralUser-GS.sf2", "default sounds"), @("VCSL-Flemish-Harpsichord", "harpsichord"), @("Abend-Extras", "pipe organ and accordion"))) {
    $p = Join-Path $sounds $item[0]
    if (Test-Path $p) { Say ("{0}: found." -f $item[1]) } else { Say ("{0}: not found ({1}). It comes with the release download." -f $item[1], $p) }
}

# ---------- tools ----------
function FindTool($name) {
    $c = Get-Command "$name.exe" -ErrorAction SilentlyContinue
    if ($c) { return $c.Source }
    $t = Join-Path $root "tools"
    if (Test-Path $t) { $f = Get-ChildItem $t -Recurse -Filter "$name.exe" -ErrorAction SilentlyContinue | Select-Object -First 1; if ($f) { return $f.FullName } }
    return $null
}
$fs = FindTool "fluidsynth"
if ($fs) { Say "FluidSynth: found ($fs)." } else { Say "FluidSynth: not found. It comes with the release download (tools\fluidsynth)." }
$ff = FindTool "ffmpeg"
if ($ff) { Say "ffmpeg: found ($ff)." }
elseif ($InstallFfmpeg) {
    Say "Installing ffmpeg with winget..."
    & winget install --id Gyan.FFmpeg -e --accept-package-agreements
    Say "Open a new terminal window so ffmpeg is found."
}
else { Say "ffmpeg: not found. Install it with:  winget install --id Gyan.FFmpeg -e   (or run this script with -InstallFfmpeg)" }

#!/bin/sh
# Abend Orchestra: sound setup for Mac and Linux.
# Downloads the Sonatina Symphonic Orchestra (418 MB) from MuseScore's soundfont mirror into soundfonts/Sonatina,
# checks it, and writes its licence next to it. Checks that FluidSynth and ffmpeg can be found.
#
#   sh setup-sounds.sh        (asks before downloading)
#   sh setup-sounds.sh --yes  (no question)
#   sh setup-sounds.sh --orchestra-b   (also Orchestra B: downloads VSCO 2, 2.3 GB, and builds soundfonts/VSCO2)
set -eu

root=$(cd "$(dirname "$0")" && pwd)
sounds="$root/soundfonts"
target="$sounds/Sonatina"
url="https://ftp.osuosl.org/pub/musescore/soundfont/Sonatina_Symphonic_Orchestra_SF2.zip"
sf2name="Sonatina_Symphonic_Orchestra.sf2"
sf2sha256="c95351ccc95947687ec78478cd45127d00e3adf75db887b767a48acdad236761"
yes=0; orchb=0
for arg in "$@"; do
  case "$arg" in
    --yes) yes=1 ;;
    --orchestra-b) orchb=1 ;;
    *) echo "Unknown option: $arg (use --yes and/or --orchestra-b)"; exit 2 ;;
  esac
done
tmp=""; tmp2=""
trap 'rm -rf "$tmp" "$tmp2"' EXIT

sha256() { if command -v sha256sum >/dev/null 2>&1; then sha256sum "$1" | cut -d' ' -f1; else shasum -a 256 "$1" | cut -d' ' -f1; fi; }

# ---------- Sonatina ----------
if [ -f "$target/$sf2name" ] && [ "$(sha256 "$target/$sf2name")" = "$sf2sha256" ]; then
  echo "Sonatina Symphonic Orchestra: already installed ($target/$sf2name)."
else
  echo "Sonatina Symphonic Orchestra (the orchestra for --library sonatina)"
  echo "  file:    Sonatina_Symphonic_Orchestra_SF2.zip, about 418 MB (472 MB unpacked)"
  echo "  from:    $url (MuseScore's soundfont mirror)"
  echo "  by:      Mattias Westlund; SF2 conversion by Symphony2 (musescore.org)"
  echo "  licence: Creative Commons Sampling Plus 1.0"
  go=1
  if [ "$yes" -ne 1 ]; then
    printf "Download it now? (y/n) "; read -r a || a=n   # no terminal (e.g. piped): treat as no
    case "$a" in y*|Y*) ;; *) echo "Skipped. Run this script again when you want it."; go=0 ;; esac
  fi
  if [ "$go" -eq 1 ]; then
    for t in curl unzip; do command -v "$t" >/dev/null 2>&1 || { echo "Needs $t: install it first."; exit 1; }; done
    tmp=$(mktemp -d)
    echo "Downloading (this takes a while)..."
    curl -fL --retry 3 -o "$tmp/sonatina.zip" "$url"
    echo "Unpacking..."
    rc=0; unzip -q "$tmp/sonatina.zip" -d "$tmp/x" || rc=$?
    # unzip exits 1 for mere warnings; 2 and up mean the zip could not be read
    [ "$rc" -le 1 ] || { echo "The download is not a complete zip file (try again later). Nothing was installed."; exit 1; }
    found=$(find "$tmp/x" -name '*.sf2' | head -n 1)
    [ -n "$found" ] || { echo "The download has no .sf2 file in it."; exit 1; }
    hash=$(sha256 "$found")
    [ "$hash" = "$sf2sha256" ] || { echo "The downloaded soundfont is not the tested one (SHA-256 $hash). Nothing was installed."; exit 1; }
    mkdir -p "$target"
    mv "$found" "$target/$sf2name"
    readme=$(find "$tmp/x" -name 'README*' | head -n 1)
    [ -n "$readme" ] && cp "$readme" "$target/README"
    cat > "$target/LICENSE.txt" <<EOF
Sonatina Symphonic Orchestra
by Mattias Westlund (http://sso.mattiaswestlund.net/), SF2 conversion by "Symphony2" (musescore.org).
Downloaded from $url

Licence: Creative Commons Sampling Plus 1.0
https://creativecommons.org/licenses/sampling+/1.0/

You may make new music with these samples, also commercially. When you publish music rendered with them,
show this credit and the licence link. The samples may not be used to advertise anything other than the work.
EOF
    echo "Sonatina installed in $target."
  fi
fi

# ---------- Orchestra B (optional): VSCO 2 Community Edition, built together with Sonatina ----------
obdir="$sounds/VSCO2"
obfile="$obdir/Orchestra-B.sf2"
oburl="https://codeload.github.com/sgossner/VSCO-2-CE/zip/refs/tags/1.1.0"
obzipsha256="4a4446628df0e1a12aaee58e9f65f8fa7cde51971e961abb1b43083a6d3a8ab7"
obsha256="2810f5295e258bdacbad23d0f450bca46fea8c13cbc75340a33362c87ec1ad89"   # the tested build
if [ -f "$obfile" ]; then
  echo "Orchestra B: already built ($obfile)."
elif [ "$orchb" -ne 1 ]; then
  echo "Orchestra B (--library vsco2, optional): not set up. Run this script with --orchestra-b to download VSCO 2 (2.3 GB) and build it."
elif [ ! -f "$target/$sf2name" ]; then
  echo "Orchestra B needs the Sonatina orchestra first (it fills in what VSCO lacks). Run this script again and download Sonatina."
else
  echo "Orchestra B (the smaller, closer orchestra for --library vsco2)"
  echo "  file:    VSCO 2 Community Edition 1.1.0, about 2.3 GB (3.1 GB unpacked; about 7 GB of free disk space while it builds)"
  echo "  from:    $oburl (Versilian Studios' own repository on GitHub)"
  echo "  by:      Versilian Studios (Sam Gossner)"
  echo "  licence: CC0 1.0 (public domain)"
  echo "  then:    abendc builds soundfonts/VSCO2/Orchestra-B.sf2 (1.2 GB) from it and Sonatina; the download is deleted afterwards"
  go=1
  if [ "$yes" -ne 1 ]; then
    printf "Download and build it now? (y/n) "; read -r a || a=n
    case "$a" in y*|Y*) ;; *) echo "Skipped."; go=0 ;; esac
  fi
  if [ "$go" -eq 1 ]; then
    for t in curl unzip; do command -v "$t" >/dev/null 2>&1 || { echo "Needs $t: install it first."; exit 1; }; done
    [ -x "$root/abendc" ] || { echo "abendc not found next to this script (run: chmod +x abendc)."; exit 1; }
    tmp2=$(mktemp -d)
    echo "Downloading (this takes a while)..."
    curl -fL --retry 3 -o "$tmp2/vsco2.zip" "$oburl"
    hash=$(sha256 "$tmp2/vsco2.zip")
    [ "$hash" = "$obzipsha256" ] || { echo "The download is not the tested VSCO 2 1.1.0 zip (SHA-256 $hash). Nothing was built."; exit 1; }
    echo "Unpacking..."
    rc=0; unzip -q "$tmp2/vsco2.zip" -d "$tmp2/x" || rc=$?
    [ "$rc" -le 1 ] || { echo "Could not unpack the download. Nothing was built."; exit 1; }
    "$root/abendc" build-orchestra-b "$tmp2/x" --tools "$root" --out "$obfile"
    if [ "$(sha256 "$obfile")" = "$obsha256" ]; then echo "Orchestra B built in $obdir (it matches the tested build)."
    else echo "Orchestra B built in $obdir (it differs from the tested build; that can happen on another system and is fine)."; fi
    cat > "$obdir/LICENSE.txt" <<EOF
Orchestra B (abendc --library vsco2) was built on this computer from:
  VSCO 2 Community Edition 1.1.0, Versilian Studios: CC0 1.0 (public domain). $oburl
  Sonatina Symphonic Orchestra (Mattias Westlund; SF2 conversion by "Symphony2"): Creative Commons Sampling Plus 1.0,
  https://creativecommons.org/licenses/sampling+/1.0/ . Sonatina plays what VSCO lacks and the keys outside its ranges.
When you publish music rendered with Orchestra B, show Sonatina's credit and licence link, as its licence asks.
EOF
    rm -rf "$tmp2"; tmp2=""
  fi
fi

# ---------- the bundled sounds (in the release download) ----------
for item in "GeneralUser-GS.sf2:default sounds" "VCSL-Flemish-Harpsichord:harpsichord" "Abend-Extras:pipe organ and accordion"; do
  p="$sounds/${item%%:*}"
  if [ -e "$p" ]; then echo "${item#*:}: found."; else echo "${item#*:}: not found ($p). It comes with the release download."; fi
done

# ---------- tools ----------
if [ "$(uname)" = "Darwin" ]; then hint="brew install fluid-synth ffmpeg"; else hint="sudo apt install fluidsynth ffmpeg   (or your system's package manager)"; fi
for t in fluidsynth ffmpeg; do
  if command -v "$t" >/dev/null 2>&1; then echo "$t: found ($(command -v "$t"))."; else echo "$t: not found. Install it with:  $hint"; fi
done

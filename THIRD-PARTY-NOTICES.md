# Third-party notices

Abend Orchestra runs FluidSynth and ffmpeg as separate programs, and reads soundfont (SF2) files. None of them is compiled into Abend Orchestra's code.

## What the MIT licence covers

- **MIT (see LICENSE):** the source code, the documentation (including docs/AI-GUIDE.md) and examples/Evening Waltz.abscore.
- **Not MIT:** the scores in examples/station/. They are CC BY-NC-ND 4.0, © 2026 Abend Radio (abendradio.com); see examples/station/LICENSE.
- **Not MIT:** the bundled and downloaded sounds and tools listed below. They keep their own licences.

## Tools

| Tool | Licence | How you get it |
|---|---|---|
| **FluidSynth** (https://www.fluidsynth.org) | GNU LGPL 2.1. Source: https://github.com/FluidSynth/fluidsynth | Windows: included in the release download, with its licence. Mac/Linux: install it with your package manager |
| **libsndfile** 1.2.2 (sndfile.dll, part of FluidSynth's Windows build) | GNU LGPL 2.1. Source: https://github.com/libsndfile/libsndfile | Windows: included with FluidSynth |
| **Codecs inside sndfile.dll**: libFLAC 1.4.2, libogg, libvorbis, libopus 1.4 (BSD 3-clause), mpg123 (LGPL 2.1), LAME (Library GPL 2) | see `licenses/sndfile-codecs.txt`; each library's own licence file is in `licenses/codecs/` | Windows: included with FluidSynth |
| **SDL3** (SDL3.dll, part of FluidSynth's Windows build) | zlib licence. Source: https://github.com/libsdl-org/SDL | Windows: included with FluidSynth |
| **ffmpeg** (https://ffmpeg.org) | LGPL/GPL, depending on the build | Not included. Install it yourself (winget, Homebrew, apt); on Windows the setup script can run winget for you (`-InstallFfmpeg`) |

The licence texts are in `licenses/`, and in the Windows download also next to FluidSynth in `tools/fluidsynth/`.

## Sounds

| Sounds | Author | Licence | How you get it |
|---|---|---|---|
| **GeneralUser GS** (the default sounds) | S. Christian Collins, https://www.schristiancollins.com | GeneralUser GS License v2.0: free to use for music, private or commercial, and to include in software (its licence file is included) | Included in the release download |
| **Sonatina Symphonic Orchestra** (`--library sonatina`) | Mattias Westlund; SF2 conversion by "Symphony2" (musescore.org) | Creative Commons Sampling Plus 1.0 | **Not included.** The setup script downloads it from its original source, with its licence |
| **VSCO 2 Community Edition** 1.1.0 (`--library vsco2`, Orchestra B) | Versilian Studios (Sam Gossner), https://github.com/sgossner/VSCO-2-CE | CC0 1.0 (public domain) | **Not included.** The setup script downloads it from Versilian's repository (`-OrchestraB` / `--orchestra-b`); `abendc build-orchestra-b` then builds `soundfonts/VSCO2/Orchestra-B.sf2` on your computer from it and Sonatina (which plays what VSCO lacks) |
| **VCSL harpsichords** (English and Flemish), converted to SF2 with `src/tools/WavToSf2.cs` | Versilian Community Sample Library, Sam Gossner / Versilian Studios, https://github.com/sgossner/VCSL | CC0 1.0 (public domain) | Included in the release download |
| **Abend-Extras-2.sf2**: pipe organ | VCSL "Pipe Organ" (sampled by Simon Dalzell, Ivy Audio) | CC0 1.0 | Included in the release download |
| **Abend-Extras-2.sf2**: button accordion | FreePats project, "Button Accordion HN" (Hohner), https://freepats.zenvoid.org | CC0 1.0 | Included in the release download |

Music you make with these sounds is yours. If you publish music rendered with the Sonatina Symphonic Orchestra, show its credit and licence link, as its licence asks. This includes Orchestra B, which plays some parts and notes from Sonatina.

GeneralUser GS's author notes that, as with most free soundfonts, he can't be 100% certain of every sample's origin, and that no complaint has ever been raised. See his licence file for details.

// Orchestra B (library "vsco2", since 2026-11-23): a second orchestra with a smaller, closer sound, from the VSCO 2
// Community Edition (Versilian Studios, CC0). `abendc build-orchestra-b <VSCO folder>` builds soundfonts/VSCO2/Orchestra-B.sf2
// on this computer from two downloads: VSCO 2's SFZ instruments and the Sonatina SF2. The file keeps Sonatina's preset
// numbers, so the library code maps parts exactly as for Sonatina:
//  - each VSCO instrument replaces the Sonatina preset of the same instrument; keys below and above VSCO's range keep
//    Sonatina's own recordings there (note by note);
//  - instruments VSCO lacks (contrabass section, cor anglais, contrabassoon, bass clarinet, choir, solo cello, the
//    percussion and timpani) stay Sonatina's presets;
//  - VSCO's tremolo strings are added as presets 50-53: violins, violas, cellos, and the solo double bass's tremolo for the
//    lowest notes (Sonatina has no tremolo).
// Levels: VSCO's string samples are close to full scale, so everything that is not VSCO is 6 dB lower in this file
// (OtherDb), each VSCO instrument is trimmed to match its Sonatina counterpart at that level (measured note by note at p and
// f, 2026-11-22), and a vsco2 render lowers its default-soundfont parts by the same 6 dB; loudness matching restores the level.
// Each SFZ region becomes one zone: key and velocity range, root key, tune, volume (as gain in the sample data: VSCO lifts
// its soft layers by up to +28 dB and an SF2 cannot amplify), attack/release; stereo WAVs become linked left/right samples
// panned hard. Round robins: the first take only. No loops (VSCO has none; the library code continues long notes).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Abend
{
    public static class OrchestraB
    {
        public const string Name = "vsco2", PublicName = "Orchestra B", Folder = "VSCO2", FileName = "Orchestra-B.sf2";
        public const double OtherDb = 6.0;
        public const int TremVln = 50, TremVla = 51, TremVc = 52, TremCb = 53;

        // preset, SFZ file, key shift (the flutes and piccolo: Sonatina's are an octave high and the preset table plays them
        // an octave down, so VSCO's sit an octave lower on the keys), level trim in dB
        static readonly object[][] Map = {
            new object[] { 1, "Harp.sfz", 0, 6.8 },
            new object[] { 2, "ViolinEnsSusVib.sfz", 0, 4.1 }, new object[] { 3, "ViolinEnsPizz.sfz", 0, -8.3 }, new object[] { 4, "ViolinEnsSusVib.sfz", 0, 4.1 },
            new object[] { 6, "ViolaEnsSusVib.sfz", 0, -4.4 }, new object[] { 7, "ViolaEnsPizz.sfz", 0, -6.5 },
            new object[] { 8, "CelloEnsSusVib.sfz", 0, -2.9 }, new object[] { 9, "CelloEnsPizz.sfz", 0, -0.1 },
            new object[] { 12, "SViolinVib.sfz", 0, -1.1 },
            new object[] { 14, "FluteSusVib.sfz", -12, -5.0 }, new object[] { 15, "FluteSusVib.sfz", -12, -5.0 },
            new object[] { 16, "OboeSusVib.sfz", 0, 2.5 }, new object[] { 17, "OboeSusVib.sfz", 0, 2.5 },
            new object[] { 18, "PiccoloSus.sfz", -12, -9.4 },
            new object[] { 20, "ClarinetSus.sfz", 0, -0.9 }, new object[] { 21, "ClarinetSus.sfz", 0, -0.9 },
            new object[] { 23, "BassoonSus.sfz", 0, -0.8 }, new object[] { 24, "BassoonSus.sfz", 0, -0.8 },
            new object[] { 27, "TrumpetSus.sfz", 0, -4.1 }, new object[] { 28, "TrumpetSus.sfz", 0, -4.1 },
            new object[] { 29, "FHornSus.sfz", 0, -2.3 }, new object[] { 30, "FHornSus.sfz", 0, -2.3 },
            new object[] { 31, "TromboneSus.sfz", 0, 3.8 }, new object[] { 32, "TromboneSus.sfz", 0, 3.8 },
            new object[] { 34, "TubaSus.sfz", 0, 0.3 },
            // tremolo: matched to the same section's sustain (the double bass tremolo to the Sonatina basses that fill in for VSCO's missing section)
            new object[] { TremVln, "ViolinEnsTrem.sfz", 0, 5.1 }, new object[] { TremVla, "ViolaEnsTrem.sfz", 0, 0.1 }, new object[] { TremVc, "CelloEnsTrem.sfz", 0, 0.2 }, new object[] { TremCb, "ContrabassTrem.sfz", 0, 6.4 },
        };

        public static string Find(string toolsDir)
        {
            foreach (var r in AudioRender.SearchRoots(toolsDir))
            {
                var d = Path.Combine(r, "soundfonts", Folder);
                if (Directory.Exists(d)) { var f = Directory.GetFiles(d, "*.sf2").OrderBy(x => x).FirstOrDefault(); if (f != null) return f; }
            }
            return null;
        }

        // the library's sound for the other parts: a vsco2 render lowers every part that does not play from Orchestra B by
        // OtherDb, as the Sonatina presets inside the file are; CC7 follows about 40*log10(v/127)
        public static void LowerOtherParts(Song s)
        {
            double f = Math.Pow(10, -OtherDb / 40);
            foreach (var t in s.Tracks.Where(t => t.Bank != Library.Bank))
            {
                t.Volume = Math.Max(1, (int)Math.Round(t.Volume * f));
                foreach (var c in t.Controls.Where(c => c.Cc == 7)) c.Val = Math.Max(1, (int)Math.Round(c.Val * f));
            }
        }

        // ---------- building the soundfont ----------
        class Gen { public ushort Op, Amt; public Gen(int op, int amt) { Op = (ushort)op; Amt = (ushort)(short)amt; } public Gen(ushort op, ushort amt) { Op = op; Amt = amt; } }
        class Zone { public List<Gen> Gens = new List<Gen>(); public List<byte[]> Mods = new List<byte[]>(); }
        class Item { public string Name; public int Prog, Bank; public byte[] Tail; public List<Zone> Zones = new List<Zone>(); }
        class Shdr { public string Name; public uint Start, End, LStart, LEnd, Rate; public byte Pitch; public sbyte Corr; public ushort Link, Type; }
        static readonly Encoding A = Encoding.ASCII;

        // builds outPath from the VSCO folder and the base SF2 (Sonatina; null = VSCO's presets only, for tests); 'only' limits the
        // presets built (null = all); returns the number of presets written
        public static int Build(string vscoDir, string basePath, string outPath, Action<string> say, int[] only = null, object[][] map = null)
        {
            map = map ?? Map;
            byte[] info = null; long smplPos = 0; uint smplLen = 0;
            var presets = new List<Item>(); var insts = new List<Item>(); var shdrs = new List<Shdr>();
            if (basePath != null)
            {
                var chunks = new Dictionary<string, byte[]>();
                using (var fs = File.OpenRead(basePath))
                {
                    var br = new BinaryReader(fs);
                    if (A.GetString(br.ReadBytes(4)) != "RIFF") throw new Exception(basePath + " is not a SoundFont"); br.ReadUInt32();
                    if (A.GetString(br.ReadBytes(4)) != "sfbk") throw new Exception(basePath + " is not a SoundFont");
                    while (fs.Position < fs.Length)
                    {
                        string id = A.GetString(br.ReadBytes(4)); uint len = br.ReadUInt32(); long next = fs.Position + len + (len & 1);
                        if (id == "LIST")
                        {
                            string t = A.GetString(br.ReadBytes(4));
                            if (t == "INFO") { fs.Position -= 4; info = br.ReadBytes((int)len); }
                            else while (fs.Position < next)
                            {
                                string sid = A.GetString(br.ReadBytes(4)); uint sl = br.ReadUInt32();
                                if (sid == "smpl") { smplPos = fs.Position; smplLen = sl; fs.Position += sl + (sl & 1); }
                                else if (sid == "sm24") fs.Position += sl + (sl & 1);
                                else { chunks[sid] = br.ReadBytes((int)sl); if ((sl & 1) == 1) fs.Position++; }
                            }
                        }
                        fs.Position = next;
                    }
                }
                presets = ReadItems(chunks["phdr"], 38, chunks["pbag"], chunks["pgen"], chunks["pmod"], true);
                insts = ReadItems(chunks["inst"], 22, chunks["ibag"], chunks["igen"], chunks["imod"], false);
                var sh = chunks["shdr"];
                for (int o = 0; o + 46 <= sh.Length - 46; o += 46)
                    shdrs.Add(new Shdr { Name = Str(sh, o, 20), Start = BitConverter.ToUInt32(sh, o + 20), End = BitConverter.ToUInt32(sh, o + 24), LStart = BitConverter.ToUInt32(sh, o + 28), LEnd = BitConverter.ToUInt32(sh, o + 32), Rate = BitConverter.ToUInt32(sh, o + 36), Pitch = sh[o + 40], Corr = (sbyte)sh[o + 41], Link = BitConverter.ToUInt16(sh, o + 42), Type = BitConverter.ToUInt16(sh, o + 44) });
                // everything kept from the base sits OtherDb lower (FluidSynth applies 0.4 x the attenuation generator, as the
                // EMU8000 did); a zone's own value replaces the preset's global-zone value, so raise both where they exist
                int cb = (int)Math.Round(OtherDb * 10 / 0.4);
                foreach (var p in presets)
                {
                    var glob = p.Zones.Count > 0 && !p.Zones[0].Gens.Any(g => g.Op == 41) ? p.Zones[0] : null;
                    var gAt = glob == null ? null : glob.Gens.FirstOrDefault(g => g.Op == 48);
                    if (gAt != null) gAt.Amt = (ushort)(short)((short)gAt.Amt + cb);
                    foreach (var z in p.Zones.Where(z => z.Gens.Any(g => g.Op == 41)))
                    {
                        var at = z.Gens.FirstOrDefault(g => g.Op == 48);
                        if (at != null) at.Amt = (ushort)(short)((short)at.Amt + cb);
                        else if (gAt == null) z.Gens.Insert(z.Gens.Count(g => g.Op == 43 || g.Op == 44), new Gen(48, cb));
                    }
                }
                say("base: " + Path.GetFileName(basePath) + ", " + presets.Count + " presets (lowered " + OtherDb + " dB)");
            }

            var newData = new List<short[]>();   // appended after the base's sample data, each followed by 46 zero points
            uint pos = smplLen / 2;
            var cache = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase);
            foreach (var m in map)
            {
                int prog = (int)m[0], shift = (int)m[2]; string sfz = Path.Combine(vscoDir, (string)m[1]); double trim = (double)m[3];
                if (only != null && !only.Contains(prog)) continue;
                if (!File.Exists(sfz)) throw new Exception("not found: " + sfz + " (give the folder that holds VSCO 2's .sfz files)");
                var inst = new Item { Name = Trunc(Path.GetFileNameWithoutExtension(sfz)) };
                int used = 0, skipped = 0; double lost = 0;
                foreach (var r in ParseSfz(sfz))
                {
                    if (Get(r, "seq_position", 1) > 1 || Get(r, "lorand", 0) > 0 || r.ContainsKey("sw_last")) { skipped++; continue; }
                    string folder = (r.ContainsKey("default_path") ? r["default_path"] : "").Replace('\\', Path.DirectorySeparatorChar);
                    string wav = Path.Combine(Path.Combine(vscoDir, folder), r["sample"].Replace('\\', Path.DirectorySeparatorChar));
                    double vol = GetD(r, "volume", 0) + trim;
                    string key = wav + "|" + vol.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    int[] ids;
                    if (!cache.TryGetValue(key, out ids))
                    {
                        float[] fl, fr; uint rate; ReadWav(wav, out fl, out fr, out rate);
                        var chans = fr == null ? new[] { fl } : new[] { fl, fr };
                        double g = Math.Pow(10, vol / 20), peak = 1;
                        foreach (var ch in chans) foreach (var v in ch) peak = Math.Max(peak, Math.Abs(v * g));
                        double scale = Math.Min(1.0, 32767 / peak);
                        lost = Math.Max(lost, -20 * Math.Log10(scale));
                        string nm = "v" + shdrs.Count.ToString("x5") + Path.GetFileNameWithoutExtension(wav);
                        int first = shdrs.Count;
                        for (int c = 0; c < chans.Length; c++)
                        {
                            var src = chans[c]; var d = new short[src.Length];
                            for (int i = 0; i < src.Length; i++) d[i] = (short)Math.Max(-32768, Math.Min(32767, Math.Round(src[i] * g * scale)));
                            bool isR = c == 1;
                            shdrs.Add(new Shdr { Name = Trunc(nm.Substring(0, Math.Min(nm.Length, 18)) + (chans.Length == 1 ? "" : isR ? "R" : "L")), Start = pos, End = pos + (uint)d.Length, LStart = pos, LEnd = pos + (uint)d.Length - 1, Rate = rate, Pitch = 60, Corr = 0,
                                Link = (ushort)(chans.Length == 1 ? 0 : isR ? first : first + 1), Type = (ushort)(chans.Length == 1 ? 1 : isR ? 2 : 4) });
                            newData.Add(d); pos += (uint)d.Length + 46;
                        }
                        ids = chans.Length == 1 ? new[] { first } : new[] { first, first + 1 };
                        cache[key] = ids;
                    }
                    int lo = Get(r, "lokey", 0) + shift, hi = Get(r, "hikey", 127) + shift, root = Get(r, "pitch_keycenter", 60) + shift;
                    if (hi < 0) { skipped++; continue; }
                    lo = Math.Max(0, lo); hi = Math.Min(127, hi);
                    double rel = GetD(r, "ampeg_release", 0.001), att = GetD(r, "ampeg_attack", 0.001);
                    int tune = Get(r, "tune", 0);
                    for (int c = 0; c < ids.Length; c++)
                    {
                        var z = new Zone();
                        z.Gens.Add(new Gen(43, lo | (hi << 8)));
                        z.Gens.Add(new Gen(44, Get(r, "lovel", 0) | (Get(r, "hivel", 127) << 8)));
                        if (ids.Length == 2) z.Gens.Add(new Gen(17, c == 0 ? -500 : 500));
                        z.Gens.Add(new Gen(34, TimeCents(att)));
                        z.Gens.Add(new Gen(38, TimeCents(rel)));
                        if (tune != 0) z.Gens.Add(new Gen(52, tune));
                        z.Gens.Add(new Gen(58, Math.Max(0, Math.Min(127, root))));
                        z.Gens.Add(new Gen(53, ids[c]));
                        inst.Zones.Add(z);
                    }
                    used++;
                }
                if (inst.Zones.Count == 0) throw new Exception(sfz + ": no regions");
                int ii = insts.Count; insts.Add(inst);
                var old = presets.FirstOrDefault(p => p.Bank == 0 && p.Prog == prog);
                var pz = new Zone(); pz.Gens.Add(new Gen(41, ii));
                var np = new Item { Name = Trunc("VSCO " + inst.Name), Prog = prog, Bank = 0, Tail = new byte[12], Zones = new List<Zone> { pz } };
                int vLo = inst.Zones.Min(z => z.Gens[0].Amt & 255), vHi = inst.Zones.Max(z => z.Gens[0].Amt >> 8), filled = 0;
                // keys below and above VSCO's range keep the base preset's own recordings (Sonatina fills in, note by note)
                if (old != null)
                {
                    var glob = old.Zones.Count > 0 && !old.Zones[0].Gens.Any(g => g.Op == 41) ? old.Zones[0] : null;
                    foreach (var oz in old.Zones.Where(z => z.Gens.Any(g => g.Op == 41)))
                        foreach (var span in new[] { new[] { 0, vLo - 1 }, new[] { vHi + 1, 127 } })
                        {
                            var kr = oz.Gens.FirstOrDefault(g => g.Op == 43) ?? (glob == null ? null : glob.Gens.FirstOrDefault(g => g.Op == 43));
                            int lo2 = Math.Max(span[0], kr == null ? 0 : kr.Amt & 255), hi2 = Math.Min(span[1], kr == null ? 127 : kr.Amt >> 8);
                            if (lo2 > hi2) continue;
                            var z = new Zone();
                            z.Gens.Add(new Gen(43, lo2 | (hi2 << 8)));
                            var rest = new List<Gen>();
                            if (glob != null) foreach (var g in glob.Gens.Where(g => g.Op != 43 && !oz.Gens.Any(h => h.Op == g.Op))) rest.Add(new Gen(g.Op, g.Amt));
                            foreach (var g in oz.Gens.Where(g => g.Op != 43)) rest.Add(new Gen(g.Op, g.Amt));
                            var vr = rest.FirstOrDefault(g => g.Op == 44); if (vr != null) { rest.Remove(vr); z.Gens.Add(vr); }
                            var ig = rest.First(g => g.Op == 41); rest.Remove(ig);
                            z.Gens.AddRange(rest); z.Gens.Add(ig);
                            z.Mods = oz.Mods; np.Zones.Add(z); filled++;
                        }
                    presets[presets.IndexOf(old)] = np;
                }
                else presets.Add(np);
                say(string.Format("preset {0,2}: {1} ({2} regions{3}), keys {4}-{5}{6}{7}", prog, Path.GetFileName(sfz), used, skipped > 0 ? ", " + skipped + " extra takes left out" : "", vLo, vHi,
                    old != null ? ", " + (old.Name ?? "") + " below/above" : "", lost > 0.05 ? string.Format(System.Globalization.CultureInfo.InvariantCulture, ", up to {0:0.0} dB of its trim limited by full scale", lost) : ""));
            }
            presets = presets.OrderBy(p => p.Bank).ThenBy(p => p.Prog).ToList();

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
            string tmp = outPath + ".part";
            using (var fs = File.Create(tmp))
            {
                var bw = new BinaryWriter(fs);
                bw.Write(A.GetBytes("RIFF")); bw.Write(0u); bw.Write(A.GetBytes("sfbk"));
                var inf = new MemoryStream(); inf.Write(A.GetBytes("INFO"), 0, 4);
                foreach (var kv in new[] { new[] { "ifil", null }, new[] { "isng", "EMU8000" }, new[] { "INAM", "Orchestra B (VSCO 2 CE + Sonatina)" },
                    new[] { "ICMT", "Built by Abend Orchestra (abendc build-orchestra-b). VSCO 2 Community Edition, Versilian Studios, CC0 1.0. Presets VSCO lacks, and keys outside its ranges: Sonatina Symphonic Orchestra (Mattias Westlund), Creative Commons Sampling Plus 1.0." } })
                {
                    byte[] d = kv[1] == null ? new byte[] { 2, 0, 1, 0 } : Pad0(kv[1]);
                    inf.Write(A.GetBytes(kv[0]), 0, 4); inf.Write(BitConverter.GetBytes(d.Length), 0, 4); inf.Write(d, 0, d.Length);
                }
                bw.Write(A.GetBytes("LIST")); bw.Write((uint)inf.Length); bw.Write(inf.ToArray());
                long total = smplLen + newData.Sum(d => (long)(d.Length + 46) * 2);
                if (total + 1000000 > uint.MaxValue) throw new Exception("sample data too large for one SF2");
                bw.Write(A.GetBytes("LIST")); bw.Write((uint)(4 + 8 + total)); bw.Write(A.GetBytes("sdta")); bw.Write(A.GetBytes("smpl")); bw.Write((uint)total);
                if (basePath != null)
                    using (var src = File.OpenRead(basePath)) { src.Position = smplPos; var buf = new byte[1 << 20]; long left = smplLen; while (left > 0) { int n = src.Read(buf, 0, (int)Math.Min(buf.Length, left)); if (n <= 0) throw new Exception("short read"); bw.Write(buf, 0, n); left -= n; } }
                foreach (var d in newData) { var b = new byte[(d.Length + 46) * 2]; Buffer.BlockCopy(d, 0, b, 0, d.Length * 2); bw.Write(b); }
                var pd = new MemoryStream(); pd.Write(A.GetBytes("pdta"), 0, 4);
                WriteHydra(pd, "phdr", "pbag", "pmod", "pgen", presets, true);
                WriteHydra(pd, "inst", "ibag", "imod", "igen", insts, false);
                var shb = new MemoryStream();
                foreach (var s in shdrs.Concat(new[] { new Shdr { Name = "EOS" } }))
                {
                    shb.Write(Pad(s.Name, 20), 0, 20); foreach (var v in new[] { s.Start, s.End, s.LStart, s.LEnd, s.Rate }) shb.Write(BitConverter.GetBytes(v), 0, 4);
                    shb.WriteByte(s.Pitch); shb.WriteByte((byte)s.Corr); shb.Write(BitConverter.GetBytes(s.Link), 0, 2); shb.Write(BitConverter.GetBytes(s.Type), 0, 2);
                }
                Sub(pd, "shdr", shb.ToArray());
                bw.Write(A.GetBytes("LIST")); bw.Write((uint)pd.Length); bw.Write(pd.ToArray());
                fs.Position = 4; bw.Write((uint)(fs.Length - 8));
            }
            if (File.Exists(outPath)) File.Delete(outPath);
            File.Move(tmp, outPath);
            return presets.Count;
        }

        static int TimeCents(double s) { return (int)Math.Round(1200 * Math.Log(Math.Max(0.001, s), 2)); }
        static int Get(Dictionary<string, string> r, string k, int d) { string v; if (!r.TryGetValue(k, out v)) return d; int i; return int.TryParse(v, out i) ? i : NoteNum(v, d); }
        static double GetD(Dictionary<string, string> r, string k, double d) { string v; double x; return r.TryGetValue(k, out v) && double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out x) ? x : d; }
        static int NoteNum(string v, int d)
        {
            var m = Regex.Match(v.Trim().ToLowerInvariant(), @"^([a-g])(#|b)?(-?\d)$"); if (!m.Success) return d;
            int pc = "c d ef g a b".IndexOf(m.Groups[1].Value[0]); if (m.Groups[2].Value == "#") pc++; if (m.Groups[2].Value == "b") pc--;
            return (int.Parse(m.Groups[3].Value) + 1) * 12 + pc;
        }

        // SFZ: <control> default_path; <global> and <group> opcodes are inherited by the regions that follow
        internal static List<Dictionary<string, string>> ParseSfz(string file)
        {
            var text = Regex.Replace(File.ReadAllText(file), @"//[^\n]*", "");
            var regions = new List<Dictionary<string, string>>();
            var control = new Dictionary<string, string>(); var global = new Dictionary<string, string>(); var group = new Dictionary<string, string>();
            Dictionary<string, string> cur = null;
            foreach (Match t in Regex.Matches(text, @"<(\w+)>|(\w+)=(.*?)(?=\s+\w+=|\s*<|\s*[\r\n]|$)"))
            {
                if (t.Groups[1].Success)
                {
                    string header = t.Groups[1].Value;
                    if (header == "control") cur = control = new Dictionary<string, string>();
                    else if (header == "global") { cur = global = new Dictionary<string, string>(); group = new Dictionary<string, string>(); }
                    else if (header == "group") cur = group = new Dictionary<string, string>();
                    else if (header == "region") { cur = new Dictionary<string, string>(control); foreach (var kv in global) cur[kv.Key] = kv.Value; foreach (var kv in group) cur[kv.Key] = kv.Value; regions.Add(cur); }
                    else cur = new Dictionary<string, string>();
                }
                else if (cur != null) cur[t.Groups[2].Value] = t.Groups[3].Value.Trim();
            }
            return regions.Where(r => r.ContainsKey("sample")).ToList();
        }

        static void ReadWav(string f, out float[] L, out float[] R, out uint rate)
        {
            var b = File.ReadAllBytes(f); int ch = 0, bits = 0, data = -1, dlen = 0; rate = 0;
            for (int o = 12; o + 8 <= b.Length;)
            {
                string id = A.GetString(b, o, 4); int len = BitConverter.ToInt32(b, o + 4);
                if (id == "fmt ") { ch = BitConverter.ToInt16(b, o + 10); rate = BitConverter.ToUInt32(b, o + 12); bits = BitConverter.ToInt16(b, o + 22); }
                if (id == "data") { data = o + 8; dlen = Math.Min(len, b.Length - data); break; }
                o += 8 + len + (len & 1);
            }
            if (data < 0 || (bits != 16 && bits != 24) || ch < 1 || ch > 2) throw new Exception(f + ": need 16- or 24-bit mono/stereo PCM");
            int bps = bits / 8, n = dlen / (bps * ch);
            L = new float[n]; R = ch == 2 ? new float[n] : null;   // on the 16-bit scale, keeping the 24-bit detail until the gain is applied
            for (int i = 0; i < n; i++)
                for (int c = 0; c < ch; c++)
                {
                    int o = data + (i * ch + c) * bps;
                    float v = bits == 16 ? BitConverter.ToInt16(b, o) : (b[o] | (b[o + 1] << 8) | ((sbyte)b[o + 2] << 16)) / 256f;
                    if (c == 0) L[i] = v; else R[i] = v;
                }
        }

        static List<Item> ReadItems(byte[] hdr, int size, byte[] bag, byte[] gen, byte[] mod, bool preset)
        {
            var items = new List<Item>(); int n = hdr.Length / size - 1;
            for (int i = 0; i < n; i++)
            {
                int o = i * size, bagStart = BitConverter.ToUInt16(hdr, o + (preset ? 24 : 20)), bagEnd = BitConverter.ToUInt16(hdr, o + size + (preset ? 24 : 20));
                var it = new Item { Name = Str(hdr, o, 20) };
                if (preset) { it.Prog = BitConverter.ToUInt16(hdr, o + 20); it.Bank = BitConverter.ToUInt16(hdr, o + 22); it.Tail = hdr.Skip(o + 26).Take(12).ToArray(); }
                for (int z = bagStart; z < bagEnd; z++)
                {
                    int g0 = BitConverter.ToUInt16(bag, z * 4), g1 = BitConverter.ToUInt16(bag, z * 4 + 4), m0 = BitConverter.ToUInt16(bag, z * 4 + 2), m1 = BitConverter.ToUInt16(bag, z * 4 + 6);
                    var zone = new Zone();
                    for (int g = g0; g < g1; g++) zone.Gens.Add(new Gen(BitConverter.ToUInt16(gen, g * 4), BitConverter.ToUInt16(gen, g * 4 + 2)));
                    for (int m = m0; m < m1; m++) zone.Mods.Add(mod.Skip(m * 10).Take(10).ToArray());
                    it.Zones.Add(zone);
                }
                items.Add(it);
            }
            return items;
        }

        static void WriteHydra(Stream pd, string hId, string bId, string mId, string gId, List<Item> items, bool preset)
        {
            var h = new MemoryStream(); var bag = new MemoryStream(); var mod = new MemoryStream(); var gen = new MemoryStream();
            int zi = 0, gi = 0, mi = 0;
            foreach (var it in items.Concat(new[] { new Item { Name = preset ? "EOP" : "EOI", Tail = new byte[12] } }))
            {
                h.Write(Pad(it.Name, 20), 0, 20);
                if (preset) { h.Write(BitConverter.GetBytes((ushort)it.Prog), 0, 2); h.Write(BitConverter.GetBytes((ushort)it.Bank), 0, 2); }
                h.Write(BitConverter.GetBytes((ushort)zi), 0, 2);
                if (preset) h.Write(it.Tail ?? new byte[12], 0, 12);
                foreach (var z in it.Zones)
                {
                    bag.Write(BitConverter.GetBytes((ushort)gi), 0, 2); bag.Write(BitConverter.GetBytes((ushort)mi), 0, 2);
                    foreach (var g in z.Gens) { gen.Write(BitConverter.GetBytes(g.Op), 0, 2); gen.Write(BitConverter.GetBytes(g.Amt), 0, 2); gi++; }
                    foreach (var m in z.Mods) { mod.Write(m, 0, 10); mi++; }
                    zi++;
                }
            }
            if (zi > 65535 || gi > 65535 || mi > 65535) throw new Exception("too many zones for one SF2");
            bag.Write(BitConverter.GetBytes((ushort)gi), 0, 2); bag.Write(BitConverter.GetBytes((ushort)mi), 0, 2);
            mod.Write(new byte[10], 0, 10); gen.Write(new byte[4], 0, 4);
            Sub(pd, hId, h.ToArray()); Sub(pd, bId, bag.ToArray()); Sub(pd, mId, mod.ToArray()); Sub(pd, gId, gen.ToArray());
        }

        static void Sub(Stream s, string id, byte[] d) { s.Write(A.GetBytes(id), 0, 4); s.Write(BitConverter.GetBytes(d.Length), 0, 4); s.Write(d, 0, d.Length); }
        static string Str(byte[] b, int o, int n) { var s = A.GetString(b, o, n); int z = s.IndexOf('\0'); return z >= 0 ? s.Substring(0, z) : s; }
        static string Trunc(string s) { return s.Length > 19 ? s.Substring(0, 19) : s; }
        static byte[] Pad(string s, int n) { var b = new byte[n]; var t = A.GetBytes(s ?? ""); Array.Copy(t, b, Math.Min(t.Length, n - 1)); return b; }
        static byte[] Pad0(string s) { var t = A.GetBytes(s); var b = new byte[(t.Length + 2) & ~1]; Array.Copy(t, b, t.Length); return b; }
    }
}

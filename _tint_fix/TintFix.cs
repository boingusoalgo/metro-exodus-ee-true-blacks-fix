// Metro Exodus Enhanced Edition - "true blacks" tint fix patcher.
// Zeroes the strength (alpha) of the pp_clr_add colour haze in every weather preset
// (photo-mode filters excluded), then repacks it as content_99.vfs0 and points content.vfx at it.
// C# 5 syntax only (compiled by Windows PowerShell's Add-Type).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

public static class TintFix
{
    const ushort FOLDER = 8;
    const string WEATHER = "content\\weather_handles_storage.bin";
    const string NEWPAK = "content_99.vfs0";
    static readonly Encoding L1 = Encoding.GetEncoding(28591); // latin-1

    // ---------------- vfx index ----------------
    class Pak { public string Name; public List<string> Levels = new List<string>(); public uint Chunk; }
    class Ent { public ushort Flags, Pak, N; public uint Off, Su, Sc, First; public byte[] Name; public byte Mask; public int Parent = -1; public string Path; }
    class Vfx { public uint Version, Comp; public string Cver; public byte[] Guid, Tail; public List<Pak> Paks = new List<Pak>(); public List<Ent> Ents = new List<Ent>(); }

    static ushort U16(byte[] d, int o) { return BitConverter.ToUInt16(d, o); }
    static uint U32(byte[] d, int o) { return BitConverter.ToUInt32(d, o); }
    static int IndexOfZero(byte[] d, int o) { int i = Array.IndexOf<byte>(d, 0, o); if (i < 0) throw new Exception("unterminated string"); return i; }
    static string Strz(byte[] d, ref int o) { int e = IndexOfZero(d, o); string s = L1.GetString(d, o, e - o); o = e + 1; return s; }

    static Vfx ParseVfx(byte[] d)
    {
        Vfx v = new Vfx(); int o = 0;
        v.Version = U32(d, o); o += 4; v.Comp = U32(d, o); o += 4;
        if (v.Version != 3 || v.Comp != 1) throw new Exception(string.Format("unsupported content.vfx (version {0}, compression {1})", v.Version, v.Comp));
        v.Cver = Strz(d, ref o);
        v.Guid = new byte[16]; Array.Copy(d, o, v.Guid, 0, 16); o += 16;
        uint npk = U32(d, o); o += 4; uint nf = U32(d, o); o += 4; uint ndup = U32(d, o); o += 4;
        if (ndup != 0) throw new Exception("unsupported content.vfx (duplicates table)");
        for (int i = 0; i < npk; i++)
        {
            Pak p = new Pak(); p.Name = Strz(d, ref o); uint nl = U32(d, o); o += 4;
            for (int j = 0; j < nl; j++) p.Levels.Add(Strz(d, ref o));
            p.Chunk = U32(d, o); o += 4; v.Paks.Add(p);
        }
        for (int i = 0; i < nf; i++)
        {
            Ent e = new Ent(); e.Flags = U16(d, o); o += 2;
            if ((e.Flags & FOLDER) == 0) { e.Pak = U16(d, o); e.Off = U32(d, o + 2); e.Su = U32(d, o + 6); e.Sc = U32(d, o + 10); o += 14; }
            else { e.N = U16(d, o); e.First = U32(d, o + 2); o += 6; }
            ushort h = U16(d, o); o += 2; int n = h & 0xFF; e.Mask = (byte)(h >> 8);
            e.Name = new byte[Math.Max(0, n - 1)];
            for (int k = 0; k < e.Name.Length; k++) e.Name[k] = (byte)(d[o + k] ^ e.Mask);
            o += n; v.Ents.Add(e);
        }
        v.Tail = new byte[d.Length - o]; Array.Copy(d, o, v.Tail, 0, v.Tail.Length);
        for (int i = 0; i < v.Ents.Count; i++)
        {
            Ent e = v.Ents[i];
            if ((e.Flags & FOLDER) != 0)
                for (uint c = e.First; c < e.First + e.N; c++) v.Ents[(int)c].Parent = i;
        }
        return v;
    }

    static void BuildPaths(Vfx v)
    {
        // parents first: compute recursively with memo
        for (int i = 0; i < v.Ents.Count; i++) PathOf(v, i);
    }
    static string PathOf(Vfx v, int i)
    {
        Ent e = v.Ents[i]; if (e.Path != null) return e.Path;
        string me = L1.GetString(e.Name);
        string par = e.Parent >= 0 ? PathOf(v, e.Parent) : "";
        e.Path = par.Length == 0 ? me : (me.Length == 0 ? par : par + "\\" + me);
        return e.Path;
    }

    static byte[] SerializeVfx(Vfx v)
    {
        MemoryStream ms = new MemoryStream(); BinaryWriter w = new BinaryWriter(ms);
        Action<string> strz = delegate (string s) { w.Write(L1.GetBytes(s)); w.Write((byte)0); };
        w.Write(v.Version); w.Write(v.Comp); strz(v.Cver); w.Write(v.Guid);
        w.Write((uint)v.Paks.Count); w.Write((uint)v.Ents.Count); w.Write((uint)0);
        foreach (Pak p in v.Paks) { strz(p.Name); w.Write((uint)p.Levels.Count); foreach (string s in p.Levels) strz(s); w.Write(p.Chunk); }
        foreach (Ent e in v.Ents)
        {
            w.Write(e.Flags);
            if ((e.Flags & FOLDER) == 0) { w.Write(e.Pak); w.Write(e.Off); w.Write(e.Su); w.Write(e.Sc); }
            else { w.Write(e.N); w.Write(e.First); }
            if (e.Name.Length == 0) { w.Write((ushort)1); w.Write((byte)0); }
            else
            {
                w.Write((ushort)((e.Mask << 8) | ((e.Name.Length + 1) & 0xFF)));
                foreach (byte b in e.Name) w.Write((byte)(b ^ e.Mask));
                w.Write((byte)0);
            }
        }
        w.Write(v.Tail); w.Flush(); return ms.ToArray();
    }

    // ---------------- LZ4 stream ----------------
    static byte[] Unstream(byte[] src, int usize)
    {
        byte[] dst = new byte[usize]; int dp = 0, o = 0;
        while (o < src.Length && dp < usize)
        {
            int bs = (int)U32(src, o), bu = (int)U32(src, o + 4); o += 8;
            int i = o, end = o + bs - 8, dend = dp + bu;
            while (i < end)
            {
                int t = src[i++]; int lit = t >> 4;
                if (lit == 15) { int b; do { b = src[i++]; lit += b; } while (b == 255); }
                Array.Copy(src, i, dst, dp, lit); i += lit; dp += lit;
                if (dp >= dend || i >= end) break;
                int off = src[i] | (src[i + 1] << 8); i += 2;
                int ml = (t & 15) + 4;
                if ((t & 15) == 15) { int b; do { b = src[i++]; ml += b; } while (b == 255); }
                int p = dp - off; for (int k = 0; k < ml; k++) dst[dp++] = dst[p++];
            }
            if (dp != dend) throw new Exception("LZ4 block size mismatch");
            o = end;
        }
        if (dp != usize) throw new Exception("LZ4 total size mismatch");
        return dst;
    }

    // ---------------- weather storage ----------------
    static readonly Dictionary<string, int> KNOWN = new Dictionary<string, int> {
        { "u8", 1 }, { "bool", 1 }, { "u16", 2 }, { "u32", 4 }, { "fp32", 4 }, { "vec4f", 16 }, { "choose", 0 } };

    class Walker
    {
        public byte[] D; public string Preset; public List<string> Path = new List<string>();
        public int Changed, Presets; bool hit;
        static bool Printable(byte c) { return (c >= 0x20 && c < 0x7F) || (c >= 0xA1 && c != 0xAD); }
        bool IsField(int p, int end)
        {
            int e = Array.IndexOf<byte>(D, 0, p); if (e < 0 || e == p) return false;
            for (int i = p; i < e; i++) if (!Printable(D[i])) return false;
            int q = e + 1; if (q >= end) return false;
            int e2 = Array.IndexOf<byte>(D, 0, q); if (e2 < 0) return false;
            string t = L1.GetString(D, q, e2 - q);
            return KNOWN.ContainsKey(t) || t == "stringz" || t == "array";
        }
        public int Body(int p, int end)
        {
            while (p < end)
            {
                if (IsField(p, end))
                {
                    string n = Strz(D, ref p); string t = Strz(D, ref p);
                    if (t == "array") { Path.Add(n); p = Section(p); Path.RemoveAt(Path.Count - 1); }
                    else if (t == "stringz") { Strz(D, ref p); }
                    else
                    {
                        if (t == "fp32" && n == "value") Leaf(p);
                        p += KNOWN[t];
                    }
                }
                else p = Section(p);
            }
            if (p != end) throw new Exception("weather section overrun in " + Preset);
            return p;
        }
        int Section(int o)
        {
            uint size = U32(D, o + 4); int b = o + 8; int end = b + (int)size;
            if (D[b] != 3) throw new Exception("unexpected section flags in " + Preset);
            int p = b + 1; string name = Strz(D, ref p);
            Path.Add(name); Body(p, end); Path.RemoveAt(Path.Count - 1);
            return end;
        }
        // path: pp_clr_add / channels / channels / rec_0003 / keys / keys / rec_xxxx  -> field "value"
        void Leaf(int off)
        {
            if (Path.Count != 7 || Path[0] != "pp_clr_add" || Path[1] != "channels" || Path[2] != "channels"
                || Path[3] != "rec_0003" || Path[4] != "keys" || Path[5] != "keys") return;
            if (Preset.StartsWith("photo_mode\\", StringComparison.OrdinalIgnoreCase)) return;
            if (BitConverter.ToSingle(D, off) != 0f)
            {
                D[off] = 0; D[off + 1] = 0; D[off + 2] = 0; D[off + 3] = 0;
                Changed++; if (!hit) { hit = true; Presets++; }
            }
        }
        public int RunAll()
        {
            if (D.Length < 10 || D[0] != 'A' || D[1] != 'V' || D[2] != 'E' || D[3] != 'R') throw new Exception("weather file header not recognised");
            uint cnt = U32(D, 6); int o = 10;
            for (int i = 0; i < cnt; i++)
            {
                uint size = U32(D, o + 4); int b = o + 8; int end = b + (int)size;
                int p = b; Preset = Strz(D, ref p);
                if (D[p] != 3) throw new Exception("unexpected preset flags in " + Preset); p++;
                hit = false; Path.Clear(); Body(p, end); o = end;
            }
            if (o != D.Length) throw new Exception("weather file did not parse to its end");
            return (int)cnt;
        }
    }

    // ---------------- main ----------------
    static void Log(string s) { Console.WriteLine(s); }

    // mode "apply": patch the game in place.  mode "test": read the backup, write results to _tint_fix\test.
    public static int Run(string gameDir, string toolDir, string mode)
    {
        string vfxPath = Path.Combine(gameDir, "content.vfx");
        bool test = mode == "test";
        string srcVfx = test ? Path.Combine(toolDir, "backup\\content.vfx.original") : vfxPath;
        string outDir = test ? Path.Combine(toolDir, "test") : gameDir;

        byte[] orig = File.ReadAllBytes(srcVfx);
        Vfx v = ParseVfx(orig);
        foreach (Pak p in v.Paks)
            if (string.Equals(p.Name, NEWPAK, StringComparison.OrdinalIgnoreCase))
            { Log("The tint fix is already applied to this content.vfx. Nothing to do."); return 0; }

        byte[] round = SerializeVfx(v);
        if (!Same(round, orig)) throw new Exception("content.vfx could not be rebuilt exactly; format may have changed. Nothing was modified.");
        Log("content.vfx read OK (" + v.Ents.Count + " entries, version " + v.Cver + ")");

        BuildPaths(v);
        Ent we = null;
        foreach (Ent e in v.Ents) if ((e.Flags & FOLDER) == 0 && string.Equals(e.Path, WEATHER, StringComparison.OrdinalIgnoreCase)) { we = e; break; }
        if (we == null) throw new Exception("weather file not found in content.vfx");
        string pakFile = Path.Combine(gameDir, v.Paks[we.Pak].Name);
        byte[] comp = new byte[we.Sc];
        using (FileStream fs = File.OpenRead(pakFile))
        {
            fs.Seek(we.Off, SeekOrigin.Begin); int n = 0;
            while (n < comp.Length) { int r = fs.Read(comp, n, comp.Length - n); if (r <= 0) throw new Exception("short read from " + pakFile); n += r; }
        }
        byte[] weather = we.Sc == we.Su ? comp : Unstream(comp, (int)we.Su);
        Log("weather data read OK (" + weather.Length + " bytes from " + v.Paks[we.Pak].Name + ")");

        Walker w = new Walker(); w.D = weather; int presets = w.RunAll();
        Log(string.Format("weather presets: {0}; haze strength keys zeroed: {1} in {2} presets", presets, w.Changed, w.Presets));
        if (w.Changed == 0) throw new Exception("no haze values found to change; nothing was modified.");

        // new index pointing the weather entry at content_99.vfs0
        uint maxChunk = 0; foreach (Pak p in v.Paks) maxChunk = Math.Max(maxChunk, p.Chunk);
        Pak np = new Pak(); np.Name = NEWPAK; np.Chunk = maxChunk + 1; v.Paks.Add(np);
        we.Pak = (ushort)(v.Paks.Count - 1); we.Off = 8; we.Su = (uint)weather.Length; we.Sc = (uint)weather.Length;
        byte[] newVfx = SerializeVfx(v);
        byte[] pak = new byte[weather.Length + 8]; Array.Copy(weather, 0, pak, 8, weather.Length);

        // self-check the new index before writing anything
        Vfx chk = ParseVfx(newVfx); BuildPaths(chk);
        foreach (Ent e in chk.Ents)
            if ((e.Flags & FOLDER) == 0 && string.Equals(e.Path, WEATHER, StringComparison.OrdinalIgnoreCase))
                if (chk.Paks[e.Pak].Name != NEWPAK || e.Off != 8 || e.Sc != weather.Length) throw new Exception("self-check of new index failed; nothing was modified.");

        Directory.CreateDirectory(outDir);
        if (!test)
        {
            string bdir = Path.Combine(toolDir, "backup"); Directory.CreateDirectory(bdir);
            File.WriteAllBytes(Path.Combine(bdir, "content.vfx.original"), orig);
            Log("backed up original content.vfx to _tint_fix\\backup\\content.vfx.original");
        }
        string pakOut = Path.Combine(outDir, NEWPAK), vfxOut = Path.Combine(outDir, "content.vfx");
        File.WriteAllBytes(pakOut + ".tmp", pak); File.WriteAllBytes(vfxOut + ".tmp", newVfx);
        if (File.Exists(pakOut)) File.Delete(pakOut); File.Move(pakOut + ".tmp", pakOut);
        if (File.Exists(vfxOut)) File.Delete(vfxOut); File.Move(vfxOut + ".tmp", vfxOut);
        if (!Same(File.ReadAllBytes(vfxOut), newVfx)) throw new Exception("written content.vfx did not verify");
        Log(test ? "TEST OK - results written to _tint_fix\\test (game files untouched)." : "Tint fix applied.");
        return 0;
    }

    static bool Same(byte[] a, byte[] b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }
}

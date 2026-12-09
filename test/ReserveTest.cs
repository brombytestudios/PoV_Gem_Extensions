// Offline-Pruefung der festen Eitr-Reserve (PoVGemLevels 1.4.1): ruft PoVs echtes GemBoard.ReserveOf mit echten PoV-Gems und
// eigenen Gems auf, wendet danach den ReservePostfix des Plugins an und vergleicht mit dem erwarteten festen Wert.
// Startet nichts vom Spiel. Bauen: csc /target:exe /platform:x64 /r:<BepInEx.dll> ReserveTest.cs
// Aufruf: ReserveTest.exe <Plugin-DLL> <PoV-DLL> <Suchordner...>
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;

// 2.4.0 (T1): PoVs GemCatalog laedt ausserhalb von Unity nicht (TypeInitializationException im statischen Konstruktor); bis 2.3.6
// stuerzte der Test deshalb beim ersten GemCatalog.S ab. Ersatz wie in TagsTest: die Fabriken S und A bauen PoVs echte GemDef
// ohne Katalog, Find liefert die fuenf PoV-Gems, die der Test braucht, mit den Kennwerten, auf die es ankommt (Rolle, Gifts,
// per-support). Geprueft wird damit GEs Seite (ReservePostfix, feste Werte, Aufschlaege der Supports), PoVs Seite ist wie
// bisher nachgerechnet (PovReserveOf).
public static class FakeCat
{
    public static Type DefType;
    public static int Made;
    static readonly Dictionary<string, object> pov = new Dictionary<string, object>();
    const BindingFlags I = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    static object New(string id, string name, int role, string glyph, string text)
    {
        object d = Activator.CreateInstance(DefType, true);
        Put(d, "Id", id); Put(d, "Name", name); Put(d, "Glyph", glyph); Put(d, "Text", text);
        FieldInfo fr = DefType.GetField("Role", I);
        fr.SetValue(d, Enum.ToObject(fr.FieldType, role));
        Made++;
        return d;
    }
    // wie GemCatalog.S(id, name, accepts, glyph, text): Support
    public static object S(string id, string name, object accepts, string glyph, string text)
    {
        object d = New(id, name, 2, glyph, text);
        Put(d, "Accepts", accepts);
        return d;
    }
    // wie GemCatalog.A(id, name, tags, glyph, text): Aura
    public static object A(string id, string name, object tags, string glyph, string text)
    {
        object d = New(id, name, 3, glyph, text);
        FieldInfo ft = DefType.GetField("Tags", I) ?? DefType.GetField("OwnTags", I);
        if (ft != null) ft.SetValue(d, tags);
        return d;
    }
    // PoV-Gems des Tests: alle Auren mit Anteil 0,125 am vollen Eitr; Circle of Gifts rechnet je Support 6 statt 5
    public static object Find(string id)
    {
        object d;
        if (pov.TryGetValue(id, out d)) return d;
        bool support = id.StartsWith("support-", StringComparison.Ordinal);
        d = New(id, id, support ? 2 : 3, "v2:fire", "");
        if (!support)
        {
            Num(d, "reserve-share", 0.125f);
            if (id == "activate-aura") { Put(d, "Gifts", true); Num(d, "per-support", 6f); }
        }
        pov[id] = d;
        return d;
    }
    static void Num(object d, string name, float v)
    {
        ((List<KeyValuePair<string, float>>)DefType.GetField("Params", I).GetValue(d)).Add(new KeyValuePair<string, float>(name, v));
    }
    static void Put(object d, string f, object v)
    {
        FieldInfo fi = DefType.GetField(f, I);
        if (fi != null) fi.SetValue(d, v);
    }
}

static class ReserveTest
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static Type p, tNode, tGi, tMods;
    static FieldInfo fGem, fMods, fSup, fDef, fRank, fCost;
    static MethodInfo reserveOf, post, find;
    static int bad, cases;

    static void Set(string name, object v) { p.GetField(name, S).SetValue(null, v); }
    static object Get(string name) { return p.GetField(name, S).GetValue(null); }

    static int Main(string[] args)
    {
        for (int i = 2; i < args.Length; i++) dirs.Add(args[i]);
        AppDomain.CurrentDomain.AssemblyResolve += Resolve; // vor dem ersten Zugriff auf BepInEx-Typen (Body)
        return Body(args);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string[] args)
    {
        Assembly pov = Assembly.LoadFrom(args[1]);
        Assembly pl = Assembly.LoadFrom(args[0]);
        p = pl.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin", true);
        Set("log", new BepInEx.Logging.ManualLogSource("test"));

        Type tCat = pov.GetType("PassiveTree.Gems.GemCatalog", true), tDef = pov.GetType("PassiveTree.Gems.GemDef", true);
        tNode = pov.GetType("PassiveTree.Gems.Node", true); tGi = pov.GetType("PassiveTree.Gems.GemInstance", true);
        tMods = pov.GetType("PassiveTree.Gems.SupportMods", true);
        Type tBoard = pov.GetType("PassiveTree.Gems.GemBoard", true);
        fGem = tNode.GetField("Gem"); fMods = tNode.GetField("Mods"); fSup = tNode.GetField("Supports");
        fDef = tGi.GetField("Def"); fRank = tGi.GetField("Rank"); fCost = tMods.GetField("CostMore");
        FieldInfo fId = tDef.GetField("Id");
        FakeCat.DefType = tDef;
        find = typeof(FakeCat).GetMethod("Find"); // 2.4.0: Ersatz-Katalog
        reserveOf = tBoard.GetMethod("ReserveOf", S);
        post = p.GetMethod("ReservePostfix", S);
        Console.WriteLine("ReservePostfix: " + post + " / GemBoard.ReserveOf: " + reserveOf);

        Set("tGemDef", tDef); Set("tNode", tNode); Set("tStat", pov.GetType("PassiveTree.Stat", true));
        Set("nodeGem", (Func<object, object>)(n => fGem.GetValue(n)));
        Set("giDef", (Func<object, object>)(g => fDef.GetValue(g)));
        Set("giRank", (Func<object, int>)(g => (int)fRank.GetValue(g)));
        Set("defId", (Func<object, string>)(d => (string)fId.GetValue(d)));
        Set("fNodeMods", fMods); Set("fCostMore", fCost); Set("fNodeSupports", fSup);
        // GemDef.P und GemCatalog.Value lesen ueber PassiveTree.Tunables, das unter .NET Framework nicht laedt. Ersatz: dieselben
        // Werte roh aus GemDef.Params (Standardwerte, keine Tunable-Ueberschreibung), Nachteile wie GemCatalog.Soften.
        Set("mDefP", typeof(ReserveTest).GetMethod("FakeP", S));
        Set("mCatValue", typeof(ReserveTest).GetMethod("FakeValue", S));
        Set("tTag", pov.GetType("PassiveTree.Gems.Tag", true));
        Set("mCatS", typeof(FakeCat).GetMethod("S"));
        Set("mCatA", typeof(FakeCat).GetMethod("A"));
        Set("mCatFind", typeof(FakeCat).GetMethod("Find"));
        Set("mDefNum", tDef.GetMethod("Num", new[] { typeof(string), typeof(float), typeof(bool) }));
        Set("mDefDrawback", tDef.GetMethod("Drawback", new[] { typeof(string), typeof(float), typeof(bool) }));
        Set("fDefFlavor", tDef.GetField("Flavor"));

        // Config wie im Plugin (Werte aus der Tabelle Reserves)
        string cfgPath = Path.Combine(Path.GetTempPath(), "povgemlevels-reservetest.cfg");
        if (File.Exists(cfgPath)) File.Delete(cfgPath);
        var cfg = new ConfigFile(cfgPath, false);
        Set("cfgCutLevels", cfg.Bind("0", "cut", true, "test")); // 2.0.0: Schneiden nach Charakterlevel
        Set("fDefLevel", tDef.GetField("Level"));
        var byId = (IDictionary)Get("reserveById");
        var expected = new Dictionary<string, float>();
        var povIds = new List<string>();
        foreach (object r in (Array)Get("Reserves"))
        {
            Type rt = r.GetType();
            string id = (string)rt.GetField("Id").GetValue(r);
            float eitr = (float)rt.GetField("Eitr").GetValue(r);
            byId[id] = cfg.Bind("4 - Eitr reserve", id, eitr, "test");
            expected[id] = eitr;
            if ((bool)rt.GetField("Pov").GetValue(r)) povIds.Add(id);
        }

        // Eigene Supports und zwei eigene Auren wie im Plugin anlegen (PoVs Katalog-Fabrik, ohne Registrierung)
        var supByDef = (IDictionary)Get("supportByDef");
        var sup = new Dictionary<string, object>();
        foreach (object s in (Array)Get("Supports"))
        {
            object d = p.GetMethod("MakeSupportDef", S).Invoke(null, new[] { s });
            supByDef[d] = s;
            sup[(string)s.GetType().GetField("Id").GetValue(s)] = d;
        }
        var own = new Dictionary<string, object>();
        foreach (object a in (Array)Get("Auras"))
        {
            string id = (string)a.GetType().GetField("Id").GetValue(a);
            if (id == "senf-life-aura" || id == "senf-fire-aura" || id == "senf-crit-aura")
                own[id] = p.GetMethod("MakeAuraDef", S).Invoke(null, new[] { a });
        }

        const float full = 200f;
        Console.WriteLine("PoV-Auren (Rang 1, Effizienz 0, volles Eitr " + full + "):");
        foreach (string id in povIds)
        {
            object def = find.Invoke(null, new object[] { id });
            if (def == null) { Console.WriteLine("  FEHLT im Katalog: " + id); bad++; continue; }
            Check(id, def, 1, 0f, full, 1f, expected[id], null);
        }
        Console.WriteLine("Eigene Auren:");
        foreach (KeyValuePair<string, object> kv in own) Check(kv.Key, kv.Value, 1, 0f, full, 1f, expected[kv.Key], null);

        Console.WriteLine("Supports und Faktoren:");
        object rune = find.Invoke(null, new object[] { "rune-aura" }), gifts = find.Invoke(null, new object[] { "activate-aura" });
        object steadfast = find.Invoke(null, new object[] { "endurance-aura" }), heart = find.Invoke(null, new object[] { "support-heart" });
        // PoV-Support: PoV rechnet 5 je Verbindung (gem.board.support-reserve), daran aendert sich nichts
        Check("Rune Veil + Blazing Heart (PoV-Support)", rune, 1, 0f, full, 1f, 25f + 5f, new object[] { heart, 1 });
        Check("Rune Veil + Kindled Will R1", rune, 1, 0f, full, 1f, 25f + 5f + 10f, new object[] { sup["senf-kindled-will"], 1 });
        Check("Rune Veil + Kindled Will R5", rune, 1, 0f, full, 1f, 25f + 5f + 8f, new object[] { sup["senf-kindled-will"], 5 });
        Check("Rune Veil + Far Reach R1 + Battle Hymn R5", rune, 1, 0f, full, 1f, 25f + 5f + 5f + 5f + 4f,
              new object[] { sup["senf-far-reach"], 1 }, new object[] { sup["senf-battle-hymn"], 5 });
        Check("Rune Veil + Lingering Echo (kein Eitr-Aufschlag)", rune, 1, 0f, full, 1f, 25f + 5f, new object[] { sup["senf-lingering-echo"], 1 });
        Check("Circle of Gifts + Kindled Will R1 (PoV: 6 je Support)", gifts, 1, 0f, full, 1f, 50f + 6f + 10f, new object[] { sup["senf-kindled-will"], 1 });
        Check("Steadfast Circle, Effizienz 0,5", steadfast, 1, 0.5f, full, 1f, 50f * 0.5f, null);
        Check("Rune Veil + Kindled Will R1, CostMore 1,5", rune, 1, 0f, full, 1.5f, (25f + 5f + 10f) * 1.5f, new object[] { sup["senf-kindled-will"], 1 });
        Check("Rune Veil, volles Eitr 1000 (unabhaengig vom Eitr)", rune, 1, 0f, 1000f, 1f, 25f, null);
        Check("Hawk's Eye + Far Reach R1", own["senf-crit-aura"], 1, 0f, full, 1f, 50f + 5f + 5f,
              new object[] { sup["senf-far-reach"], 1 });
        // Keine Aura: bleibt wie bei PoV
        float before;
        float after = Run(heart, 1, 0f, full, 1f, out before, null);
        cases++;
        Console.WriteLine((Math.Abs(after - before) < 0.001f ? "  ok   " : "  FALSCH ") + "Blazing Heart (keine Aura): PoV " + before + " -> " + after);
        if (Math.Abs(after - before) >= 0.001f) bad++;

        // Tooltip-Zeile: ReserveRows ersetzt nur die Reserve-Zeile
        var rows = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("Capacity", "3"), new KeyValuePair<string, string>("Eitr reserve", "25%") };
        var outRows = (IEnumerable<KeyValuePair<string, string>>)p.GetMethod("ReserveRows", S).Invoke(null, new object[] { rows, "Eitr reserve", "50" });
        string shown = "";
        foreach (KeyValuePair<string, string> kv in outRows) shown += kv.Key + ": " + kv.Value + "; ";
        cases++;
        bool rowsOk = shown == "Capacity: 3; Eitr reserve: 50; ";
        Console.WriteLine((rowsOk ? "  ok   " : "  FALSCH ") + "Tooltip-Zeilen: " + shown);
        if (!rowsOk) bad++;

        Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle)" : "FEHLER: " + bad + " von " + cases);
        return bad;
    }

    static float Run(object def, int rank, float eff, float full, float costMore, out float povValue, object[][] supports)
    {
        object node = NewNode(def, rank);
        fCost.SetValue(fMods.GetValue(node), costMore);
        if (supports != null)
        {
            var list = (IList)fSup.GetValue(node);
            foreach (object[] s in supports) list.Add(NewNode(s[0], (int)s[1]));
        }
        povValue = PovReserveOf(node, eff, full);
        object[] a = { node, eff, full, povValue };
        current = def; // FakeP liest die Aura, die der Postfix gerade rechnet
        post.Invoke(null, a);
        current = null;
        return (float)a[3];
    }

    static void Check(string what, object def, int rank, float eff, float full, float costMore, float want, params object[][] supports)
    {
        cases++;
        float pov;
        float got = Run(def, rank, eff, full, costMore, out pov, supports);
        bool ok = Math.Abs(got - want) < 0.001f;
        Console.WriteLine((ok ? "  ok   " : "  FALSCH ") + what + ": PoV bisher " + pov + " -> jetzt " + got + (ok ? "" : " (erwartet " + want + ")"));
        if (!ok) bad++;
    }

    // PoVs GemBoard.ReserveOf (6.0.16) nachgerechnet, weil PassiveTree.Tunables unter .NET Framework nicht laedt (TypeLoadException
    // ueber TreasureMaps). IL: share x max(0, full) + (Gifts ? per-support : gem.board.support-reserve = 5) x Supports
    // [+ Malice-Zuschlaege, hier ohne Flueche], danach x CostMore x max(0,1; 1 - eff), mindestens 0.
    static float PovReserveOf(object node, float eff, float full)
    {
        object def = fDef.GetValue(fGem.GetValue(node));
        float v = Raw(def, "reserve-share") * Math.Max(0f, full);
        bool gifts = (bool)def.GetType().GetField("Gifts").GetValue(def);
        float perSupport = gifts ? Raw(def, "per-support") : 5f;
        v += perSupport * ((IList)fSup.GetValue(node)).Count;
        v *= (float)fCost.GetValue(fMods.GetValue(node));
        v *= Math.Max(0.1f, 1f - eff);
        return Math.Max(0f, v);
    }

    static object current;

    static float Raw(object def, string name)
    {
        foreach (KeyValuePair<string, float> kv in (List<KeyValuePair<string, float>>)def.GetType().GetField("Params").GetValue(def))
            if (kv.Key == name) return kv.Value;
        return 0f;
    }

    static float FakeP(string name) { return Raw(current, name); }

    static float FakeValue(object def, string param, int rank)
    {
        float v = Raw(def, param);
        int above = Math.Max(0, Math.Min(4, rank - 1));
        if (((HashSet<string>)def.GetType().GetField("Drawbacks").GetValue(def)).Contains(param)) return v * Math.Max(0f, 1f - 0.05f * above);
        return v * (1f + 0.1f * above);
    }

    static object NewNode(object def, int rank)
    {
        object node = Activator.CreateInstance(tNode);
        fMods.SetValue(node, Activator.CreateInstance(tMods));
        object gi = Activator.CreateInstance(tGi);
        fDef.SetValue(gi, def);
        fRank.SetValue(gi, rank);
        fGem.SetValue(node, gi);
        return node;
    }

    static Assembly Resolve(object s, ResolveEventArgs e)
    {
        string name = new AssemblyName(e.Name).Name + ".dll";
        foreach (string d in dirs)
        {
            string hit = null;
            try { foreach (string f in Directory.GetFiles(d, name, SearchOption.AllDirectories)) { hit = f; break; } }
            catch (Exception) { }
            if (hit != null) return Assembly.LoadFrom(hit);
        }
        return null;
    }
}

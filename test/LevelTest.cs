// Offline-Pruefung des Level-Deckels (PoVGemLevels 1.5.0): ruft LevelOf/XpLevel/TryRaise des Plugins mit Ersatz-Gems auf. PoVs
// GemPlayer.ResolveNow laedt offline nicht (Tunables/Player), deshalb rechnet der Test die Kapazitaet wie PoV mit den Kosten,
// die das Plugin in SetCap setzt: Grundkosten x (1 + Kosten je Level x (Level - 5)), ueber Kapazitaet = belegt > Kapazitaet + 0,001.
// Bauen: csc /target:exe /platform:x64 /r:<BepInEx.dll> LevelTest.cs ; Aufruf: LevelTest.exe <Plugin-DLL> <Suchordner...>
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;

public sealed class FakeGem
{
    public string Iid;
    public int Rank = 5;
    public float BaseCost;
}

public static class LevelTest
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static Type p;
    static int bad, cases, trials;
    public static object state = new object();       // Ersatz fuer GemPlayer.state
    static readonly List<FakeGem> board = new List<FakeGem>();
    static float capacity;

    static int Main(string[] args)
    {
        for (int i = 1; i < args.Length; i++) dirs.Add(args[i]);
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        return Body(args);
    }

    static void Ok(bool ok, string what)
    {
        cases++;
        if (!ok) bad++;
        Console.WriteLine((ok ? "  ok   " : "  FALSCH ") + what);
    }

    // 1.6.0: GemLevelFromXp hat eine Ueberladung (Hoechstlevel je Gem); nach Name und Zahl der Argumente waehlen
    static object Call(string name, params object[] a)
    {
        foreach (MethodInfo m in p.GetMethods(S))
            if (m.Name == name && m.GetParameters().Length == a.Length) return m.Invoke(null, a);
        throw new MissingMethodException(name);
    }
    static int LevelOf(FakeGem g) { return (int)Call("LevelOf", g); }
    static int XpLevel(FakeGem g) { return (int)Call("XpLevel", g); }
    static int TryRaise(FakeGem g) { return (int)Call("TryRaise", g); }

    // Ersatz fuer GemPlayer.ResolveNow / Scheme.OverCapacity (statisch: Invoke ignoriert das Ziel)
    public static object FakeResolveNow(object st) { trials++; return st; }
    public static bool FakeOver()
    {
        float gemCost = (float)p.GetField("gemCost", S).GetValue(null), used = 0f;
        foreach (FakeGem g in board) used += g.BaseCost * (1f + gemCost * Math.Max(0, LevelOf(g) - 5));
        return used > capacity + 0.001f;
    }

    static float XpFor(int level) // Erfahrung von Level 5 bis 'level' laut Plugin-Tabelle
    {
        var need = (float[])p.GetField("needGem", S).GetValue(null);
        float x = 0f;
        for (int l = 5; l < level; l++) x += need[l];
        return x;
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string[] args)
    {
        Assembly pl = Assembly.LoadFrom(args[0]);
        p = pl.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin", true);
        p.GetField("log", S).SetValue(null, new BepInEx.Logging.ManualLogSource("test"));
        string path = Path.Combine(Path.GetTempPath(), "povgemlevels-leveltest.cfg");
        if (File.Exists(path)) File.Delete(path);
        var cfgFile = new ConfigFile(path, false);
        Call("BindConfig", cfgFile); // setzt gemOn, gemMax 15 (2.0.5), gemCost 0,13333
        Ok((int)p.GetField("gemMax", S).GetValue(null) == 15, "2.0.5: Standard-Hoechstlevel durch XP 15 (wie PoVs Skill-Gems)");
        // Die Kapazitaets-Faelle unten sind fuer Hoechstlevel 20 (Tempered Facet 25) geschrieben: per Config wie ein Server
        cfgFile[new ConfigDefinition("2 - Gem levels", "Max XP level")].BoxedValue = 20;
        p.GetField("giIid", S).SetValue(null, (Func<object, string>)(o => ((FakeGem)o).Iid));
        p.GetField("giRank", S).SetValue(null, (Func<object, int>)(o => ((FakeGem)o).Rank));
        // 2.0.0: Gem-Level nur fuer Gems mit Hoechstrang 5 (OwnLevels); Ersatz-Def als solcher vorgemerkt
        object fakeDef = new object();
        p.GetField("giDef", S).SetValue(null, (Func<object, object>)(o => fakeDef));
        ((System.Collections.IDictionary)p.GetField("levelsByDef", S).GetValue(null))[fakeDef] = true;
        p.GetField("fPlayerState", S).SetValue(null, typeof(LevelTest).GetField("state"));
        p.GetField("mResolveNow", S).SetValue(null, typeof(LevelTest).GetMethod("FakeResolveNow"));
        p.GetField("mCapOver", S).SetValue(null, typeof(LevelTest).GetMethod("FakeOver"));
        p.GetField("capCheckOff", S).SetValue(null, false);
        Call("GemLevelFromXp", 0f, 0f, 0f); // baut needGem
        var xp = (Dictionary<string, float>)p.GetField("xpByIid", S).GetValue(null);
        var grant = (Dictionary<string, int>)p.GetField("grantByIid", S).GetValue(null);
        var cache = (Dictionary<string, int>)p.GetField("levelCache", S).GetValue(null);
        Console.WriteLine("gemMax " + p.GetField("gemMax", S).GetValue(null) + ", gemCost " + p.GetField("gemCost", S).GetValue(null) +
                          ", XP 5->10: " + XpFor(10));

        // 1) Kapazitaet 7, zwei Gems mit Grundkosten 3 auf Level 5 (6 belegt). A sammelt XP fuer Level 10.
        var a = new FakeGem { Iid = "A", BaseCost = 3f };
        var b = new FakeGem { Iid = "B", BaseCost = 3f };
        board.Add(a); board.Add(b);
        capacity = 7f;
        grant["A"] = 5; grant["B"] = 5; // Gems aus 1.5.0 (Stand gesetzt)
        xp["A"] = XpFor(10) + 1f;
        cache.Clear();
        Ok(LevelOf(a) == 5 && XpLevel(a) == 10, "A: XP fuer Level 10, Stand 5 -> Level " + LevelOf(a) + ", XP-Level " + XpLevel(a));
        int got = TryRaise(a);
        Ok(LevelOf(a) == 7 && got == 2 && !FakeOver(), "Kapazitaet 7: A steigt nur bis Level 7 (3 x 1,27 + 3 = 6,8), Level 8 waere 7,2 -> Level " + LevelOf(a));
        Ok(XpLevel(a) == 10 && Math.Abs(xp["A"] - (XpFor(10) + 1f)) < 0.01f, "XP bleiben vollstaendig erhalten (XP-Level weiter 10)");

        // 2) Kapazitaet waechst auf 10 (z. B. Azure Expanse gestiegen): A steigt weiter bis zum XP-Level
        capacity = 10f;
        got = TryRaise(a);
        Ok(LevelOf(a) == 10 && got == 3 && !FakeOver(), "Kapazitaet 10: A steigt nach bis Level 10 (3 x 1,67 + 3 = 8) -> Level " + LevelOf(a));

        // 3) B sammelt XP fuer Level 20, Kapazitaet reicht nur fuer wenig: B haelt, A verliert nichts
        xp["B"] = XpFor(20) + 5f;
        cache.Remove("B");
        got = TryRaise(b);
        Ok(LevelOf(b) == 10 && LevelOf(a) == 10 && !FakeOver(),
           "B mit XP fuer Level 20 bei Kapazitaet 10: B nur bis " + LevelOf(b) + " (zusammen " + Used() + "), A bleibt auf " + LevelOf(a));

        // 4) Gem aus der Zeit vor 1.5.0 (kein Stand): behaelt sein XP-Level, auch wenn das Board dann ueber der Kapazitaet liegt
        var c = new FakeGem { Iid = "C", BaseCost = 3f };
        board.Add(c);
        xp["C"] = XpFor(12) + 1f;
        Ok(LevelOf(c) == 12 && grant.ContainsKey("C") && grant["C"] == 12, "alter Gem ohne Stand: Level " + LevelOf(c) + " bleibt (Stand " + grant["C"] + " gesetzt)");
        Ok(FakeOver(), "dieses Board liegt jetzt ueber der Kapazitaet (" + Used() + " von 10): wie bisher, nichts wird abgesenkt");
        xp["C"] = XpFor(13) + 1f;
        cache.Remove("C");
        got = TryRaise(c);
        Ok(LevelOf(c) == 12 && got == 0, "ueber der Kapazitaet steigt kein Gem weiter (C bleibt 12, XP-Level " + XpLevel(c) + ")");

        // 5) Kapazitaetspruefung fehlt (PoV geaendert): Verhalten wie bis 1.4.2, kein Deckel
        p.GetField("capCheckOff", S).SetValue(null, true);
        got = TryRaise(b);
        Ok(LevelOf(b) == 20, "ohne PoVs ResolveNow (capCheckOff): kein Deckel, B -> " + LevelOf(b));
        p.GetField("capCheckOff", S).SetValue(null, false);

        // 6) Rang unter 5 oder Gem-Level aus: Stand spielt keine Rolle
        var d = new FakeGem { Iid = "D", Rank = 3, BaseCost = 1f };
        Ok(LevelOf(d) == 3, "Rang-3-Gem: Level = Rang (" + LevelOf(d) + ")");

        // 7) 1.6.0 Tempered Facet: Aura E hat XP fuer Level 25, Kapazitaet reicht
        board.Clear();
        capacity = 1000f;
        var eg = new FakeGem { Iid = "E", BaseCost = 1f };
        board.Add(eg);
        grant["E"] = 20;
        xp["E"] = XpFor(25) + 1f;
        cache.Clear();
        Ok(LevelOf(eg) == 20 && XpLevel(eg) == 20, "ohne Tempered Facet: Level " + LevelOf(eg) + " (XP fuer 25 liegen bereit)");
        var tempered = (HashSet<string>)p.GetField("temperedIids", S).GetValue(null);
        tempered.Add("E");
        cache.Clear();
        got = TryRaise(eg);
        Ok(LevelOf(eg) == 25 && got == 5, "mit Tempered Facet auf Hoechstlevel: E steigt bis " + LevelOf(eg));
        MethodInfo drop = p.GetMethod("TemperDrop", S);
        tempered.Clear();
        drop.Invoke(null, new object[] { "E" }); // wie UpdateTempered, wenn die Aura den Facet verliert
        cache.Clear();
        Ok(LevelOf(eg) == 20 && grant["E"] == 20 && xp["E"] > XpFor(25), "Facet weg: E wirkt als Level " + LevelOf(eg) + ", Stand auf 20, XP fuer 25 bleiben");
        tempered.Add("E");
        cache.Clear();
        Ok(LevelOf(eg) == 20, "Facet wieder dran: erst Level " + LevelOf(eg) + " (kein Sprung ueber die Kapazitaet)");
        got = TryRaise(eg);
        Ok(LevelOf(eg) == 25 && got == 5, "Kapazitaet reicht: E steigt ueber den Level-Deckel zurueck auf " + LevelOf(eg));
        tempered.Clear();
        drop.Invoke(null, new object[] { "E" });
        capacity = 2f + 3f * 0.5f; // knapp: nur wenige Stufen ueber 20 passen
        tempered.Add("E");
        cache.Clear();
        got = TryRaise(eg);
        Ok(LevelOf(eg) < 25 && LevelOf(eg) >= 20 && !FakeOver(), "Kapazitaet knapp: E steigt nur bis " + LevelOf(eg) + ", Board bleibt in der Kapazitaet (" + Used() + ")");
        tempered.Clear();
        cache.Clear();
        capacity = 1000f;
        // 2.4.2: Klemmen gegen das Kippen ueber Level 20 (PoVs Kostensenkung "cheaper", Grundwert 25 %, Thrifty Facet)
        Func<int, float> raw = l => (float)Call("RankValue", 0.25f, l, 0.1f);
        Func<int, float> cheap = l => (float)Call("CostCutClamp", raw(l));
        Ok(Math.Abs(raw(20) - 0.725f) < 1e-5f && Math.Abs(raw(30) - 0.975f) < 1e-5f && raw(31) >= 0.99999f && raw(32) > 1f,
           "2.4.2 ohne Klemme: Kostensenkung 72,5 % bei Level 20, 97,5 % bei 30, 100 % bei 31, darueber mehr (Level 31: " + raw(31) + ", 32: " + raw(32) + ")");
        bool same = true;
        for (int l = 6; l <= 30; l++) if (Math.Abs(cheap(l) - raw(l)) > 1e-6f) same = false;
        Ok(same, "2.4.2 Klemme Kostensenkung: bis einschliesslich Level 30 aendert sich kein Wert");
        Ok(Math.Abs(cheap(31) - 0.975f) < 1e-6f && Math.Abs(cheap(32) - 0.975f) < 1e-6f && Math.Abs(cheap(60) - 0.975f) < 1e-6f && Math.Abs(cheap(1000) - 0.975f) < 1e-6f,
           "2.4.2 Klemme Kostensenkung: ueber Level 30 gilt der Wert von Level 30 (97,5 %): Level 31 " + cheap(31) + ", Level 60 " + cheap(60));
        Ok(1f - cheap(60) > 0f && (1f - cheap(60)) * (1f - cheap(60)) > 0f && 1f - cheap(60) < 0.03f,
           "2.4.2 CostMore = 1 - Senkung bleibt ueber 0, auch mit zwei solchen Supports (kein Vorzeichenwechsel, Kosten und Reserve nie 0)");
        Ok((float)Call("CostCutClamp", 2.5f) == 0.975f && (float)Call("CostCutClamp", 0.3f) == 0.3f && (float)Call("CostCutClamp", -0.2f) == -0.2f,
           "2.4.2 Klemme greift nur nach oben (auch bei anderer 'Strength per level' nie ueber 97,5 %)");
        MethodInfo vc = p.GetMethod("ValueClampPostfix", S);
        object[] a1 = { "cheaper", 1.2f }, a2 = { "more", 1.2f }, a3 = { null, 1.2f };
        if (vc != null) { vc.Invoke(null, a1); vc.Invoke(null, a2); vc.Invoke(null, a3); }
        Ok(vc != null && (float)a1[1] == 0.975f && (float)a2[1] == 1.2f && (float)a3[1] == 1.2f, "2.4.2 Postfix an GemCatalog.Value klemmt nur den Wert 'cheaper'");
        Ok((float)Call("CostMoreSafe", -0.4f) == 0f && (float)Call("CostMoreSafe", 0f) == 0f && (float)Call("CostMoreSafe", 0.025f) == 0.025f &&
           (float)Call("CostMoreSafe", 1.5f) == 1.5f && (float)Call("CostMoreSafe", float.NaN) == 1f,
           "2.4.2 Kosten-Faktor in GEs Reserve und Gem-Karte: nie negativ, Werte ab 0 unveraendert, NaN zaehlt als 1");

        Console.WriteLine("  Probe-Rechnungen: " + trials);

        Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle)" : "FEHLER: " + bad + " von " + cases);
        return bad;
    }

    static string Used()
    {
        float gemCost = (float)p.GetField("gemCost", S).GetValue(null), used = 0f;
        foreach (FakeGem g in board) used += g.BaseCost * (1f + gemCost * Math.Max(0, LevelOf(g) - 5));
        return used.ToString("0.##");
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

// Offline-Pruefung 2.0.5 (Entscheidung des Nutzers 04.12.2026: "aehnlich zum neuen PoV-System"):
// (1) WorkingLevel = Clamp(XP-Level + Baum-Bonus, 1, XP-Hoechstlevel + 5) wie PoVs GemLevels.Working fuer Skill-Gems,
// (2) TreeLevel = Max(0, Floor(Stat + 0,001)) wie PoVs GemLevels.Bonus,
// (3) Config "Max XP level" Standard 15, gemMax 15,
// (4) im IL: EffRank nutzt TreeBonus und WorkingLevel, SetCap nutzt XpRank (Baum-Level kosten nichts), WorkingPostfix ohne
//     Rang-5-Sperre, InitEffects bindet GemLevels.ChipsOf / StatSet.Get / Stat GemLevel,
// (5) Schneide-Tabelle: Gems mit PoV-Gegenstueck auf dessen Stufe, alle Stufen auf PoVs Leiter, Text "Cut levels" sagt "sofort".
// Bauen: csc /target:exe /platform:x64 /r:<BepInEx.dll> /r:<Mono.Cecil.dll> PovSystemTest.cs
// Aufruf: PovSystemTest.exe <Plugin-DLL> <Suchordner...> (BepInEx\core, Jotunn, ...\Managed)
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;
using Mono.Cecil;
using Mono.Cecil.Cil;

public static class PovSystemTest
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    const string Plugin = "Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin";
    static int bad, cases;
    static Type p;

    static int Main(string[] args)
    {
        for (int i = 1; i < args.Length; i++) dirs.Add(args[i]);
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        try { return Body(args); }
        catch (Exception e) { Console.WriteLine("  FEHLER " + e); return 2; }
    }

    static Assembly Resolve(object s, ResolveEventArgs e)
    {
        string n = new AssemblyName(e.Name).Name + ".dll";
        foreach (string d in dirs) { string f = Path.Combine(d, n); if (File.Exists(f)) return Assembly.LoadFrom(f); }
        return null;
    }

    static void Ok(bool ok, string what)
    {
        cases++;
        if (!ok) bad++;
        Console.WriteLine((ok ? "  ok   " : "  FALSCH ") + what);
    }

    static object Call(string m, params object[] a) { return p.GetMethod(m, S).Invoke(null, a); }
    static int W(int xl, int tree, int max) { return (int)Call("WorkingLevel", xl, tree, max); }
    static int T(float v) { return (int)Call("TreeLevel", v); }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string[] args)
    {
        string dll = args[0];
        Assembly pl = Assembly.LoadFrom(dll);
        p = pl.GetType(Plugin, true);
        Console.WriteLine("Plugin " + p.GetField("PluginVersion", S).GetValue(null) + ", " + dll);
        Ok(new Version((string)p.GetField("PluginVersion", S).GetValue(null)) >= new Version(2, 0, 5), "Version ab 2.0.5");

        // 1) WorkingLevel
        // 2.4.0 (Nutzer 07.12.2026 "Wie PoV aufheben"): kein Deckel mehr bei XP-Hoechstlevel + 5; XP-Level bleibt beim Hoechstlevel
        bool v240 = new Version((string)p.GetField("PluginVersion", S).GetValue(null)) >= new Version(2, 4, 0);
        if (v240)
        {
            Ok(W(15, 0, 15) == 15 && W(15, 3, 15) == 18 && W(15, 5, 15) == 20 && W(15, 9, 15) == 24 && W(15, 12, 15) == 27,
               "XP 15 + Bonus 0/3/5/9/12 -> 15/18/20/24/27 (2.4.0: kein Deckel, wie PoV 7.4.0)");
            Ok(W(3, 2, 15) == 5 && W(20, 9, 20) == 29 && W(20, 5, 20) == 25, "Rang 3 + 2 -> 5; Tempered Facet: XP 20 + 9 -> 29, + 5 -> 25");
            Ok(W(40, 0, 15) == 15 && W(40, 6, 15) == 21, "XP-Level ueber dem Hoechstlevel zaehlt nur bis zum Hoechstlevel (40 -> 15, mit Bonus 6 -> 21)");
            Ok(W(15, 45, 15) == 60 && W(15, 1000, 15) == 1015, "Bonus 45 -> Level 60, Bonus 1000 -> 1015: keine Obergrenze, kein Ueberlauf");
        }
        else
        Ok(W(15, 0, 15) == 15 && W(15, 3, 15) == 18 && W(15, 5, 15) == 20 && W(15, 9, 15) == 20, "XP 15 + Baum 0/3/5/9 -> 15/18/20/20 (Deckel 15 + 5)");
        Ok(W(10, 2, 15) == 12 && W(5, 0, 15) == 5, "XP 10 + Baum 2 -> 12, Rang 5 ohne Baum -> 5");
        Ok(W(3, 2, 15) == 5 && W(1, 0, 15) == 1 && W(0, 0, 15) == 1, "unter Rang 5: Rang 3 + Baum 2 -> 5 (wie PoV), nie unter 1");
        if (!v240) Ok(W(20, 5, 20) == 25 && W(20, 9, 20) == 25, "Tempered Facet: XP-Hoechstlevel 20 -> Deckel 25");
        Ok(W(12, -4, 15) == 12, "negativer Baum-Wert zaehlt als 0");

        // 2) TreeLevel
        Ok(T(0f) == 0 && T(0.999f) == 1 && T(1f) == 1 && T(2.4f) == 2 && T(-3f) == 0, "TreeLevel: Floor(Wert + 0,001), nicht unter 0 (0,999 -> 1 wie PoV)");

        // 3) Config
        p.GetField("log", S).SetValue(null, new BepInEx.Logging.ManualLogSource("test"));
        string path = Path.Combine(Path.GetTempPath(), "povgemlevels-povsystemtest.cfg");
        if (File.Exists(path)) File.Delete(path);
        var cfg = new ConfigFile(path, false);
        Call("BindConfig", cfg);
        Ok(cfg.ContainsKey(new ConfigDefinition("2 - Gem levels", "Max XP level")) && (int)p.GetField("gemMax", S).GetValue(null) == 15,
           "Config 'Max XP level' gebunden, gemMax = " + p.GetField("gemMax", S).GetValue(null));
        string cutText = cfg[new ConfigDefinition("0 - Unlock", "Cut levels")].Description.Description;
        Ok(cutText.Contains("Aus: alle sofort") && !cutText.Contains("ab Level 3"), "Text 'Cut levels': aus = sofort");

        // 4) IL
        HashSet<string> eff = AllCalls(dll, "EffRank");
        Ok(eff.Contains(Plugin + "::TreeBonus") && eff.Contains(Plugin + "::WorkingLevel"), "EffRank rechnet mit TreeBonus und WorkingLevel");
        HashSet<string> cap = AllCalls(dll, "SetCap");
        Ok(cap.Contains(Plugin + "::XpRank") && !cap.Contains(Plugin + "::EffRank"), "SetCap (Kapazitaet) nutzt XpRank, nicht EffRank: Baum-Level kosten nichts");
        Ok(!LoadsConst(dll, "WorkingPostfix", 5), "WorkingPostfix ohne Rang-5-Sperre (Baum-Bonus auch unter Rang 5)");
        HashSet<string> tip = AllCalls(dll, "RowsPostfix"), item = AllCalls(dll, "EffRankOfItem");
        tip.UnionWith(AllCalls(dll, "LevelLine")); // 2.3.6: die Level-Zeile steht in einer eigenen Funktion (auch fuer PoVs Gem-Karte)
        Ok(tip.Contains(Plugin + "::TreeBonus") && item.Contains(Plugin + "::TreeBonus"), "Tooltip und Item-Rang zeigen den Baum-Bonus");
        HashSet<string> init = Strings(dll, "InitEffects");
        Ok(init.Contains("PassiveTree.Gems.GemLevels") && init.Contains("ChipsOf") && init.Contains("GemLevel") && init.Contains("PassiveTree.StatSet"),
           "InitEffects bindet GemLevels.ChipsOf, StatSet.Get und Stat GemLevel");

        // 5) Schneide-Tabelle
        var cut = (Dictionary<string, int>)p.GetField("CutLevels", S).GetValue(null);
        var ladder = new HashSet<int> { 3, 8, 14, 20, 30, 45, 60, 80, 90, 100, 115, 125 };
        bool onLadder = true;
        foreach (KeyValuePair<string, int> kv in cut) if (!ladder.Contains(kv.Value)) { onLadder = false; Console.WriteLine("    nicht auf der Leiter: " + kv.Key + " " + kv.Value); }
        Ok(onLadder && cut.Count >= 70, "alle " + cut.Count + " Stufen liegen auf PoVs Leiter");
        var want = new Dictionary<string, int>
        {
            { "senf-tailwind-aura", 30 }, { "senf-winter-aura", 115 }, { "senf-thunder-aura", 14 }, { "senf-pyre-aura", 45 },
            { "senf-kindled-will", 60 }, { "senf-far-reach", 8 }, { "senf-lingering-echo", 3 }, { "senf-hair-trigger", 14 },
            { "senf-twin-echo", 45 }, { "senf-narrow-focus", 8 }, { "senf-frost-infusion", 60 }, { "senf-storm-infusion", 60 },
            { "senf-thousand-edges", 45 }, { "senf-phantom-host", 45 }, { "senf-quiet-mind", 14 },
            { "senf-kill-poisoned", 125 }, { "senf-kill-chilled", 125 }, { "senf-kill-shocked", 125 },
            { "senf-skyfall", 90 }, { "senf-bog-breath", 45 }, { "senf-fenrir-pup", 80 }, { "senf-ravens-cry", 30 },
            { "senf-rune-ward", 20 }, { "senf-ymirs-rift", 30 }, { "senf-einherjar-blades", 30 }, { "senf-wraith-stars", 30 },
        };
        int miss = 0;
        foreach (KeyValuePair<string, int> kv in want)
        {
            int v;
            if (!cut.TryGetValue(kv.Key, out v) || v != kv.Value) { miss++; Console.WriteLine("    " + kv.Key + ": " + (cut.ContainsKey(kv.Key) ? v.ToString() : "fehlt") + " statt " + kv.Value); }
        }
        Ok(miss == 0, "26 Gems mit PoV-Gegenstueck stehen auf dessen Stufe");

        Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle)" : bad + " von " + cases + " FALSCH");
        return bad == 0 ? 0 : 1;
    }

    static HashSet<string> AllCalls(string dll, string method)
    {
        var s = new HashSet<string>();
        using (AssemblyDefinition asm = AssemblyDefinition.ReadAssembly(dll))
        {
            TypeDefinition t = asm.MainModule.GetType(Plugin);
            foreach (MethodDefinition md in t.Methods)
                if (md.Name == method && md.HasBody)
                    foreach (Instruction ins in md.Body.Instructions)
                    { var mr = ins.Operand as MethodReference; if (mr != null) s.Add(mr.DeclaringType.FullName + "::" + mr.Name); }
        }
        return s;
    }

    // true, wenn die Methode die Ganzzahl-Konstante value laedt (ldc.i4.5 bzw. ldc.i4 value)
    static bool LoadsConst(string dll, string method, int value)
    {
        using (AssemblyDefinition asm = AssemblyDefinition.ReadAssembly(dll))
        {
            TypeDefinition t = asm.MainModule.GetType(Plugin);
            foreach (MethodDefinition md in t.Methods)
                if (md.Name == method && md.HasBody)
                    foreach (Instruction ins in md.Body.Instructions)
                    {
                        if (ins.OpCode == OpCodes.Ldc_I4_5 && value == 5) return true;
                        if ((ins.OpCode == OpCodes.Ldc_I4 || ins.OpCode == OpCodes.Ldc_I4_S) && Convert.ToInt32(ins.Operand) == value) return true;
                    }
        }
        return false;
    }

    static HashSet<string> Strings(string dll, string method)
    {
        var s = new HashSet<string>();
        using (AssemblyDefinition asm = AssemblyDefinition.ReadAssembly(dll))
        {
            TypeDefinition t = asm.MainModule.GetType(Plugin);
            var types = new List<TypeDefinition> { t };
            types.AddRange(t.NestedTypes);
            foreach (TypeDefinition ty in types)
                foreach (MethodDefinition md in ty.Methods)
                    if ((ty == t ? md.Name == method : md.Name.StartsWith("<" + method + ">")) && md.HasBody)
                        foreach (Instruction ins in md.Body.Instructions) { var str = ins.Operand as string; if (str != null) s.Add(str); }
        }
        return s;
    }
}

// Offline-Pruefung Nachlegen und Tempo der Geisterwaffen (2.0.2 / 1.6.2, Wuensche des Nutzers 04.12.2026):
// (1) StackNew: jede Ausloesung bringt die normale Anzahl dazu bis zur Obergrenze, (2) Folge von Ausloesungen,
// (3) Kreisbahn und Bogen-Plaetze stecken nicht ineinander, (4) Schwert-Zeiten schneller als bis 2.0.1/1.6.1,
// (5) Config-Obergrenzen 10/5 und Knob "limit", (6) im IL: SummonBlades/SummonBows nutzen StackNew/Renew und ueberspringen die
// Ruhezeit bei aktiven Waffen, BladeTick sucht auch aus dem Rueckweg (BladeSeek).
// Bauen: csc /target:exe /platform:x64 /r:<BepInEx.dll> /r:<Mono.Cecil.dll> GhostStackTest.cs
// Aufruf: GhostStackTest.exe <Plugin-DLL> <Suchordner...> (BepInEx\core, Jotunn, ...\Managed)
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;
using Mono.Cecil;
using Mono.Cecil.Cil;

public static class GhostStackTest
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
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
    static int New(int live, int want, int limit) { return (int)Call("StackNew", live, want, limit); }
    static float K(string name) { return Convert.ToSingle(p.GetField(name, S).GetValue(null)); }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string[] args)
    {
        Assembly pl = Assembly.LoadFrom(args[0]);
        p = pl.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin", true);
        Console.WriteLine("Plugin " + p.GetField("PluginVersion", S).GetValue(null) + ", " + args[0]);
        bool have = p.GetMethod("StackNew", S) != null && p.GetMethod("OrbitRadius", S) != null && p.GetMethod("BowSide", S) != null;
        Ok(have, "StackNew, OrbitRadius, BowSide/BowHeight vorhanden");

        if (have)
        {
            // 1) Einzelfaelle
            Ok(New(0, 2, 10) == 2, "keine aktiv, 2 gewollt, Grenze 10: 2 neu");
            Ok(New(8, 2, 10) == 2, "8 aktiv: 2 neu");
            Ok(New(9, 2, 10) == 1, "9 aktiv: 1 neu (1 wird erneuert)");
            Ok(New(10, 2, 10) == 0, "10 aktiv: 0 neu (2 werden erneuert)");
            Ok(New(12, 2, 10) == 0, "12 aktiv (Grenze per Config gesenkt): 0 neu");
            Ok(New(0, 4, 12) == 4 && New(10, 4, 12) == 2, "Thousand Edges Rang 5: 4 je Ausloesung, Grenze 12");
            Ok(New(0, 1, 5) == 1 && New(4, 3, 5) == 1, "Boegen: 1 je Ausloesung, mit Phantom Host 3 bis Grenze 5");
            Ok(New(3, 0, 10) == 0, "nichts gewollt: 0");

            // 2) Folge: sechs Ausloesungen kurz hintereinander, Schwerter (2 je Ausloesung, Grenze 10)
            int live = 0; var seq = new List<int>(); int renewed = 0;
            for (int i = 0; i < 6; i++) { int f = New(live, 2, 10); renewed += Math.Min(2 - f, live); live += f; seq.Add(live); }
            Ok(string.Join(",", seq) == "2,4,6,8,10,10" && renewed == 2, "Folge 6 Ausloesungen: " + string.Join(",", seq) + ", erneuert " + renewed);

            // 3) Abstaende
            bool orbitOk = true; float worst = 99f;
            for (int n = 1; n <= 22; n++)
            {
                float r = (float)Call("OrbitRadius", n);
                float gap = n > 1 ? 2f * (float)Math.PI * r / n : 99f;
                if (n <= 4 && Math.Abs(r - 1.2f) > 0.001f) orbitOk = false;
                worst = Math.Min(worst, gap);
            }
            Ok(orbitOk && worst >= 0.55f, "Kreisbahn: bis 4 Schwerter 1,2 m wie bisher, Abstand bis 22 Schwerter mindestens " + worst.ToString("0.00") + " m");
            float bowWorst = 99f;
            for (int a = 0; a < 10; a++)
                for (int b = a + 1; b < 10; b++)
                {
                    float dx = (float)Call("BowSide", a) - (float)Call("BowSide", b), dy = (float)Call("BowHeight", a) - (float)Call("BowHeight", b);
                    bowWorst = Math.Min(bowWorst, (float)Math.Sqrt(dx * dx + dy * dy));
                }
            Ok(bowWorst >= 0.45f, "Bogen-Plaetze 0-9: kleinster Abstand " + bowWorst.ToString("0.00") + " m");
            Ok((float)Call("BowSide", 0) == 0.95f && (float)Call("BowSide", 1) == -0.95f && (float)Call("BowHeight", 2) == 2.5f,
               "Bogen-Plaetze 0-2 wie bisher (rechts, links, ueber dem Kopf)");
        }

        // 4) Tempo der Schwerter
        if (p.GetField("BladeEvery", S) != null)
        {
            Console.WriteLine("    Schwerter: erster Stoss " + K("BladeFirst") + " s + " + K("BladeStagger") + " s je Schwert, danach alle " +
                              K("BladeEvery") + " s, Suche alle " + K("BladeIdleScan") + " s, Stoss " + K("BladeLunge") + " m/s, Rueckweg " + K("BladeReturn") + " m/s");
            Ok(K("BladeFirst") < 0.4f && K("BladeStagger") < 0.3f && K("BladeEvery") < 1.2f && K("BladeIdleScan") < 0.5f &&
               K("BladeLunge") > 16f && K("BladeReturn") > 12f, "Schwerter schneller als bis 2.0.1/1.6.1 (0,4 + 0,3 s, 1,2 s, 0,5 s, 16 und 12 m/s)");
        }
        else Ok(false, "Schwert-Zeiten (BladeEvery ...) fehlen");

        // 5) Config-Obergrenzen
        string path = Path.Combine(Path.GetTempPath(), "povgemlevels-stacktest.cfg");
        if (File.Exists(path)) File.Delete(path);
        var cfg = new ConfigFile(path, false);
        MethodInfo bind = p.GetMethod("BindGhostConfig", S);
        bind.Invoke(null, new object[] { cfg });
        ConfigEntry<float> bl, bo;
        bool hasB = cfg.TryGetEntry<float>("8 - Geisterwaffen 1.6.0", "Einherjar Blades limit", out bl);
        bool hasO = cfg.TryGetEntry<float>("8 - Geisterwaffen 1.6.0", "Phantom Bows limit", out bo);
        Ok(hasB && hasO && bl.Value == 10f && bo.Value == 5f, "Config: Einherjar Blades limit " + (hasB ? bl.Value.ToString() : "fehlt") +
           ", Phantom Bows limit " + (hasO ? bo.Value.ToString() : "fehlt") + " (erwartet 10 und 5)");

        // 6) IL
        bool f1, f2, f3; var c1 = Calls(args[0], "SummonBlades", out f1); var c2 = Calls(args[0], "SummonBows", out f2); var c3 = Calls(args[0], "BladeTick", out f3);
        Ok(f1 && c1.Contains("StackNew") && c1.Contains("Renew") && c1.Contains("Alive") && c1.Contains("Resting"), "SummonBlades: Alive, Resting, StackNew, Renew");
        Ok(f2 && c2.Contains("StackNew") && c2.Contains("Renew") && c2.Contains("Alive") && c2.Contains("Resting"), "SummonBows: Alive, Resting, StackNew, Renew");
        Ok(!c1.Contains("Trim") && !c2.Contains("Trim"), "kein Trim mehr (alt: aeltestes weicht je neuem Ruf)");
        Ok(f3 && c3.Contains("BladeSeek") && c3.Contains("OrbitRadius"), "BladeTick: BladeSeek und OrbitRadius");
        bool knobs; var ck = Calls(args[0], "ApplyGhostKnobs", out knobs);
        Ok(knobs && Strings(args[0], "ApplyGhostKnobs").Contains("limit"), "ApplyGhostKnobs setzt den Knob \"limit\"");

        // 7) 2.0.3 / 1.6.3 (Entscheidungen des Nutzers 04.12.2026)
        bool fs, fb, fh, fp, ft;
        var cs = Calls(args[0], "ThrowStars", out fs); var cb = Calls(args[0], "BowTick", out fb); var ch = Calls(args[0], "ShotHit", out fh);
        Ok(fs && fb && cs.Contains("ShotHit") && cb.Contains("ShotHit"), "Sterne und Geisterpfeile bauen ihren Treffer ueber ShotHit");
        Ok(fh && Fields(args[0], "ShotHit").Contains("mCastBuild"), "ShotHit nimmt GemCast.Build (mCastBuild), Copy nur als Rueckfall");
        var cp = Calls(args[0], "SummonPup", out fp);
        Ok(fp && cp.Contains("MinionDamageFactor") && cp.Contains("PupNote"), "Fenrir's Pup: Biss mit MinionDamageFactor, Diagnose ueber PupNote");
        // 2.0.4: CloudTick gibt es nicht mehr (Bog Breath ohne Wolke); Bezug ist ShaftTick im selben PackTick
        HashSet<string> tickC = CallerOf(args[0], "ShaftTick"), tickP = CallerOf(args[0], "PupWatchTick");
        Ok(tickC.Count > 0 && tickC.SetEquals(tickP), "PupWatchTick laeuft im selben Tick wie ShaftTick (" + string.Join(",", tickP) + ")");
        Ok(Math.Abs((float)Call("MinionDamageFactor") - 1f) < 0.0001f, "MinionDamageFactor ohne PoV-Werte: 1");
        long bladeTags = -1; string pupText = "";
        foreach (object fx in (Array)p.GetField("Effects", S).GetValue(null))
        {
            string id = (string)fx.GetType().GetField("Id").GetValue(fx);
            if (id == "senf-einherjar-blades") bladeTags = Convert.ToInt64(fx.GetType().GetField("Tags").GetValue(fx));
            if (id == "senf-fenrir-pup") pupText = (string)fx.GetType().GetField("Text").GetValue(fx);
        }
        Ok(bladeTags >= 0 && (bladeTags & 524288L) == 0, "Einherjar Blades ohne Tag Spirit (Tags " + bladeTags + ")");
        Ok(pupText.Contains("minion damage"), "Text Fenrir's Pup nennt den Minion-Schaden");

        Console.WriteLine(bad == 0 ? "GhostStackTest: alle " + cases + " Faelle ok" : "GhostStackTest: " + bad + " von " + cases + " FALSCH");
        return bad == 0 ? 0 : 1;
    }

    // Namen der aufgerufenen Methoden des Plugins in einer Methode (IL ueber Mono.Cecil, laedt keine Typen)
    static HashSet<string> Calls(string dll, string method, out bool found)
    {
        var names = new HashSet<string>(); found = false;
        using (AssemblyDefinition asm = AssemblyDefinition.ReadAssembly(dll))
        {
            TypeDefinition t = asm.MainModule.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin");
            foreach (MethodDefinition md in t.Methods)
            {
                if (md.Name != method || !md.HasBody) continue;
                found = true;
                foreach (Instruction ins in md.Body.Instructions)
                {
                    var mr = ins.Operand as MethodReference;
                    if (mr != null && mr.DeclaringType.FullName == t.FullName) names.Add(mr.Name);
                }
            }
        }
        return names;
    }

    // Namen der gelesenen statischen Felder des Plugins in einer Methode
    static HashSet<string> Fields(string dll, string method)
    {
        var s = new HashSet<string>();
        using (AssemblyDefinition asm = AssemblyDefinition.ReadAssembly(dll))
        {
            TypeDefinition t = asm.MainModule.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin");
            foreach (MethodDefinition md in t.Methods)
                if (md.Name == method && md.HasBody)
                    foreach (Instruction ins in md.Body.Instructions) { var fr = ins.Operand as FieldReference; if (fr != null) s.Add(fr.Name); }
        }
        return s;
    }

    // Methoden des Plugins, die callee aufrufen
    static HashSet<string> CallerOf(string dll, string callee)
    {
        var s = new HashSet<string>();
        using (AssemblyDefinition asm = AssemblyDefinition.ReadAssembly(dll))
        {
            TypeDefinition t = asm.MainModule.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin");
            foreach (MethodDefinition md in t.Methods)
            {
                if (!md.HasBody) continue;
                foreach (Instruction ins in md.Body.Instructions)
                { var mr = ins.Operand as MethodReference; if (mr != null && mr.Name == callee && mr.DeclaringType.FullName == t.FullName) { s.Add(md.Name); break; } }
            }
        }
        return s;
    }

    static HashSet<string> Strings(string dll, string method)
    {
        var s = new HashSet<string>();
        using (AssemblyDefinition asm = AssemblyDefinition.ReadAssembly(dll))
        {
            TypeDefinition t = asm.MainModule.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin");
            foreach (MethodDefinition md in t.Methods)
                if (md.Name == method && md.HasBody)
                    foreach (Instruction ins in md.Body.Instructions) { var str = ins.Operand as string; if (str != null) s.Add(str); }
        }
        return s;
    }
}

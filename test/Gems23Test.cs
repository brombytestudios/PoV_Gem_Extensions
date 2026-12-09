// Offline-Pruefung 2.3.0 (Skill-Gems nach PoE-Vorbild, Docs\SkillGems-2.3-Entwurf.md, Baustand Docs\SkillGems-2.3-Bau.md):
// (1) Daten: Ids, Namen, Texte mit allen Platzhaltern, Flavor, Schneidestufen wie im Entwurf, Stufe (Tier23), Icons item_/hex_,
// (2) reine Rechnungen: Marken-Speicher, Ausbruch-Deckel, Hinrichtung, Gabel-Winkel, Sword-Age, Rufe, Passregel, Uncut-Faktor,
// (3) PoV-IL 7.2.x und Valheim-IL: jede Stelle, die InitGems23 per Reflection bindet, mit Signatur und Parameternamen
//     (Harmony bindet die Parameter unserer Patches ueber den Namen),
// (4) Einbau: Aufrufe aus InitEffects/Update/RunOwn, Patches, Prioritaet 300, eine "[Gem-Diag]"-Zeile je Gem.
// Bauen: csc /target:exe /platform:x64 /r:<Mono.Cecil.dll> Gems23Test.cs
// Aufruf: Gems23Test.exe <Plugin-DLL> <PoV-DLL ...> <Suchordner...> (Managed-Ordner mit assembly_valheim zuerst)
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Mono.Cecil;

public static class Gems23Test
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    const string Plugin = "Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin";
    static int bad, cases;
    static Type p;

    // Id, Name, Tabelle, Schneidestufe (Entwurf, Spalte Stufe)
    static readonly string[][] A =
    {
        new[] { "senf-brand-thrudheim", "Thrudheim Brand", "Effects", "45" }, new[] { "senf-brand-niflheim", "Niflheim Brand", "Effects", "80" },
        new[] { "senf-mark-loki", "Loki's Mark", "CurseSpecs", "30" }, new[] { "senf-mark-ullr", "Ullr's Mark", "CurseSpecs", "20" },
        new[] { "senf-mark-skadi", "Skadi's Mark", "CurseSpecs", "80" }, new[] { "senf-mark-thor", "Thor's Mark", "CurseSpecs", "30" },
        new[] { "senf-cry-valkyrie", "Valkyrie's Cry", "Effects", "20" }, new[] { "senf-cry-forefathers", "Forefathers' Cry", "Effects", "45" },
        new[] { "senf-cry-jotunn", "Jötunn's Bellow", "Effects", "60" }, new[] { "senf-draugr-kiss", "Draugr's Kiss", "Effects", "45" },
        new[] { "senf-sword-age", "Sword-Age", "Effects", "60" }, new[] { "senf-rime-mantle", "Rime Mantle", "Auras", "80" },
        new[] { "senf-splintering-blow", "Splintering Blow", "Supports", "14" }, new[] { "senf-twin-ravens", "Twin Ravens", "Supports", "30" },
        new[] { "senf-thread-cutter", "Thread-Cutter", "Supports", "30" }, new[] { "senf-on-minion-death", "Death-Song", "Triggers", "45" },
        new[] { "senf-while-channelling", "Seiðr Chant", "Triggers", "30" },
    };

    static int Main(string[] args)
    {
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        var povs = new List<string>();
        for (int i = 1; i < args.Length; i++)
            if (args[i].EndsWith("PathOfValheiman.dll", StringComparison.OrdinalIgnoreCase)) povs.Add(args[i]); else dirs.Add(args[i]);
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        try { return Body(args[0], povs); }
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

    static object SF(string n) { var f = p.GetField(n, S); return f != null ? f.GetValue(null) : null; }
    static object F(object o, string f)
    {
        var fi = o.GetType().GetField(f, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        return fi != null ? fi.GetValue(o) : null;
    }
    static object Call(string m, params object[] a) { return p.GetMethod(m, S).Invoke(null, a); }
    static float Fl(string m, params object[] a) { return (float)Call(m, a); }
    static bool Near(float a, float b) { return Math.Abs(a - b) < 0.0005f; }

    static IEnumerable<string> Holes(string text)
    {
        foreach (Match m in Regex.Matches(text ?? "", @"\{([a-z\-]+)\}")) yield return m.Groups[1].Value;
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string dll, List<string> povs)
    {
        Assembly pl = Assembly.LoadFrom(dll);
        p = pl.GetType(Plugin, true);
        string ver = (string)p.GetField("PluginVersion", S).GetValue(null);
        Console.WriteLine("Plugin " + ver + ", " + dll);
        if (new Version(ver) < new Version(2, 3, 0)) { Console.WriteLine("  uebersprungen: Gems23Test gilt ab 2.3.0"); return 0; }

        // ------------------------------------------------------------ 1) Daten
        var byId = new Dictionary<string, object>();
        foreach (string t in new[] { "Effects", "CurseSpecs", "Triggers", "Auras", "Supports" })
            foreach (object o in (Array)SF(t)) byId[(string)F(o, "Id")] = o;
        var tableOf = new Dictionary<string, string>();
        foreach (string t in new[] { "Effects", "CurseSpecs", "Triggers", "Auras", "Supports" })
            foreach (object o in (Array)SF(t)) tableOf[(string)F(o, "Id")] = t;
        var missing = A.Where(a => !byId.ContainsKey(a[0])).Select(a => a[0]).ToList();
        Ok(missing.Count == 0, "alle 17 Gems der Stufe A in den Tabellen" + (missing.Count > 0 ? " (fehlt " + string.Join(",", missing) + ")" : ""));
        Ok(((string[])SF("TierA")).Length == 17 && ((string[])SF("TierA")).OrderBy(x => x).SequenceEqual(A.Select(a => a[0]).OrderBy(x => x)), "TierA = genau diese 17 Ids");
        var cut = (IDictionary)SF("CutLevels");
        var res = new HashSet<string>(pl.GetManifestResourceNames());
        foreach (string[] a in A)
        {
            string id = a[0];
            if (!byId.ContainsKey(id)) continue;
            object o = byId[id];
            string table = tableOf[id];
            var have = new HashSet<string>();
            foreach (string list in new[] { "Params", "Extras" })
            {
                var pars = F(o, list) as IList;
                if (pars != null) foreach (object x in pars) have.Add((string)x);
            }
            if (table == "CurseSpecs") { have.Add((string)F(o, "Param")); have.Add("duration"); have.Add("boss"); }
            if (table == "Triggers") { have.Add("gain"); have.Add("energy"); have.Add("cooldown"); }
            if (table == "Auras") have.Add("radius");
            if (table == "Supports") foreach (string f in new[] { "Benefit", "Drawback", "Extra" }) { string v = F(o, f) as string; if (v != null) have.Add(v); }
            var miss = Holes((string)F(o, "Text")).Where(h => !have.Contains(h)).ToList();
            bool icons = res.Contains("icons.item_" + id + ".png") && res.Contains("icons.hex_" + id + ".png");
            bool level = cut.Contains(id) && Convert.ToInt32(cut[id]).ToString() == a[3];
            Ok(table == a[2] && (string)F(o, "Name") == a[1] && miss.Count == 0 && ((string)F(o, "Text")).Length > 40 && !string.IsNullOrEmpty((string)F(o, "Flavor")) &&
               icons && level && (int)Call("Tier23", id) == 1,
               id + ": Tabelle " + table + ", Name \"" + F(o, "Name") + "\", Platzhalter" + (miss.Count > 0 ? " FEHLT " + string.Join(",", miss) : " ok") +
               ", Icons " + (icons ? "ok" : "FEHLEN") + ", Schneidestufe " + (cut.Contains(id) ? cut[id] : "-") + " (Entwurf " + a[3] + "), Stufe A");
        }
        Ok((int)Call("Tier23", "senf-curse-doom") == 0 && (int)Call("Tier23", (object)null) == 0, "Tier23: alte Gems und null sind keine 2.3-Gems");
        Ok((bool)Call("TierOn", 0, false, false, false, false) && (bool)Call("TierOn", 1, true, false, false, false) && !(bool)Call("TierOn", 1, false, true, true, true) &&
           (bool)Call("TierOn", 4, false, false, false, true) && !(bool)Call("TierOn", 3, true, true, false, true),
           "TierOn: alte Gems immer an, sonst nur der Schalter der eigenen Stufe");
        long melee = 34359738368L, hit = 2, area = 4, proj = 8, minion = 128, construct = 2147483648L, chan = 33554432L;
        Func<string, long> Tags = id => Convert.ToInt64(F(byId[id], "Tags"));
        Ok((Tags("senf-brand-thrudheim") & area) != 0 && (Tags("senf-cry-valkyrie") & area) != 0 && (Tags("senf-cry-forefathers") & area) != 0 &&
           (Tags("senf-cry-jotunn") & area) != 0 && (Tags("senf-sword-age") & area) != 0, "Gems mit Radius tragen Tag Area (PoV 7.2 skaliert sonst nicht)");
        Ok((Tags("senf-draugr-kiss") & proj) == 0 && (Tags("senf-cry-jotunn") & 268435456L) == 0, "Draugr's Kiss ohne Tag Projectile, Jötunn's Bellow ohne Tag Slam (sonst passen Supports, die nichts tun)");
        Ok(Tags("senf-rime-mantle") == (512 | 4096) && Convert.ToInt32(F(byId["senf-rime-mantle"], "Zone")) == 7, "Rime Mantle: BuffAura | Cold, Zone Mantle (7)");
        Ok(Convert.ToInt64(F(byId["senf-splintering-blow"], "Accepts")) == melee && Convert.ToInt64(F(byId["senf-twin-ravens"], "Accepts")) == proj &&
           Convert.ToInt64(F(byId["senf-thread-cutter"], "Accepts")) == hit, "Supports: Accepts Melee / Projectile / Hit");
        Ok(Convert.ToInt32(F(byId["senf-on-minion-death"], "Event")) == 113 && Convert.ToInt32(F(byId["senf-while-channelling"], "Event")) == 114 &&
           (Tags("senf-while-channelling") & chan) != 0, "Trigger: Ereignisse 113 und 114, Seidr Chant traegt Channeling");

        // ------------------------------------------------------------ 2) reine Rechnungen
        string raw = "senf-mark-loki,77,0.3,100.5,0,1;gem-curse-x,77,0.2,100,0,1;senf-mark-ullr,77,0.2,90,0,1;senf-mark-thor,88,0.4,90,0,1";
        string kept = (string)Call("DropOtherMarks", raw, 77L, "senf-mark-loki");
        Ok(kept == "senf-mark-loki,77,0.3,100.5,0,1;gem-curse-x,77,0.2,100,0,1;senf-mark-thor,88,0.4,90,0,1",
           "DropOtherMarks: die andere Marke desselben Werfers faellt weg, fremder Fluch und fremde Marke bleiben");
        Ok(ReferenceEquals(Call("DropOtherMarks", "gem-curse-x,77,0.2,100,0,1", 77L, "senf-mark-loki"), "gem-curse-x,77,0.2,100,0,1") ||
           (string)Call("DropOtherMarks", "gem-curse-x,77,0.2,100,0,1", 77L, "senf-mark-loki") == "gem-curse-x,77,0.2,100,0,1",
           "DropOtherMarks: ohne andere Marke unveraendert");
        Ok((string)Call("DropOtherMarks", "", 77L, "senf-mark-loki") == "" && Call("DropOtherMarks", null, 77L, "senf-mark-loki") == null, "DropOtherMarks: leer und null bleiben");
        Ok((string)Call("DropOtherMarks", "senf-mark-skadi,77,0.4,50,0,1", 77L, "senf-mark-skadi") == "senf-mark-skadi,77,0.4,50,0,1", "DropOtherMarks: dieselbe Marke (Auffrischen) bleibt");
        var casters = (List<long>)Call("MarkCasters", raw + ";senf-mark-loki,99,0.3,10,0,1;senf-mark-loki,77,0.3,200,1,2", "senf-mark-loki", 50.0);
        Ok(casters.Count == 1 && casters[0] == 77L, "MarkCasters: nur laufende Marken (77), abgelaufene (99) nicht, jeder Werfer einmal");
        Ok(((List<long>)Call("MarkCasters", "kaputt;;a,b", "senf-mark-loki", 0.0)).Count == 0, "MarkCasters: kaputter Text ergibt nichts");
        Ok(Near(Fl("MarkBurst", 1000f, 0.4f, 0.25f, 2000f), 100f) && Near(Fl("MarkBurst", 1000f, 0.4f, 0.25f, 200f), 50f) && Fl("MarkBurst", 1000f, 0f, 0.25f, 200f) == 0f,
           "MarkBurst: Skadi 40 % x 0,25 = 10 % des Toten (100), Deckel 25 % des Opfers (50), ohne Fluch 0");
        Ok(Near(Fl("MarkBurst", 1000f, 0.4f, 0.2f, 5000f), 80f) && Near(Fl("MarkBurst", 1000f, 0.2f, 0.2f, 5000f), 40f), "MarkBurst: Thor 8 % des Toten, Boss-Haelfte 4 %");
        Ok(Fl("CullLine", true, false, 0.1f) == 0f && Near(Fl("CullLine", false, false, 0.1f), 0.1f) && Near(Fl("CullLine", false, true, 0.1f), 0.07f),
           "CullLine: Boss nie, normal 10 %, mit Modifikatoren 7 %");
        Ok((bool)Call("CullNow", 10f, 100f, 0.1f) && !(bool)Call("CullNow", 10.5f, 100f, 0.1f) && !(bool)Call("CullNow", 0f, 100f, 0.1f) && !(bool)Call("CullNow", 5f, 100f, 0f),
           "CullNow: bei genau 10 % ja, darueber nein, schon tot nein, ohne Grenze nein");
        Ok(Near(Fl("ExecuteFactor", 0.34f, 0.2f), 1.2f) && Fl("ExecuteFactor", 0.35f, 0.2f) == 1f && Fl("ExecuteFactor", 0.9f, 0.2f) == 1f, "ExecuteFactor: unter 35 % Leben +20 %, ab 35 % nichts");
        // Vector3 nur ueber Reflexion (der Test baut ohne Unity-Referenz)
        Type tV3 = p.GetMethod("ForkDirs", S).GetParameters()[0].ParameterType;
        Func<float, float, float, object> V3 = (x, y, z) => Activator.CreateInstance(tV3, new object[] { x, y, z });
        Func<object, string, float> C = (o, n) => (float)tV3.GetField(n).GetValue(o);
        Func<object, float> Len = o => (float)Math.Sqrt(C(o, "x") * C(o, "x") + C(o, "y") * C(o, "y") + C(o, "z") * C(o, "z"));
        var forks = (Array)Call("ForkDirs", V3(0f, 0f, 2f), 25f);
        object f0 = forks.GetValue(0), f1 = forks.GetValue(1);
        float ang0 = (float)(Math.Atan2(C(f0, "x"), C(f0, "z")) * 180.0 / Math.PI), ang1 = (float)(Math.Atan2(C(f1, "x"), C(f1, "z")) * 180.0 / Math.PI);
        Ok(forks.Length == 2 && Math.Abs(Math.Abs(ang0) - 25f) < 0.01f && Math.Abs(ang0 + ang1) < 0.01f && Near(Len(f0), 1f) && Near(Len(f1), 1f) && C(f0, "y") == 0f,
           "ForkDirs: zwei Einheitsrichtungen, +-25 Grad um die Hochachse (" + ang0.ToString("0.#") + " / " + ang1.ToString("0.#") + ")");
        // TouchGap: Abstand zum Koerper (Radius 1,5 m, Hoehe 6 m wie ein Troll): Brusthoehe vor dem Bauch = 0, neben dem Fuss = Abstand zum Rand
        Ok(Near((float)Call("TouchGap", V3(0f, 2.5f, 1f), V3(0f, 0f, 0f), 1.5f, 6f), 0f) && Near((float)Call("TouchGap", V3(0f, 0f, 3f), V3(0f, 0f, 0f), 1.5f, 6f), 1.5f) &&
           Near((float)Call("TouchGap", V3(0f, 8f, 0f), V3(0f, 0f, 0f), 1.5f, 6f), 2f) && Near((float)Call("TouchGap", V3(3f, -4f, 0f), V3(0f, 0f, 0f), 0f, 1f), 5f),
           "TouchGap: im Koerper 0, seitlich bis zum Rand, ueber dem Kopf und unter dem Fuss senkrecht dazu");
        object p0 = Call("AgePoint", V3(1f, 5f, 1f), V3(0f, 9f, 3f), 10f, 5, 0), p4 = Call("AgePoint", V3(1f, 5f, 1f), V3(0f, 9f, 3f), 10f, 5, 4);
        Ok(Near(C(p0, "z"), 2f) && Near(C(p4, "z"), 10f) && Near(C(p0, "x"), 1f) && Near(C(p0, "y"), 5f), "AgePoint: 5 Wellen auf 10 m liegen bei 1, 3, 5, 7, 9 m, Hoehe der Richtung zaehlt nicht");
        Ok(Fl("AgeFactor", 0) == 1f && Near(Fl("AgeFactor", 1), 0.85f) && Near(Fl("AgeFactor", 4), 0.522f), "AgeFactor: jede weitere Welle 15 % weniger (1 / 0,85 / ... / 0,522)");
        Ok(Near(Fl("CryHeal", 0.08f, 0.015f, 0), 0.08f) && Near(Fl("CryHeal", 0.08f, 0.015f, 3), 0.125f) && Near(Fl("CryHeal", 0.08f, 0.015f, 9), 0.155f),
           "CryHeal: 8 % + 1,5 % je Gegner, hoechstens 5 Gegner (15,5 %)");
        Ok(Fl("CryExtend", 6f, 0) == 6f && Fl("CryExtend", 6f, 3) == 9f && Fl("CryExtend", 6f, 20) == 10f, "CryExtend: je Gegner 1 s, hoechstens 10 s");
        Ok((bool)Call("Fits23", 0, melee | hit | 1) && !(bool)Call("Fits23", 0, melee | hit | area) && !(bool)Call("Fits23", 0, melee | hit | minion) &&
           !(bool)Call("Fits23", 0, melee | hit | construct) && !(bool)Call("Fits23", 0, hit | 1) && !(bool)Call("Fits23", 0, melee),
           "Fits23 Splintering Blow: Melee + Hit, nicht Area/Minion/Construct");
        Ok((bool)Call("Fits23", 1, proj | 1) && !(bool)Call("Fits23", 1, melee | hit) && (bool)Call("Fits23", 2, hit | 1) && !(bool)Call("Fits23", 2, hit) && !(bool)Call("Fits23", 2, 1L),
           "Fits23 Twin Ravens: Projectile; Thread-Cutter: Hit + Damage");
        Ok(Near(Fl("UncutFactor", 137, 120), 137f / 120f) && Fl("UncutFactor", 120, 120) == 1f && Fl("UncutFactor", 100, 120) == 1f && Fl("UncutFactor", 10, 0) == 1f,
           "UncutFactor: Pool neu / Pool alt, nie unter 1");
        Ok((bool)Call("ChannelTagged", chan | 1) && !(bool)Call("ChannelTagged", 1L) && (bool)Call("MantleStill", 0.2f) && !(bool)Call("MantleStill", 0.5f),
           "ChannelTagged (33554432), MantleStill (unter 0,5 m/s)");

        // ------------------------------------------------------------ 3) PoV-IL 7.2.x und Valheim-IL
        var pm = ModuleDefinition.ReadModule(dll);
        var pt = pm.GetType(Plugin);
        Func<string, MethodDefinition> M = n => pt.Methods.FirstOrDefault(x => x.Name == n);
        int stands = 0;
        foreach (string pov in povs)
        {
            if (!(pov.Contains("7.2.") || pov.Contains("7.3.") || pov.Contains("7.4.") || pov.Contains("7.5.") || pov.Contains("pov750"))) continue;
            stands++;
            var m = ModuleDefinition.ReadModule(pov);
            string v = "PoV " + ((pov.Contains("7.5.") || pov.Contains("pov750")) ? "7.5.0" : pov.Contains("7.4.0") ? "7.4.0" : pov.Contains("7.3.0") ? "7.3.0" : pov.Contains("7.2.1") ? "7.2.1" : "7.2.x");
            Func<string, TypeDefinition> T = n => m.GetTypes().FirstOrDefault(x => x.FullName == n);
            Func<string, string, MethodDefinition> PM = (t, n) => { var td = T(t); return td != null ? td.Methods.FirstOrDefault(x => x.Name == n) : null; };
            Func<MethodDefinition, string> Sig = md => md == null ? "FEHLT" : md.ReturnType.Name + " " + md.Name + "(" + string.Join(", ", md.Parameters.Select(x => x.ParameterType.Name + " " + x.Name)) + ")";
            var critOf = PM("PassiveTree.CriticalHits", "CritOf");
            Ok(critOf != null && critOf.IsStatic && critOf.Parameters.Count == 2 && critOf.Parameters[0].ParameterType.Name == "HitData" && critOf.Parameters[1].ParameterType.IsByReference &&
               critOf.ReturnType.Name == "Boolean", v + ": CriticalHits." + Sig(critOf) + " (Loki's Mark)");
            var gemOf = PM("PassiveTree.CriticalHits", "GemOf"); var gemShot = PM("PassiveTree.CriticalHits", "GemOfShot"); var nodeOf = PM("PassiveTree.Gems.GemScope", "NodeOf");
            Ok(gemOf != null && gemOf.ReturnType.Name == "Int32" && gemShot != null && gemShot.Parameters[0].ParameterType.Name == "Projectile" && nodeOf != null &&
               nodeOf.Parameters.Count == 1 && nodeOf.Parameters[0].ParameterType.Name == "Int32" && nodeOf.ReturnType.Name == "Node",
               v + ": Knoten eines Treffers ueber CriticalHits.GemOf/GemOfShot und GemScope." + Sig(nodeOf));
            var isMelee = PM("PassiveTree.HitKinds", "IsMeleeAttackHit"); var isDirect = PM("PassiveTree.HitKinds", "IsDirect");
            Ok(isMelee != null && isMelee.IsStatic && isMelee.ReturnType.Name == "Boolean" && isDirect != null && isDirect.ReturnType.Name == "Boolean",
               v + ": HitKinds.IsMeleeAttackHit und IsDirect");
            var dealCopy = PM("PassiveTree.Gems.GemHits", "DealCopy");
            Ok(dealCopy != null && dealCopy.Parameters.Count == 6 && dealCopy.Parameters[4].ParameterType.Name == "SupportMods" && dealCopy.Parameters[5].ParameterType.Name == "Node" &&
               dealCopy.Parameters[2].ParameterType.Name == "DamageTypes", v + ": GemHits." + Sig(dealCopy));
            var buildUp = PM("PassiveTree.CreatureAilmentTraits", "BuildUp");
            Ok(buildUp != null && buildUp.IsStatic && buildUp.ReturnType.Name == "Single" && buildUp.Parameters.Count == 2 && buildUp.Parameters[0].Name == "c" &&
               buildUp.Parameters[1].Name == "kind" && buildUp.Parameters[1].ParameterType.Name == "Kind", v + ": CreatureAilmentTraits." + Sig(buildUp) + " (Parameternamen c, kind)");
            var kind = T("PassiveTree.AilmentGauges/Kind");
            Func<TypeDefinition, string, long> EV = (td, n) => { var f = td != null ? td.Fields.FirstOrDefault(x => x.Name == n) : null; return f != null && f.HasConstant ? Convert.ToInt64(f.Constant) : -1; };
            Ok(EV(kind, "Chill") == 3 && EV(kind, "Shock") == 4, v + ": AilmentGauges.Kind Chill 3, Shock 4");
            var store = PM("PassiveTree.Gems.Curses", "Store");
            Ok(store != null && store.IsStatic && store.Parameters.Count == 7 && store.Parameters[0].Name == "view" && store.Parameters[0].ParameterType.Name == "ZNetView" &&
               store.Parameters[1].Name == "caster" && store.Parameters[1].ParameterType.Name == "Int64" && store.Parameters[2].Name == "id",
               v + ": Curses." + Sig(store) + " (Parameternamen view, caster, id)");
            Ok(HasStr(T("PassiveTree.Gems.Curses"), "pt.curse"), v + ": Fluch-Speicher im ZDO heisst pt.curse");
            Ok(HasStr(T("PassiveTree.Gems.GemSummons"), "pt.gem.owner") || m.GetTypes().Any(t => HasStr(t, "pt.gem.owner")), v + ": Night Brood traegt den Halter in pt.gem.owner");
            Ok(m.GetTypes().Any(t => HasStr(t, "pt_minion_keeper")), v + ": Zeit-Minions tragen den Halter in pt_minion_keeper");
            var rarity = PM("PassiveTree.CreatureRarity", "Of");
            Ok(rarity != null && rarity.Parameters.Count == 1 && rarity.Parameters[0].ParameterType.Name == "Character" && EV(T("PassiveTree.ItemRarity"), "Common") == 0,
               v + ": CreatureRarity." + Sig(rarity) + ", Common = 0 (darueber: Gegner mit Modifikatoren)");
            var roll = PM("PassiveTree.Aftershock", "Roll"); var queue = PM("PassiveTree.Aftershock", "Queue"); var grown = PM("PassiveTree.Aftershock", "GrownRadius");
            Ok(roll != null && roll.IsStatic && roll.Parameters.Count == 3 && roll.Parameters[0].Name == "a" && roll.Parameters[1].Name == "s" && roll.Parameters[2].Name == "at" &&
               roll.Parameters[0].ParameterType.Name == "Attack", v + ": Aftershock." + Sig(roll) + " (Parameternamen a, s, at)");
            Ok(queue != null && queue.Parameters.Count == 7 && queue.Parameters[0].ParameterType.Name == "Attack" && queue.Parameters[4].Name == "factor" && grown != null &&
               grown.Parameters.Count == 3 && grown.ReturnType.Name == "Single", v + ": Aftershock." + Sig(queue) + " und GrownRadius");
            Ok(m.GetTypes().Any(t => HasStr(t, "aftershock.delay")), v + ": Tunable aftershock.delay");
            var minIs = PM("PassiveTree.Minions", "Is"); var keeper = PM("PassiveTree.MinionLife", "get_KeeperId");
            Ok(minIs != null && minIs.Parameters.Count == 1 && minIs.Parameters[0].ParameterType.Name == "Component" && keeper != null && keeper.ReturnType.Name == "Int64" && !keeper.IsStatic,
               v + ": Minions.Is(Component), MinionLife.KeeperId (long)");
            int flags = 0;
            foreach (string[] f in new[] { new[] { "PassiveTree.Cyclone", "get_Spinning" }, new[] { "PassiveTree.Gems.TorchBreath", "get_Breathing" },
                                           new[] { "PassiveTree.Gems.ResonatingShield", "get_Ringing" }, new[] { "PassiveTree.LinkStaves", "get_Channeling" } })
            { var g = PM(f[0], f[1]); if (g != null && g.IsStatic && g.ReturnType.Name == "Boolean") flags++; }
            var growing = T("PassiveTree.Gems.DropSpells") != null ? T("PassiveTree.Gems.DropSpells").Fields.FirstOrDefault(x => x.Name == "growing") : null;
            Ok(flags == 4 && growing != null && growing.IsStatic && growing.FieldType.Name == "Boolean", v + ": Kanal-Schalter Spinning, Breathing, Ringing, Channeling (" + flags + "/4) und DropSpells.growing");
            var ofAttack = PM("PassiveTree.Gems.StaffSpells", "OfAttack"); var spellTags = T("PassiveTree.Gems.StaffSpells/Spell") != null ? T("PassiveTree.Gems.StaffSpells/Spell").Fields.FirstOrDefault(x => x.Name == "Tags") : null;
            var madeBy = PM("PassiveTree.AltAttacks", "MadeBy");
            Ok(ofAttack != null && ofAttack.Parameters.Count == 1 && spellTags != null && madeBy != null && madeBy.Parameters.Count == 1, v + ": StaffSpells.OfAttack, Spell.Tags, AltAttacks.MadeBy");
            var tag = T("PassiveTree.Gems.Tag");
            Ok(EV(tag, "Channeling") == chan && EV(tag, "Melee") == melee && EV(tag, "Projectile") == proj && EV(tag, "Hit") == hit && EV(tag, "Area") == area &&
               EV(tag, "Minion") == minion && EV(tag, "Construct") == construct && EV(tag, "Cold") == 4096 && EV(tag, "Damage") == 1,
               v + ": Tag-Werte Channeling, Melee, Projectile, Hit, Area, Minion, Construct, Cold, Damage");
            var eth = PM("Valheiman.Api.Projectiles", "MakeEthereal"); var share = PM("Valheiman.Api.Projectiles", "get_EtherealShare");
            Ok(eth != null && eth.IsStatic && eth.Parameters.Count == 1 && eth.Parameters[0].ParameterType.Name == "Projectile" && share != null && share.ReturnType.Name == "Single",
               v + ": Valheiman.Api.Projectiles.MakeEthereal und EtherealShare");
            var form = T("PassiveTree.Form"); var mod = T("PassiveTree.Mod"); var stat = T("PassiveTree.Stat");
            Ok(EV(form, "Inc") == 2 && mod != null && mod.Fields.Any(x => x.Name == "Form" && x.FieldType.Name == "Form") && EV(stat, "SteadfastReductionPct") == 792 && EV(stat, "ArmorPct") >= 0,
               v + ": Endurance = Stat SteadfastReductionPct (792) mit Mod.Form = Inc (2); ArmorPct vorhanden");
            var cue = T("PassiveTree.WaveFx/Cue");
            var cues = new Dictionary<string, long> { { "GemFrostWave", 36 }, { "Execute", 44 }, { "BladeHitPhysical", 66 }, { "BladeHitFrost", 68 }, { "BladeHitPoison", 70 },
                                                      { "SplinterLaunch", 85 }, { "SplinterHit", 86 }, { "StormBolt", 104 }, { "CryRoar", 109 }, { "CryBurst", 118 } };
            var wrong = cues.Where(c => EV(cue, c.Key) != c.Value).Select(c => c.Key).ToList();
            Ok(wrong.Count == 0, v + ": WaveFx.Cue-Zahlen der genutzten Effekte" + (wrong.Count > 0 ? " (anders: " + string.Join(",", wrong) + ")" : ""));
        }
        Ok(stands > 0 || povs.Count == 0 || !povs.Any(x => (x.Contains("7.2.") || x.Contains("7.3.") || x.Contains("7.4.") || x.Contains("7.5.") || x.Contains("pov750"))), "PoV 7.2.x geprueft (" + stands + " Stand/Staende; aeltere PoV-Fassungen sind kein Ziel von 2.3)");
        Ok(povs.All(x => x.Contains("7.0.") || x.Contains("7.1.") || x.Contains("server-pov7") || x.Contains("7.2.") || x.Contains("7.3.") || x.Contains("7.4.") || x.Contains("7.5.") || x.Contains("pov750")), "jede uebergebene PoV-Fassung am Pfad erkannt (2.4.4: eine unbekannte Fassung wird nicht still ausgelassen)");

        string managed = dirs.Select(d => Path.Combine(d, "assembly_valheim.dll")).FirstOrDefault(File.Exists);
        Ok(managed != null, "assembly_valheim.dll gefunden");
        if (managed != null)
        {
            var vm = ModuleDefinition.ReadModule(managed);
            var proj2 = vm.GetType("Projectile"); var chr = vm.GetType("Character"); var hd = vm.GetType("HitData");
            Func<TypeDefinition, string, FieldDefinition> VF = (t, n) => t.Fields.FirstOrDefault(x => x.Name == n);
            Ok(VF(proj2, "m_vel") != null && VF(proj2, "m_owner") != null && VF(proj2, "m_didHit") != null && VF(proj2, "m_damage") != null && VF(proj2, "m_damage").IsPublic,
               "Valheim: Projectile.m_vel, m_owner, m_didHit, m_damage");
            var onHit = proj2.Methods.FirstOrDefault(x => x.Name == "OnHit" && x.Parameters.Count == 4);
            Ok(onHit != null && onHit.Parameters[0].Name == "collider" && onHit.Parameters[1].Name == "hitPoint" && onHit.Parameters[2].Name == "water",
               "Valheim: Projectile.OnHit(collider, hitPoint, water, normal) (Parameternamen fuer Twin Ravens)");
            Ok(VF(chr, "m_attackHold") != null && VF(chr, "m_secondaryAttackHold") != null && VF(hd, "m_ranged") != null && VF(hd, "m_ranged").IsPublic,
               "Valheim: Character.m_attackHold/m_secondaryAttackHold, HitData.m_ranged");
            Ok(chr.Methods.Any(x => x.Name == "OnDeath") && chr.Methods.Any(x => x.Name == "RPC_Damage" && x.Parameters.Count == 2) && chr.Methods.Any(x => x.Name == "Damage" && x.Parameters.Count == 1),
               "Valheim: Character.OnDeath, RPC_Damage(long, HitData), Damage(HitData)");
        }

        // ------------------------------------------------------------ 4) Einbau
        Ok(Has(M("InitEffects"), "InitGems23") && Has(M("Update"), "Gems23Tick") && HasAny(pt, "BindGems23Config"), "InitGems23 aus InitEffects, Gems23Tick aus Update, BindGems23Config gebunden");
        var run = M("RunOwn");
        Ok(Has(run, "Brand23") && Has(run, "ValkyrieCry") && Has(run, "ForefathersCry") && Has(run, "JotunnBellow") && Has(run, "DraugrKiss") && Has(run, "SwordAge") && Has(run, "Tier23On"),
           "RunOwn: sieben Zauber der Stufe A und der Stufenschalter");
        var init = M("InitGems23");
        var patches = new[] { "Hit23Prefix", "Rpc23Prefix", "Rpc23Postfix", "Death23Prefix", "BuildUp23Postfix", "Store23Postfix", "RavenHitPrefix", "RavenHitPostfix", "Bellow23Postfix" };
        var lost = patches.Where(n => M(n) == null || !HasIn(pt, "InitGems23", "ldstr " + n)).ToList();
        Ok(lost.Count == 0, "neun Patches eingehaengt" + (lost.Count > 0 ? " (fehlt " + string.Join(",", lost) + ")" : ""));
        Ok(Has(init, "ldc.i4 300") && Seq(init, "ldstr Hit23Prefix", "ldc.i4 300", 6), "Hit23Prefix laeuft mit Prioritaet 300 (nach PoVs Skalierung mit 400)");
        // Parameternamen unserer Patches gegen die Originale
        var names = new Dictionary<string, string[]>
        {
            { "BuildUp23Postfix", new[] { "__args", "__result" } }, { "Store23Postfix", new[] { "view", "caster", "id" } },
            { "Bellow23Postfix", new[] { "a", "s", "at" } }, { "RavenHitPostfix", new[] { "__instance", "collider", "hitPoint", "water", "__state" } },
            { "RavenHitPrefix", new[] { "__instance", "__state" } }, { "Hit23Prefix", new[] { "__instance", "hit" } },
            { "Rpc23Prefix", new[] { "__instance", "hit" } }, { "Rpc23Postfix", new[] { "__instance", "hit" } }, { "Death23Prefix", new[] { "__instance" } }
        };
        var badNames = names.Where(kv => M(kv.Key) == null || !M(kv.Key).Parameters.Select(x => x.Name).SequenceEqual(kv.Value)).Select(kv => kv.Key).ToList();
        Ok(badNames.Count == 0, "Parameternamen der Patches wie die Originale" + (badNames.Count > 0 ? " (anders: " + string.Join(",", badNames) + ")" : ""));
        Ok(Has(M("Hit23Prefix"), "inCopy23") && HasIn(pt, "CopyLater", "inCopy23") && HasIn(pt, "CopyLater", "mDealCopy") && Has(M("CopyLater"), "gems22Pending"),
           "Nachschlaege: ueber GemHits.DealCopy im naechsten Update, Hit23Prefix laesst die eigenen Kopien aus");
        Ok(!Has(M("Hit23Prefix"), "::Damage(") && !Has(M("Rpc23Postfix"), "::Damage("), "kein Damage im Damage (Hit23Prefix, Rpc23Postfix)");
        Ok(Has(M("Rpc23Postfix"), "CullNow") && Has(M("Rpc23Postfix"), "IsBoss") && Has(M("Rpc23Postfix"), "SetHealth") && Has(M("Hit23Prefix"), "SendCull") && Has(M("Hit23Prefix"), "CullLine"),
           "Thread-Cutter: Grenze beim Angreifer (CullLine), Hinrichtung beim Besitzer nach dem Treffer (CullNow, nie Bosse)");
        Ok(Has(M("Store23Postfix"), "DropOtherMarks") && Has(M("Store23Postfix"), "IsOwner") && Has(M("Death23Prefix"), "MarkCasters") && Has(M("Death23Prefix"), "IsOwner"),
           "Marken: eine je Spieler und Ziel (Store, nur Besitzer), Tod beim Besitzer");
        Ok(Has(M("MarkBurstNow"), "GetCharactersInRange") && Seq(M("MarkBurstNow"), "ldarg.2", "GetCharactersInRange", 6), "Ausbruch der Marken sucht vom Fuss des Toten (wie 2.2.5)");
        Ok(Has(M("Brand23"), "EndBrand") && Has(M("BrandTick"), "Periodic23") && Has(M("BrandTick"), "mDeal") && Has(M("BrandTick"), "NearestFoe"),
           "Brands: Grenze beim Wirken, Niflheim ueber DealPeriodic, Thrudheim ueber Deal, Suche nach neuem Traeger");
        // 2.4.4: der Schuss laeuft ueber den Helfer Shoot (neun Parameter ab PoV 7.5.0), bis 2.4.3 direkt ueber mShootFx.Invoke
        Ok(Has(M("RavenHitPostfix"), "ForkDirs") && (Has(M("RavenHitPostfix"), "PoVGemLevelsPlugin::Shoot") || Has(M("RavenHitPostfix"), "mShootFx")) && Has(M("RavenHitPostfix"), "mCastCopy") && Has(M("RavenHitPrefix"), "forks"),
           "Twin Ravens: zwei Schuesse ueber PoVs Shoot, die Teile gabeln nicht wieder");
        Ok(Has(M("KissTick"), "TouchingFoe") && Has(M("MantleTick"), "FoesTouching") && Has(M("TouchingFoe"), "GetRadius") && Has(M("TouchingFoe"), "GetHeight"),
           "Draugr's Kiss und der kalte Boden messen bis zum Koerper der Kreatur (Radius, Hoehe), nicht nur zum Fuss");
        Ok(Has(M("BrandTick"), "ReferenceEquals") && Has(M("KissTick"), "ReferenceEquals"), "Brand und Kiss: ein zerstoerter Traeger zaehlt als tot");
        Ok(Has(M("Bellow23Postfix"), "mHitCtx") && Has(M("InitGems23"), "PassiveTree.HitContext"), "Jötunn's Bellow: kein Nachbeben auf Nachbeben oder Wiederholungen (HitContext.Current)");
        Ok(Has(M("Bellow23Postfix"), "mAfterQueue") && Has(M("JotunnBellow"), "Stagger") && Has(M("JotunnBellow"), "IsBoss"), "Jötunn's Bellow: Taumeln ohne Bosse, Nachbeben ueber Aftershock.Queue");
        // Korrekturen nach dem Zusammenfuehren (Kanal-Pruefung): feste Treffer, RPC-Anmeldung, Twin Ravens, Hinrichtungs-Fenster
        Ok(Has(M("InitGems23"), "NoCrit") && Has(M("InitGems23"), "PassiveTree.Combat+Echo") && Has(M("InitGems23"), "Seal23Prefix") && Has(M("Seal23"), "mNoCrit") && Has(M("Seal23"), "mEchoMark"),
           "feste Treffer: CriticalHits.NoCrit und Combat/Echo.Mark gebunden, Prefix vor PoVs Prefix");
        Ok(Has(M("Seal23Prefix"), "inCopy23") && Has(M("Seal23Prefix"), "Seal23") && M("Seal23Prefix").Parameters.Count == 1 && M("Seal23Prefix").Parameters[0].Name == "hit",
           "Seal23Prefix: nur im Kopie-Fenster, Parameter hit");
        Ok(Has(M("Burst23"), "Seal23") && Has(M("Burst23"), "inCopy23") && Has(M("Burst23"), "::Damage(") && Has(M("MarkBurstNow"), "Burst23") && !Has(M("MarkBurstNow"), "::Damage(") &&
           Has(M("DoomBurst"), "Burst23") && !Has(M("DoomBurst"), "::Damage(") && Has(M("DamnBurstNow"), "Burst23") && !Has(M("DamnBurstNow"), "::Damage("),
           "Ausbrueche (Skadi's/Thor's Mark, Doom, Damnation) laufen als feste Treffer ueber Burst23");
        Ok(Has(M("Gems23Tick"), "EnsureRpc23"), "EnsureRpc23 auch im Tick (Empfang ohne vorheriges Senden)");
        Ok(Math.Abs((float)p.GetField("CullHold", S).GetValue(null) - 0.3f) < 0.0001f, "Thread-Cutter: Hinrichtungs-Eintrag haelt 0,3 s");
        Ok((bool)Call("NoForkId", "senf-tech-rime-edge") && (bool)Call("NoForkId", "senf-tech-surtr") && (bool)Call("NoForkId", "senf-tech-fylgja") && !(bool)Call("NoForkId", "senf-tech-gungnir") &&
           !(bool)Call("NoForkId", "senf-tech-hraesvelg") && !(bool)Call("NoForkId", "senf-tech-thunder-shaft") && Has(M("SupportsPostfix"), "NoFork23"),
           "Twin Ravens passt nicht an gerechnete Geschosse (Rime Edge, Surtr's Strike, Fylgja Blade)");
        // Entscheidungen des Nutzers 06.12.2026: Heilungen zaehlen die Heilungs-Wirkung einmal (PoV beim Empfaenger), Fenrir's Pup volles Leben
        Ok(Has(M("FxHealSent"), "fxHealRaw") && Has(M("FxNow"), "fxHealRaw") && Has(M("FxNow"), "HealingFactor") && Has(M("ValkyrieCry"), "FxHealSent") && !Has(M("ValkyrieCry"), "\"heal\""),
           "Heilungen: gesendeter Betrag ohne Heilungs-Wirkung (FxHealSent), Anzeige mit (FxNow)");
        Ok(Has(M("ScenePostfix"), "PupLeaveAlone") && Has(M("PupLeaveAlone"), "Valheiman.Api.Creatures") && Has(M("PupLeaveAlone"), "LeaveAlone"), "Fenrir's Pup: von PoVs Skalierung zahmer Kreaturen ausgenommen");
        Ok(Has(M("RavenHitPostfix"), "mMakeEthereal") && Has(M("RavenHitPostfix"), "mEtherealShare"), "Twin Ravens: Teile aetherisch, sobald der Anteil bekannt ist");
        Ok(Has(M("Death23Prefix"), "mMinionIs") && Has(M("KeeperOf"), "pt_minion_keeper") && Has(M("KeeperOf"), "pt.gem.owner") && Has(M("KeeperOf"), "senf.pup.owner") &&
           Has(M("SummonPup"), "senf.pup.owner"), "Death-Song: Halter aus MinionLife, pt_minion_keeper, pt.gem.owner oder dem Wolf-Schluessel (ab 2.3 gesetzt)");
        Ok(Has(M("ChantTick"), "Channelling") && Has(M("Channelling"), "mSpinning") && Has(M("Channelling"), "ChannelTagged") && Has(M("ChantTick"), "FireEvent"),
           "Seidr Chant: Kanal-Schalter oder gehaltener Angriff mit Tag Channeling, Ereignis ueber FireEvent");
        Ok(Has(M("ZonePulse"), "MantlePulse") && Has(M("Rpc23Prefix"), "MantleStill") && Has(M("MantleTick"), "Periodic23"), "Rime Mantle: Wert aus dem Aura-Puls, Minderung im Stand, kalter Boden");
        Ok(Has(M("ApplyUncutLoot"), "UncutFactorNow") && Has(M("UncutFactorNow"), "UncutFactor") && Has(M("Unlock"), "Tier23On"), "Uncut-Faktor im Loot-Gewicht, Stufenschalter in Unlock");
        // ------------------------------------------------------------ 5) 2.3.1: Nachlauf der vier FAILs aus dem Sammellauf vom 06.12.2026
        if (new Version(ver) >= new Version(2, 3, 1))
        {
            // loki: Bonus "naechster Treffer kritisch" (0 bleibt, 1 erzwingen, 2 von selbst kritisch = verbraucht, mit eigener Zeile)
            Ok((int)Call("LokiCrit", false, true, true) == 1 && (int)Call("LokiCrit", true, true, true) == 2 && (int)Call("LokiCrit", false, false, true) == 0 &&
               (int)Call("LokiCrit", true, false, true) == 0 && (int)Call("LokiCrit", false, true, false) == 0 && (int)Call("LokiCrit", true, true, false) == 0,
               "LokiCrit: erzwingen nur bei direktem Treffer mit offenem Bonus; ein von selbst kritischer Treffer verbraucht ihn; sonst bleibt er stehen");
            Ok(Has(M("Hit23Prefix"), "LokiCrit") && Has(M("Hit23Prefix"), " (erzwungen x") && Has(M("Hit23Prefix"), " (von selbst kritisch"),
               "Loki's Mark: Hit23Prefix entscheidet ueber LokiCrit und schreibt fuer beide Faelle eine Zeile (erzwungen / von selbst kritisch)");
            // forefathers, splinter: Nachbarsuche mit Sicht vom Suchpunkt oder von einem Augpunkt darueber
            float lift = (float)p.GetField("SightLift", S).GetValue(null);
            Ok(Near(lift, 1.2f) && Near(Fl("EyeHeight", 10f, 12.5f), 12.5f) && Near(Fl("EyeHeight", 10f, 10.4f), 11.2f) && Near(Fl("EyeHeight", -3f, -3f), -1.8f),
               "EyeHeight: Koerpermitte des Ziels, mindestens 1,2 m ueber seinem Fuss (Troll 2,5 m: Mitte; Greyling 0,4 m: 1,2 m)");
            Ok(Has(M("InitGems23"), "PassiveTree.AreaReach") && Has(M("InitGems23"), "ldstr Reaches") && Has(M("InitGems23"), "ldstr Enemy") && Has(M("InitGems23"), "mReaches") &&
               Has(M("InitGems23"), "mEnemyFn"), "InitGems23 bindet AreaReach.Reaches und GemRuntime.Enemy");
            Ok(Has(M("FoesFrom"), "GetCharactersInRange") && Count(M("FoesFrom"), "mEnemyFn") >= 2 && Count(M("FoesFrom"), "ldsfld System.Reflection.MethodInfo " + Plugin + "::mReaches") == 3 &&
               Has(M("FoesFrom"), "mEnemiesNear") && Has(M("FoesFrom"), "IsDead"),
               "FoesFrom: Abstand ueber GetCharactersInRange, PoVs Feind-Regel, Sicht vom Suchpunkt ODER vom Augpunkt; ohne die Bindungen PoVs EnemiesNear wie bis 2.3.0");
            Ok(Has(M("FoesNear"), "FoesFrom") && Has(M("FoesNear"), "ldc.r4 1.2") && !Has(M("FoesNear"), "mEnemiesNear"), "FoesNear: Augpunkt 1,2 m ueber dem Suchpunkt (alle Aufrufer)");
            Ok(Has(M("FoesAround"), "FoesFrom") && Has(M("FoesAround"), "GetCenterPoint") && Has(M("FoesAround"), "EyeHeight") && Has(M("FoesAround"), "get_transform"),
               "FoesAround: Abstand vom Fuss des Ziels, Sicht vom Fuss oder von seiner Koerpermitte, das Ziel verdeckt nichts");
            Ok(Count(M("Hit23Prefix"), "::FoesAround(") == 2 && Count(M("Hit23Prefix"), "::FoesNear(") == 1,
               "Hit23Prefix: Forefathers' Cry und Splintering Blow suchen ueber FoesAround, Ullr's Mark weiter ueber FoesNear (" + Count(M("Hit23Prefix"), "::FoesAround(") + "/" +
               Count(M("Hit23Prefix"), "::FoesNear(") + ")");
            // starkad: Support am Knoten der Technik oder am Knoten des Treffers, sonst eine Zeile mit dem Grund
            Ok((int)Call("StarkadNode", true, false) == 0 && (int)Call("StarkadNode", true, true) == 0 && (int)Call("StarkadNode", false, true) == 1 && (int)Call("StarkadNode", false, false) == -1,
               "StarkadNode: erst der Knoten der Technik, dann der Knoten des Treffers, sonst keiner");
            Ok(Has(M("Hit23CPrefix"), "NodeOfTech") && Has(M("Hit23CPrefix"), "NodeOfHit") && Has(M("Hit23CPrefix"), "StarkadHit") && M("StarkadHit") != null && M("StarkadHit").Parameters.Count == 5,
               "Hit23CPrefix gibt StarkadHit beide Knoten (Technik und Treffer)");
            Ok(Count(M("StarkadHit"), "::SupportAt(") == 2 && Has(M("StarkadHit"), "StarkadNode") && Count(M("StarkadHit"), "::StarkadWhy(") == 2 && Has(M("StarkadHit"), "RepeatDelay"),
               "StarkadHit: sucht den Support an beiden Knoten, meldet den Grund, wenn nichts wiederholt wird");
            Ok(Has(M("StarkadWhy"), "starkadWhyAt") && Has(M("StarkadWhy"), "fNodeWhy") && Has(M("StarkadWhy"), "fSchemeNodes") && Has(M("StarkadWhy"), " ohne Wiederholung (") &&
               Has(M("StarkadWhy"), "[Gem-Diag] Starkad's Fury: Weg Nahkampftreffer gegen "),
               "StarkadWhy: hoechstens alle 2 s, nur wenn der Support am Board liegt, mit Zustand und Grund laut PoV");
            foreach (string pov in povs)
            {
                var m = ModuleDefinition.ReadModule(pov);
                string v = "PoV " + ((pov.Contains("7.5.") || pov.Contains("pov750")) ? "7.5.0" : pov.Contains("7.4.0") ? "7.4.0" : pov.Contains("7.3.0") ? "7.3.0" : pov.Contains("7.2.1") ? "7.2.1" : pov.Contains("7.1.2") ? "7.1.2" : pov.Contains("server-pov7") ? "7.0.2" : pov.Contains("7.0.3") ? "7.0.3" : "?");
                Func<string, TypeDefinition> T = n => m.GetTypes().FirstOrDefault(x => x.FullName == n);
                var reach = T("PassiveTree.AreaReach") != null ? T("PassiveTree.AreaReach").Methods.FirstOrDefault(x => x.Name == "Reaches" && x.Parameters.Count == 3) : null;
                Ok(reach != null && reach.IsStatic && reach.ReturnType.Name == "Boolean" && reach.Parameters[0].ParameterType.Name == "Vector3" &&
                   reach.Parameters[1].ParameterType.Name == "Character" && reach.Parameters[2].ParameterType.Name == "Transform", v + ": AreaReach.Reaches(Vector3, Character, Transform)");
                var enemy = T("PassiveTree.Gems.GemRuntime") != null ? T("PassiveTree.Gems.GemRuntime").Methods.FirstOrDefault(x => x.Name == "Enemy" && x.Parameters.Count == 2) : null;
                Ok(enemy != null && enemy.IsStatic && enemy.ReturnType.Name == "Boolean" && enemy.Parameters[0].ParameterType.Name == "Character" &&
                   enemy.Parameters[1].ParameterType.Name == "Player", v + ": GemRuntime.Enemy(Character, Player)");
                // Beleg fuer die Ursache: PoVs EnemiesNear prueft die Sicht nur vom Suchpunkt (InRange mit dem Punkt, ohne eigenes Transform)
                var near = T("PassiveTree.Gems.GemRuntime").Methods.FirstOrDefault(x => x.Name == "EnemiesNear" && x.Parameters.Count == 3);
                var inRange = T("PassiveTree.AreaReach").Methods.FirstOrDefault(x => x.Name == "InRange");
                var clear = T("PassiveTree.AreaReach").Methods.FirstOrDefault(x => x.Name == "Clear");
                Ok(near != null && Seq(near, "ldarg.0", "AreaReach::InRange", 5) && inRange != null && Has(inRange, "GetCharactersInRange") && Has(inRange, "AreaReach::Filter") &&
                   clear != null && Count(clear, "AreaReach::Solid") == 2 && Has(clear, "op_UnaryNegation"),
                   v + ": EnemiesNear = GetCharactersInRange + Sichtfilter vom Suchpunkt, je Strahl hin und zurueck (zwei Solid-Pruefungen)");
                var chance = T("PassiveTree.CriticalHits").Methods.FirstOrDefault(x => x.Name == "Chance" && x.Parameters.Count == 4);
                var apply = T("PassiveTree.CriticalHits").Methods.FirstOrDefault(x => x.Name == "Apply" && x.Parameters.Count == 3);
                Ok(chance != null && chance.IsStatic && chance.ReturnType.Name == "Single" && apply != null && Seq(apply, "CriticalHits::Chance(", "ble", 60) && Has(apply, "Budget::Crit"),
                   v + ": CriticalHits.Apply wuerfelt nur bei Chance ueber 0 (der Autopilot stellt sie fuer die Probe im Fall loki auf 0)");
            }
        }

        // ------------------------------------------------------------ 6) 2.3.2: Swift Steel mit Zaubertempo, Battle Hymn nur eine Aura
        if (new Version(ver) >= new Version(2, 3, 2))
        {
            object haste = byId["senf-haste-aura"];
            var hStats = ((IList)F(haste, "ModStats")).Cast<string>().ToList();
            var hPars = ((IList)F(haste, "ModParams")).Cast<int>().ToList();
            var hNames = ((IList)F(haste, "Params")).Cast<string>().ToList();
            var hVals = ((IList)F(haste, "Values")).Cast<float>().ToList();
            Ok(hStats.SequenceEqual(new[] { "AttackSpeedPct", "CastSpeedPct" }) && hPars.SequenceEqual(new[] { 0, 0 }) && hNames.SequenceEqual(new[] { "speed" }) &&
               Near(hVals[0], 0.08f) && ((IList)F(haste, "Grows")).Contains("speed") && Convert.ToInt64(F(haste, "Tags")) == 516,
               "Swift Steel: AttackSpeedPct und CastSpeedPct aus demselben Wert 'speed' (8 %, waechst mit dem Rang), Tags unveraendert BuffAura | Area");
            string hText = (string)F(haste, "Text");
            Ok(hText == "The bearer and allies within {radius} m have +{speed} attack and cast speed." && Holes(hText).SequenceEqual(new[] { "radius", "speed" }),
               "Swift Steel: Tooltip 'attack and cast speed', ein Wert {speed} fuer beide (die Anzeige 'now' stimmt damit fuer beide)");
            object hymn = byId["senf-battle-hymn"];
            string yText = (string)F(hymn, "Text");
            Ok(yText.EndsWith(" Supports only one aura.") && yText.Contains("{move}") && yText.Contains("{upkeep}"), "Battle Hymn: Tooltip endet mit 'Supports only one aura.'");
            var two = new List<string> { "r1s0", "r0s1" };
            Ok((bool)Call("HymnFirst", two, "r0s1") && !(bool)Call("HymnFirst", two, "r1s0") && (bool)Call("HymnFirst", new List<string> { "r2s3" }, "r2s3") &&
               (bool)Call("HymnFirst", two, "r9s9") && (bool)Call("HymnFirst", null, "r0s1") && (bool)Call("HymnFirst", two, null),
               "HymnFirst: von mehreren Auren mit demselben Battle Hymn zaehlt nur die mit dem kleinsten Zellnamen; unbekannte Lage wie bisher");
            Ok(Has(M("BuffPrefix"), "HymnHere") && Has(M("HymnHere"), "fSchemeNodes") && Has(M("HymnHere"), "fNodeSupports") && Has(M("HymnHere"), "fNodeState") &&
               Has(M("HymnHere"), "HymnFirst"), "BuffPrefix gibt das Bewegungstempo von Battle Hymn nur an einer Aura (HymnHere: arbeitende Knoten, die den Support tragen)");
            foreach (string pov in povs)
            {
                var m = ModuleDefinition.ReadModule(pov);
                string v = "PoV " + ((pov.Contains("7.5.") || pov.Contains("pov750")) ? "7.5.0" : pov.Contains("7.4.0") ? "7.4.0" : pov.Contains("7.3.0") ? "7.3.0" : pov.Contains("7.2.1") ? "7.2.1" : pov.Contains("7.1.2") ? "7.1.2" : pov.Contains("server-pov7") ? "7.0.2" : pov.Contains("7.0.3") ? "7.0.3" : "?");
                Func<string, TypeDefinition> T = n => m.GetTypes().FirstOrDefault(x => x.FullName == n);
                var stat = T("PassiveTree.Stat");
                Func<string, long> SV = n => { var f = stat != null ? stat.Fields.FirstOrDefault(x => x.Name == n) : null; return f != null && f.HasConstant ? Convert.ToInt64(f.Constant) : -1; };
                var bonus = T("PassiveTree.WeaponAffixes") != null ? T("PassiveTree.WeaponAffixes").Methods.FirstOrDefault(x => x.Name == "SpeedBonus") : null;
                Ok(SV("AttackSpeedPct") >= 0 && SV("CastSpeedPct") >= 0 && bonus != null && Has(bonus, "ldc.i4.s " + SV("AttackSpeedPct")) && Has(bonus, "ldc.i4 " + SV("CastSpeedPct")) &&
                   Has(bonus, "WeaponProfile::Combat"),
                   v + ": Stat AttackSpeedPct (" + SV("AttackSpeedPct") + ") und CastSpeedPct (" + SV("CastSpeedPct") + "); WeaponAffixes.SpeedBonus nimmt je Waffe genau einen der beiden");
                var finish = T("PassiveTree.Progress") != null ? T("PassiveTree.Progress").Methods.FirstOrDefault(x => x.Name == "FinishStats") : null;
                Ok(finish != null && Has(finish, "GemAuras::AddStats"), v + ": gehaltene Aura-Buffs gehen ueber Progress.FinishStats in die Werte des Spielers (daran misst der Autopilot)");
            }
        }

        // ------------------------------------------------------------ 7) 2.3.3: Nachlauf des zweiten Kurzlaufs (06.12.2026, 2.3.1: 307/5)
        if (new Version(ver) >= new Version(2, 3, 3))
        {
            // Nachbarsuche: zuerst PoVs eigene Suche (nie weniger als 2.3.0), dazu Augpunkt, Auge des Spielers, Koerper beruehren sich
            var ff = M("FoesFrom");
            int iNear = -1, iRange = -1;
            if (ff != null)
            {
                var ins = ff.Body.Instructions.ToList();
                iNear = ins.FindIndex(i => (i.OpCode + " " + (i.Operand ?? "")).Contains("::mEnemiesNear"));
                iRange = ins.FindIndex(i => (i.OpCode + " " + (i.Operand ?? "")).Contains("GetCharactersInRange"));
            }
            Ok(iNear >= 0 && iRange > iNear && Has(ff, "GetEyePoint") && Has(ff, "BodiesTouch") && Has(ff, "GetRadius") && Has(ff, "foesHidden") && Has(ff, "::Contains("),
               "FoesFrom: erst PoVs EnemiesNear (was 2.3.0 fand, bleibt), dann Gegner im Radius mit Sicht vom Augpunkt, vom Auge des Spielers oder mit Koerperkontakt");
            Ok((bool)Call("BodiesTouch", 1.3f, 1.2f, 0.3f) && (bool)Call("BodiesTouch", 2.0f, 1.2f, 0.3f) && !(bool)Call("BodiesTouch", 2.1f, 1.2f, 0.3f) &&
               !(bool)Call("BodiesTouch", 3.5f, 1.2f, 0.3f) && (bool)Call("BodiesTouch", 0.4f, -1f, -1f) && !(bool)Call("BodiesTouch", 0.6f, -1f, -1f),
               "BodiesTouch: Abstand der Fuesse minus beide Radien hoechstens 0,5 m (Greyling 1,3 m hinter einem Troll: ja; 3,5 m daneben: nein)");
            Ok((string)Call("HiddenNote", 0) == "" && (string)Call("HiddenNote", 2) == ", 2 im Radius ohne Sichtlinie", "HiddenNote: Zusatz nur, wenn Gegner im Radius an der Sichtlinie scheiterten");
            Ok(Has(M("Hit23Prefix"), "HiddenNote") && Count(M("Hit23Prefix"), "::foesHidden") == 2 && Has(M("ThunderLeap"), "HiddenNote") && Has(M("ThunderLeap"), "::foesHidden"),
               "Splintering Blow, Ullr's Mark und Thunder Shaft schreiben in ihre Zeile, wie viele Gegner im Radius ohne Sichtlinie blieben");
            // Starkad's Fury: eigene Regel, wenn PoV den Schlag der Technik nicht als Nahkampftreffer zaehlt; ein Satz Wiederholungen je Angriff und Ziel
            Ok((bool)Call("StarkadOwnRule", true, true, false, false, 0) && (bool)Call("StarkadOwnRule", true, true, false, false, 8192 | 134217728) &&
               !(bool)Call("StarkadOwnRule", false, true, false, false, 0) && !(bool)Call("StarkadOwnRule", true, false, false, false, 0) &&
               !(bool)Call("StarkadOwnRule", true, true, true, false, 0) && !(bool)Call("StarkadOwnRule", true, true, false, true, 0) &&
               !(bool)Call("StarkadOwnRule", true, true, false, false, 16) && !(bool)Call("StarkadOwnRule", true, true, false, false, 1024),
               "StarkadOwnRule: nur am Knoten der Technik, nur Angriffstreffer nach PoV, nicht Fernkampf, kein Geschoss, nicht Area oder Blast");
            Ok(Has(M("StarkadHit"), "StarkadOwnRule") && Has(M("StarkadHit"), "StarkadParts") && Has(M("StarkadHit"), "repeatAttack") && Has(M("StarkadHit"), "repeatSeen") &&
               Has(M("StarkadHit"), "eigene Regel, PoV: ") && Has(M("StarkadHit"), "PoV zaehlt den Treffer nicht als Nahkampftreffer: "),
               "StarkadHit: PoVs Regel, sonst die eigene; Grund mit den Einzelteilen in der Zeile; je Angriff und Ziel ein Satz Wiederholungen");
            Ok(Has(M("StarkadParts"), "mIsAttackHit") && Has(M("StarkadParts"), "mTagsOf") && Has(M("StarkadParts"), "mIsProjHit") && Has(M("StarkadParts"), "mHitCtx") &&
               Has(M("StarkadParts"), "fProfCombat") && Has(M("StarkadParts"), "Einzelteile nicht lesbar"),
               "StarkadParts liest PoVs IsAttackHit, TagsOf, HitContext, IsProjectile und das Waffenprofil; ohne Bindungen keine eigene Regel");
            Ok(Has(M("InitGems23"), "ldstr IsAttackHit") && Has(M("InitGems23"), "ldstr TagsOf") && Has(M("InitGems23"), "ldstr IsProjectile") && Has(M("InitGems23"), "ldstr WeaponOf") &&
               Has(M("InitGems23"), "PassiveTree.WeaponProfile"), "InitGems23 bindet die Einzelteile von PoVs IsMeleeAttackHit");
            foreach (string pov in povs)
            {
                var m = ModuleDefinition.ReadModule(pov);
                string v = "PoV " + ((pov.Contains("7.5.") || pov.Contains("pov750")) ? "7.5.0" : pov.Contains("7.4.0") ? "7.4.0" : pov.Contains("7.3.0") ? "7.3.0" : pov.Contains("7.2.1") ? "7.2.1" : pov.Contains("7.1.2") ? "7.1.2" : pov.Contains("server-pov7") ? "7.0.2" : pov.Contains("7.0.3") ? "7.0.3" : "?");
                Func<string, TypeDefinition> T = n => m.GetTypes().FirstOrDefault(x => x.FullName == n);
                var kinds = T("PassiveTree.HitKinds"); var crit = T("PassiveTree.CriticalHits"); var prof = T("PassiveTree.WeaponProfile"); var tag = T("PassiveTree.HitTag");
                Func<TypeDefinition, string, MethodDefinition> One = (t, n) => t != null ? t.Methods.FirstOrDefault(x => x.Name == n && x.IsStatic && x.Parameters.Count == 1 && x.Parameters[0].ParameterType.Name == "HitData") : null;
                Func<string, long> TV = n => { var f = tag != null ? tag.Fields.FirstOrDefault(x => x.Name == n) : null; return f != null && f.HasConstant ? Convert.ToInt64(f.Constant) : -1; };
                var isAtk = One(kinds, "IsAttackHit"); var isMelee = One(kinds, "IsMeleeAttackHit");
                Ok(isAtk != null && isAtk.ReturnType.Name == "Boolean" && One(crit, "TagsOf") != null && One(crit, "IsProjectile") != null && One(crit, "WeaponOf") != null &&
                   prof != null && prof.Fields.Any(x => x.Name == "Combat" && !x.IsStatic),
                   v + ": HitKinds.IsAttackHit, CriticalHits.TagsOf/IsProjectile/WeaponOf(HitData) und WeaponProfile.Combat");
                Ok(isMelee != null && Has(isMelee, "HitKinds::IsAttackHit") && Has(isMelee, "HitData::m_ranged") && Has(isMelee, "CriticalHits::IsProjectile") &&
                   Has(isMelee, "WeaponProfile::Combat") && Has(isMelee, "ldc.i4 1040") && TV("Area") == 16 && TV("Blast") == 1024,
                   v + ": IsMeleeAttackHit = Angriffstreffer, nicht Fernkampf, kein Geschoss, Waffenprofil Nahkampf, nicht Area (16) oder Blast (1024); die eigene Regel laesst nur das Waffenprofil weg");
            }
        }

        // ------------------------------------------------------------ 8) 2.3.4: Schleiffenster ohne Ellipsis-Warnungen
        if (new Version(ver) >= new Version(2, 3, 4))
        {
            // jede Schriftzuweisung des Fensters laeuft ueber CwSkinFont; dort wird aus "Ellipsis" (1) gleich "Truncate" (3)
            var all8 = new List<TypeDefinition>();
            Action<TypeDefinition> walk = null;
            walk = t => { all8.Add(t); foreach (var n in t.NestedTypes) walk(n); };
            foreach (var t in pm.Types) walk(t);
            var allM = all8.SelectMany(t => t.Methods).Where(x => x.HasBody).ToList();
            var fontSetters = allM.Where(x => Has(x, "TMP_Text::set_font(")).Select(x => x.Name).Distinct().ToList();
            var overSetters = allM.Where(x => Has(x, "::set_overflowMode(")).Select(x => x.Name).Distinct().OrderBy(x => x).ToList();
            MethodDefinition sf = allM.FirstOrDefault(x => x.Name == "CwSkinFont"), one = allM.FirstOrDefault(x => x.Name == "CwOneLine");
            Ok(fontSetters.SequenceEqual(new[] { "CwSkinFont" }) && sf != null && Seq(sf, "TMP_Text::set_font(", "TMP_Text::get_overflowMode(", 3) &&
               Seq(sf, "get_overflowMode", "ldc.i4.1", 1) && Seq(sf, "ldc.i4.3", "::set_overflowMode(", 1) && !Seq(sf, "ldc.i4.1", "::set_overflowMode(", 1),
               "CwSkinFont: einzige Stelle, die eine Schrift setzt (" + string.Join(", ", fontSetters) + "); steht der Text auf Ellipsis, bekommt er Truncate");
            Ok(Count(allM.FirstOrDefault(x => x.Name == "CwSkinText"), "::CwSkinFont(") == 1 && Count(allM.FirstOrDefault(x => x.Name == "CwSkinButton"), "::CwSkinFont(") == 1 &&
               Count(allM.FirstOrDefault(x => x.Name == "CwSkinField"), "::CwSkinFont(") == 2,
               "Texte (CwSkinText), Knoepfe (CwSkinButton) und das Suchfeld mit Platzhalter (CwSkinField) nehmen die Schrift ueber CwSkinFont");
            Ok(overSetters.SequenceEqual(new[] { "CwOneLine", "CwSkinFont" }) && one != null && Has(one, "::cwThemed") && Has(one, "ldc.i4.3") && Has(one, "ldc.i4.1") &&
               Has(one, "set_enableAutoSizing") && Has(one, "set_fontSizeMin"),
               "CwOneLine: Text schrumpft (Auto-Groesse); Ueberlauf im SeneaL-Look Truncate, im Holz-Look wie bisher Ellipsis; sonst setzt nichts den Ueberlauf (" +
               string.Join(", ", overSetters) + ")");
            var users = allM.Where(x => Has(x, "::CwOneLine(")).Select(x => x.Name).Distinct().OrderBy(x => x).ToList();
            Ok(users.SequenceEqual(new[] { "CwChip", "CwDrawFilters", "CwTabBtn" }), "CwOneLine gilt fuer Reiter, Chips und 'Clear filters' (" + string.Join(", ", users) + ")");
            // Beleg: PoVs Label-Fabrik des Schleiffensters setzt fuer jeden Text Ellipsis (1)
            foreach (string pov in povs)
            {
                var m = ModuleDefinition.ReadModule(pov);
                string v = "PoV " + ((pov.Contains("7.5.") || pov.Contains("pov750")) ? "7.5.0" : pov.Contains("7.4.0") ? "7.4.0" : pov.Contains("7.3.0") ? "7.3.0" : pov.Contains("7.2.1") ? "7.2.1" : pov.Contains("7.1.2") ? "7.1.2" : pov.Contains("server-pov7") ? "7.0.2" : pov.Contains("7.0.3") ? "7.0.3" : "?");
                var cwT = m.GetTypes().FirstOrDefault(x => x.FullName == "PassiveTree.Gems.GemCutWindow");
                var lab = cwT != null ? cwT.Methods.FirstOrDefault(x => x.Name == "Label" && x.IsStatic) : null;
                Ok(lab != null && Seq(lab, "ldc.i4.1", "TMP_Text::set_overflowMode(", 1), v + ": GemCutWindow.Label setzt den Ueberlauf jedes Textes auf Ellipsis (darum warnt auch die Trefferzahl, nicht nur CwOneLine)");
            }
            // Beleg: TextMeshPro schaltet bei fehlendem Zeichen je Text auf Truncate (3) und warnt
            string tmpDll = dirs.Select(d => Path.Combine(d, "Unity.TextMeshPro.dll")).FirstOrDefault(File.Exists);
            if (tmpDll == null) Console.WriteLine("  Hinweis: Unity.TextMeshPro.dll nicht in den Suchordnern, Beleg zu TextMeshPro nicht geprueft");
            else
            {
                var tm = ModuleDefinition.ReadModule(tmpDll);
                var ugui = tm.GetTypes().FirstOrDefault(x => x.FullName == "TMPro.TextMeshProUGUI");
                var sa = ugui != null ? ugui.Methods.FirstOrDefault(x => x.Name == "SetArraySizes") : null;
                var modes = tm.GetTypes().FirstOrDefault(x => x.FullName == "TMPro.TextOverflowModes");
                Func<string, long> MV = n => { var f = modes != null ? modes.Fields.FirstOrDefault(x => x.Name == n) : null; return f != null && f.HasConstant ? Convert.ToInt64(f.Constant) : -1; };
                Ok(sa != null && Has(sa, "The character used for Ellipsis is not available in font asset [") && Seq(sa, "ldc.i4.3", "TMP_Text::m_overflowMode", 2) &&
                   Has(sa, "Debug::LogWarning") && MV("Ellipsis") == 1 && MV("Truncate") == 3,
                   "TextMeshProUGUI.SetArraySizes: fehlt das Zeichen, schaltet TMP den Text auf Truncate (3) und warnt einmal je Text (" + Path.GetFileName(Path.GetDirectoryName(tmpDll)) + ")");
            }
        }

        // je Gem eine Diagnosezeile
        var diag = new Dictionary<string, string>
        {
            { "Thrudheim Brand", "Brand23" }, { "Niflheim Brand", "Brand23" }, { "Loki's Mark", "Hit23Prefix" }, { "Ullr's Mark", "Hit23Prefix" },
            { "Skadi's Mark", "MarkBurstNow" }, { "Thor's Mark", "MarkBurstNow" }, { "Valkyrie's Cry", "ValkyrieCry" }, { "Forefathers' Cry", "ForefathersCry" },
            { "Jötunn's Bellow", "JotunnBellow" }, { "Draugr's Kiss", "DraugrKiss" }, { "Sword-Age", "SwordAge" }, { "Rime Mantle", "Rpc23Prefix" },
            { "Splintering Blow", "Hit23Prefix" }, { "Twin Ravens", "RavenHitPostfix" }, { "Thread-Cutter", "Hit23Prefix" }, { "Death-Song", "OnMark" },
            { "Seiðr Chant", "ChantTick" }
        };
        var noDiag = diag.Where(kv => !HasIn(pt, kv.Value, kv.Key)).Select(kv => kv.Key).ToList();
        Ok(noDiag.Count == 0 && HasIn(pt, "Hit23Prefix", "[Gem-Diag] ") && HasIn(pt, "RavenHitPostfix", "[Gem-Diag] "),
           "je Gem der Stufe A eine Zeile [Gem-Diag] am Ausloeseweg" + (noDiag.Count > 0 ? " (fehlt " + string.Join(",", noDiag) + ")" : ""));

        Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle)" : "FEHLER: " + bad + " von " + cases);
        return bad;
    }

    static bool HasStr(TypeDefinition t, string s)
    {
        if (t == null) return false;
        foreach (var m in t.Methods) if (m.HasBody && m.Body.Instructions.Any(i => i.Operand is string && (string)i.Operand == s)) return true;
        foreach (var n in t.NestedTypes) if (HasStr(n, s)) return true;
        return false;
    }

    static bool HasAny(TypeDefinition t, string s)
    {
        foreach (var m in t.Methods) if (Has(m, s)) return true;
        foreach (var n in t.NestedTypes) if (HasAny(n, s)) return true;
        return false;
    }

    // s in einer Methode, deren Name name enthaelt (auch Lambdas/Closures in geschachtelten Typen)
    static bool HasIn(TypeDefinition t, string name, string s)
    {
        foreach (var m in t.Methods) if (m.Name.Contains(name) && Has(m, s)) return true;
        foreach (var n in t.NestedTypes) if (HasIn(n, name, s)) return true;
        return false;
    }

    static bool Has(MethodDefinition m, string s)
    {
        if (m == null || !m.HasBody) return false;
        foreach (var i in m.Body.Instructions) if ((i.OpCode + " " + (i.Operand ?? "")).Contains(s)) return true;
        return false;
    }

    static int Count(MethodDefinition m, string s)
    {
        if (m == null || !m.HasBody) return 0;
        int n = 0;
        foreach (var i in m.Body.Instructions) if ((i.OpCode + " " + (i.Operand ?? "")).Contains(s)) n++;
        return n;
    }

    static bool Seq(MethodDefinition m, string a, string b, int within)
    {
        if (m == null || !m.HasBody) return false;
        var ins = m.Body.Instructions.ToList();
        for (int k = 0; k < ins.Count; k++)
        {
            if (!(ins[k].OpCode + " " + (ins[k].Operand ?? "")).Contains(a)) continue;
            int hi = Math.Min(ins.Count, k + 1 + within);
            for (int j = k + 1; j < hi; j++) if ((ins[j].OpCode + " " + (ins[j].Operand ?? "")).Contains(b)) return true;
        }
        return false;
    }
}

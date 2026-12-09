// Offline-Pruefung 2.3.0 Stufe D (Fallen und Totems: Gleipnir Snare, Nithing Pole, Runestone; Docs\SkillGems-2.3-Entwurf.md):
// (1) Daten: Ids, Namen, Texte mit allen Platzhaltern, Werte Rang 1, Tags, Flavor, Schneidestufen wie im Entwurf, Stufe (Tier23 = 4),
//     Icons item_/hex_, Ereignis 115,
// (2) reine Rechnungen: Lebenszeit am Objekt (TotemFate), Schaden und Leben der Neidstange, Festhalten/Verlangsamen, Abzug des
//     Runensteins, Massstab der Optik, Platz neben dem Ziel, Drehung,
// (3) PoV-IL 7.2.x und Valheim-IL: jede Stelle, die Gems23D.cs bindet oder patcht, mit Signatur und Parameternamen (Harmony bindet die
//     Parameter und die ___Felder unserer Patches ueber den Namen),
// (4) Einbau: Aufrufe aus InitEffects/Gems23Tick/RunOwn, Patches und Prioritaeten, vernetzte Prefabs ohne Bauteil/Loot, Lebenszeit,
//     Wirkung beim Werfer, eine "[Gem-Diag]"-Zeile je Gem.
// Bauen: csc /target:exe /platform:x64 /r:<Mono.Cecil.dll> Gems23DTest.cs
// Aufruf: Gems23DTest.exe <Plugin-DLL> <PoV-7.2.1-DLL> <Suchordner...> (Managed-Ordner mit assembly_valheim dabei)
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Mono.Cecil;

public static class Gems23DTest
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    const string Plugin = "Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin";
    static int bad, cases;
    static Type p;

    // Id, Name, Tabelle, Schneidestufe (Entwurf, Spalte Stufe), Platzhalter des Textes
    static readonly string[][] D =
    {
        new[] { "senf-gleipnir", "Gleipnir Snare", "Effects", "20", "duration,trigger,hold,share,limit" },
        new[] { "senf-nithing-pole", "Nithing Pole", "Effects", "60", "duration,radius,life" },
        new[] { "senf-runestone", "Runestone", "Triggers", "90", "duration,every,radius,less" },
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

    // Wert eines Params aus den Listen der Tabelle (Effekt: Params/Values/Pcts, Trigger: Extras/ExtraValues/ExtraPcts)
    static bool Val(object o, string param, float value, bool pct)
    {
        foreach (string[] l in new[] { new[] { "Params", "Values", "Pcts" }, new[] { "Extras", "ExtraValues", "ExtraPcts" } })
        {
            var names = F(o, l[0]) as IList; var vals = F(o, l[1]) as IList; var pcts = F(o, l[2]) as IList;
            if (names == null || vals == null || pcts == null) continue;
            int i = names.IndexOf(param);
            if (i >= 0) return Near((float)vals[i], value) && (bool)pcts[i] == pct;
        }
        return false;
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string dll, List<string> povs)
    {
        Assembly pl = Assembly.LoadFrom(dll);
        p = pl.GetType(Plugin, true);
        string ver = (string)p.GetField("PluginVersion", S).GetValue(null);
        Console.WriteLine("Plugin " + ver + ", " + dll);
        if (new Version(ver) < new Version(2, 3, 0)) { Console.WriteLine("  uebersprungen: Gems23DTest gilt ab 2.3.0"); return 0; }

        // ------------------------------------------------------------ 1) Daten
        var byId = new Dictionary<string, object>();
        var tableOf = new Dictionary<string, string>();
        foreach (string t in new[] { "Effects", "CurseSpecs", "Triggers", "Auras", "Supports" })
            foreach (object o in (Array)SF(t)) { byId[(string)F(o, "Id")] = o; tableOf[(string)F(o, "Id")] = t; }
        var missing = D.Where(a => !byId.ContainsKey(a[0])).Select(a => a[0]).ToList();
        Ok(missing.Count == 0, "alle 3 Gems der Stufe D in den Tabellen" + (missing.Count > 0 ? " (fehlt " + string.Join(",", missing) + ")" : ""));
        if (missing.Count > 0) { Console.WriteLine("FEHLER: " + bad + " von " + cases); return bad; }
        Ok(((string[])SF("TierD")).OrderBy(x => x).SequenceEqual(D.Select(a => a[0]).OrderBy(x => x)), "TierD = genau diese 3 Ids");
        Ok((string)SF("GleipnirId") == D[0][0] && (string)SF("PoleId") == D[1][0] && (string)SF("RunestoneId") == D[2][0], "Ids wie im Entwurf (GleipnirId, PoleId, RunestoneId)");
        var cut = (IDictionary)SF("CutLevels");
        var res = new HashSet<string>(pl.GetManifestResourceNames());
        foreach (string[] a in D)
        {
            string id = a[0];
            object o = byId[id];
            var have = new HashSet<string>();
            foreach (string list in new[] { "Params", "Extras" })
            {
                var pars = F(o, list) as IList;
                if (pars != null) foreach (object x in pars) have.Add((string)x);
            }
            var want = new HashSet<string>(a[4].Split(','));
            var holes = new HashSet<string>(Holes((string)F(o, "Text")));
            var miss = holes.Where(h => !have.Contains(h)).ToList();
            bool icons = res.Contains("icons.item_" + id + ".png") && res.Contains("icons.hex_" + id + ".png");
            bool level = cut.Contains(id) && Convert.ToInt32(cut[id]).ToString() == a[3];
            Ok(tableOf[id] == a[2] && (string)F(o, "Name") == a[1] && miss.Count == 0 && holes.SetEquals(want) && have.SetEquals(want) && ((string)F(o, "Text")).Length > 40 &&
               !string.IsNullOrEmpty((string)F(o, "Flavor")) && icons && level && (int)Call("Tier23", id) == 4,
               id + ": Tabelle " + tableOf[id] + ", Name \"" + F(o, "Name") + "\", Platzhalter " + string.Join(",", holes.OrderBy(x => x)) + (miss.Count > 0 ? " FEHLT " + string.Join(",", miss) : "") +
               " = Werte " + string.Join(",", have.OrderBy(x => x)) + ", Icons " + (icons ? "ok" : "FEHLEN") + ", Schneidestufe " + (cut.Contains(id) ? cut[id] : "-") + " (Entwurf " + a[3] + "), Stufe D");
        }
        object snare = byId["senf-gleipnir"], pole = byId["senf-nithing-pole"], stone = byId["senf-runestone"];
        Ok(Val(snare, "share", 1f, true) && Val(snare, "duration", 20f, false) && Val(snare, "trigger", 1.5f, false) && Val(snare, "hold", 3f, false) && Val(snare, "limit", 3f, false),
           "Gleipnir Snare Rang 1: share 100 %, duration 20 s, trigger 1,5 m, hold 3 s, limit 3");
        Ok(Val(pole, "life", 0.5f, true) && Val(pole, "duration", 10f, false) && Val(pole, "radius", 12f, false), "Nithing Pole Rang 1: life 50 %, duration 10 s, radius 12 m");
        Ok(Val(stone, "duration", 12f, false) && Val(stone, "every", 1.2f, false) && Val(stone, "radius", 15f, false) && Val(stone, "less", 0.3f, true),
           "Runestone Rang 1: duration 12 s, every 1,2 s, radius 15 m, less 30 %");
        long damage = 1, hit = 2, area = 4, duration = 32, physical = 8192, construct = 2147483648L;
        Ok(Convert.ToInt64(F(snare, "Tags")) == (damage | hit | duration | physical | construct), "Gleipnir Snare: Tags Damage, Hit, Duration, Physical, Construct (" + F(snare, "Tags") + ")");
        Ok(Convert.ToInt64(F(pole, "Tags")) == (area | duration | construct), "Nithing Pole: Tags Area, Duration, Construct (" + F(pole, "Tags") + ")");
        Ok(Convert.ToInt64(F(stone, "Tags")) == construct, "Runestone: Tag Construct (" + F(stone, "Tags") + ")");
        Ok((int)F(snare, "Needs") == 0 && (int)F(snare, "Any") == 3 && (int)F(pole, "Needs") == 0 && (int)F(pole, "Any") == 3,
           "Falle und Neidstange sind Zauber ueber Trigger: brauchen Ziel oder Position (any 3)");
        var events = new HashSet<int>();
        foreach (object t in (Array)SF("Triggers")) events.Add((int)F(t, "Event"));
        Ok((int)F(stone, "Event") == 115 && (int)SF("EvRunestone") == 115 && events.Count == ((Array)SF("Triggers")).Length && (int)F(stone, "Provides") == 7 &&
           Near((float)F(stone, "Gain"), 100f) && (float)F(stone, "Cooldown") < 1.2f,
           "Runestone: eigenes Ereignis 115 (ohne Doppel), liefert Ziel, Position, Waffe (7), Energie 100 je Puls, Ruhezeit unter dem Takt");
        string stoneText = (string)F(stone, "Text");
        Ok(stoneText.Contains("first hit") && stoneText.Contains("one at a time") && stoneText.Contains("in turn") && stoneText.Contains("nearest enemy"),
           "Runestone-Text sagt, wann der Stein gestellt wird (erster eigener Treffer, einer zur Zeit) und wie er ausloest (reihum, naechster Gegner)");
        Ok(((string)F(snare, "Text")).Contains("bosses are only slowed") && ((string)F(pole, "Text")).Contains("One at a time"), "Texte: Bosse nur verlangsamt (Falle), eine zur Zeit (Neidstange)");

        // ------------------------------------------------------------ 2) reine Rechnungen
        Func<long, long, bool, bool, int> fate = (now, until, owner, mine) => (int)Call("TotemFate", now, until, owner, mine);
        long grace = (long)SF("TotemGraceMs");
        Ok(fate(1000, 5000, true, true) == 0 && fate(1000, 5000, false, false) == 0, "TotemFate: vor Ablauf bleibt es stehen (Werfer und Mitspieler)");
        Ok(fate(5001, 5000, true, true) == 1, "TotemFate: nach Ablauf baut der Besitzer ab");
        Ok(fate(5001, 5000, false, false) == 0 && fate(5000 + grace, 5000, false, false) == 0 && fate(5001 + grace, 5000, false, false) == 2,
           "TotemFate: Mitspieler erst nach der Karenz (" + grace + " ms): Besitz nehmen und abbauen (Werfer weg oder haengt)");
        Ok(fate(1000, 5000, true, false) == 1 && fate(1000, 0, true, false) == 1, "TotemFate: Besitzer, der es nicht selbst gestellt hat, baut sofort ab");
        Ok(fate(999999, 0, true, true) == 0 && fate(999999, 0, false, false) == 0, "TotemFate: Zeit 0 (noch nicht angekommen) heisst warten");
        Ok((long)SF("TotemSlackMs") > 0 && (long)SF("TotemSlackMs") < grace, "Das Objekt lebt etwas laenger als die Wirkung (Diagnose beim Werfer), kuerzer als die Karenz");
        Ok(Near(Fl("PoleDamage", 1f, 10f, 20f, 30f, 4f, 5f, 6f, 7f, 8f), 91f) && Fl("PoleDamage", 0f, -5f, 0f, 12f, 0f, 0f, 0f, 0f, 0f) == 12f && Fl("PoleDamage", 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f) == 0f,
           "PoleDamage: Summe der Kampf-Schadensarten, nichts Negatives");
        Ok(p.GetMethod("PoleDamage", S).GetParameters().Length == 9 && !p.GetMethod("PoleDamage", S).GetParameters().Any(x => x.Name == "chop" || x.Name == "pickaxe"),
           "PoleDamage: ohne Holz- und Spitzhacken-Schaden (Troll-Hiebe zaehlen nicht doppelt)");
        Ok(Near(Fl("PoleLife", 0.5f, 200f), 100f) && Near(Fl("PoleLife", 0.7f, 250f), 175f) && Fl("PoleLife", 0f, 200f) == 1f && Fl("PoleLife", -1f, 200f) == 1f,
           "PoleLife: Anteil x maximales Leben des Werfers, mindestens 1");
        float bossSlow = (float)SF("SnareBossSlow"), rootSlow = (float)SF("SnareRootSlow");
        Ok(Fl("SnareSlow", false, true) == 0f && Fl("SnareSlow", true, true) == bossSlow && Fl("SnareSlow", true, false) == bossSlow && Fl("SnareSlow", false, false) == rootSlow &&
           bossSlow > 0.2f && bossSlow < 1f && rootSlow > 0f && rootSlow < bossSlow,
           "SnareSlow: Gegner ueber PoVs Immobilize (0), Bosse immer nur verlangsamt (" + bossSlow + "), ohne Immobilize Ersatz (" + rootSlow + ")");
        Ok(Near(Fl("RuneFactor", 0.3f), 0.7f) && Near(Fl("RuneFactor", 0.24f), 0.76f) && Fl("RuneFactor", 0f) == 1f && Fl("RuneFactor", -1f) == 1f && Near(Fl("RuneFactor", 5f), 0.05f),
           "RuneFactor: less 30 % -> Faktor 0,7; nie mehr Schaden, nie ganz 0");
        Ok(Near(Fl("FitScale", 2f, 8f, 1f, 3.2f, true), 0.4f) && Near(Fl("FitScale", 4f, 1f, 2.6f, 1.3f, false), 0.325f) && Fl("FitScale", 0f, 0f, 0f, 3f, true) == 1f &&
           Fl("FitScale", 1f, 1f, 1f, 0f, true) == 1f && Fl("FitScale", 1f, 1000f, 1f, 1f, true) == 0.02f,
           "FitScale: Hoehe (Stange, Stein) bzw. groesste Breite (Falle) auf das Zielmass, in Grenzen");
        var step = new object[] { 10f, 0f, 0f, 0f, 2f, 0f, 0f };
        Call("StepToward", step);
        bool stepOk = Near((float)step[5], 8f) && Near((float)step[6], 0f);
        step = new object[] { 10f, 0f, 8f, 0f, 5f, 0f, 0f };
        Call("StepToward", step);
        stepOk = stepOk && Near((float)step[5], 9f);
        step = new object[] { 3f, 4f, 3f, 4f, 5f, 0f, 0f };
        Call("StepToward", step);
        stepOk = stepOk && Near((float)step[5], 3f) && Near((float)step[6], 4f);
        Ok(stepOk, "StepToward: ein Stueck vom Ziel zum Werfer, hoechstens den halben Weg, am selben Platz nichts");
        Ok(Near(Fl("YawTo", 0f, 0f, 0f, 5f), 0f) && Near(Fl("YawTo", 0f, 0f, 5f, 0f), 90f) && Near(Fl("YawTo", 0f, 0f, -5f, 0f), -90f) && Near(Math.Abs(Fl("YawTo", 0f, 0f, 0f, -5f)), 180f) &&
           Fl("YawTo", 1f, 1f, 1f, 1f) == 0f, "YawTo: Blick zum Werfer in Grad um die Hochachse (0 = +z)");
        var prefabs = (string[])SF("TotemPrefabs"); var looks = (string[][])SF("TotemLooks");
        Ok(prefabs.Length == 3 && prefabs.Distinct().Count() == 3 && prefabs.All(x => x.StartsWith("Senf_")) && looks.Length == 3 && looks.All(l => l.Length >= 2) &&
           looks[1][0] == "goblin_totempole" && looks[2][0] == "PT_BlueRunestone",
           "drei eigene Prefabs (" + string.Join(", ", prefabs) + "), je Optik eine Vorlage und ein Ersatz (Stange: goblin_totempole, Stein: PT_BlueRunestone)");

        // ------------------------------------------------------------ 3) PoV-IL 7.2.x und Valheim-IL
        var pm = ModuleDefinition.ReadModule(dll);
        var pt = pm.GetType(Plugin);
        Func<string, MethodDefinition> M = n => pt.Methods.FirstOrDefault(x => x.Name == n);
        Func<MethodDefinition, string> Sig = md => md == null ? "FEHLT" : md.ReturnType.Name + " " + md.Name + "(" + string.Join(", ", md.Parameters.Select(x => x.ParameterType.Name + " " + x.Name)) + ")";
        int stands = 0;
        foreach (string pov in povs)
        {
            if (!(pov.Contains("7.2.") || pov.Contains("7.3.") || pov.Contains("7.4.") || pov.Contains("7.5.") || pov.Contains("pov750"))) continue;
            stands++;
            var m = ModuleDefinition.ReadModule(pov);
            string v = "PoV " + ((pov.Contains("7.5.") || pov.Contains("pov750")) ? "7.5.0" : pov.Contains("7.4.0") ? "7.4.0" : pov.Contains("7.3.0") ? "7.3.0" : pov.Contains("7.2.1") ? "7.2.1" : "7.2.x");
            Func<string, TypeDefinition> T = n => m.GetTypes().FirstOrDefault(x => x.FullName == n);
            Func<string, string, MethodDefinition> PM = (t, n) => { var td = T(t); return td != null ? td.Methods.FirstOrDefault(x => x.Name == n) : null; };
            Func<TypeDefinition, string, long> EV = (td, n) => { var f = td != null ? td.Fields.FirstOrDefault(x => x.Name == n) : null; return f != null && f.HasConstant ? Convert.ToInt64(f.Constant) : -1; };
            Func<string, string, FieldDefinition> PF = (t, n) => { var td = T(t); return td != null ? td.Fields.FirstOrDefault(x => x.Name == n) : null; };

            var immob = PM("PassiveTree.Immobilize", "Apply");
            Ok(immob != null && immob.IsStatic && immob.Parameters.Count == 3 && immob.Parameters[0].ParameterType.Name == "Character" && immob.Parameters[1].ParameterType.Name == "Player" &&
               immob.Parameters[2].ParameterType.Name == "Single", v + ": Immobilize." + Sig(immob) + " (Festhalten der Falle)");
            var wound = PM("PassiveTree.Combat", "OpenWound");
            Ok(wound != null && wound.IsStatic && wound.Parameters.Count == 3 && wound.Parameters[0].ParameterType.Name == "Character" && wound.Parameters[1].ParameterType.Name == "Single" &&
               wound.Parameters[2].ParameterType.Name == "Player" && Has(wound, "DamagingAilments::Prepare"), v + ": Combat." + Sig(wound) + " (Blutung ueber PoVs Ailments)");
            var slow = T("PassiveTree.Gems.Curses/Slow");
            // 2.4.4: PoV 7.5.0 hat die Patches Curses/Slow, AnimIdle und AnimSwing entfernt; Flueche bremsen dort ueber Curses.TimeSlow(Character)
            // die ganze Aktionsgeschwindigkeit. GE bindet keines davon; der eigene Tempo-Faktor haengt selbst an Valheims SEMan.
            var timeSlow = PM("PassiveTree.Gems.Curses", "TimeSlow");
            if (slow != null || timeSlow == null)
                Ok(slow != null && slow.CustomAttributes.Any(c => c.ConstructorArguments.Any(x => (x.Value as string) == "ApplyStatusEffectSpeedMods")),
                   v + ": PoVs eigene Verlangsamung (Curses/Slow) haengt an SEMan.ApplyStatusEffectSpeedMods, wie unser Tempo-Faktor fuer Bosse");
            else
                Ok(timeSlow.IsStatic && timeSlow.Parameters.Count == 1 && timeSlow.Parameters[0].ParameterType.Name == "Character" && timeSlow.ReturnType.Name == "Single",
                   v + ": PoVs Fluch-Verlangsamung laeuft ueber Curses." + Sig(timeSlow) + " (ganze Aktionsgeschwindigkeit); der Patch Curses/Slow ist weg. Unser Tempo-Faktor fuer Bosse haengt selbst an Valheims SEMan.ApplyStatusEffectSpeedMods");
            var taunt = PM("PassiveTree.Provoke", "Taunt"); var provTarget = T("PassiveTree.Provoke/Target"); var press = PM("PassiveTree.Gems.InfernalCry", "Press");
            var provPre = provTarget != null ? provTarget.Methods.FirstOrDefault(x => x.Name == "Prefix") : null;
            Ok(taunt != null && taunt.Parameters.Count == 3 && taunt.Parameters[1].ParameterType.Name == "Player" && provPre != null && provPre.ReturnType.Name == "Void" &&
               Has(provPre, "MonsterAI::m_targetCreature") && Has(provPre, "MonsterAI::m_targetStatic") && Has(provPre, "MonsterAI::m_updateTargetTimer") && Has(provPre, "SetAlerted") &&
               provTarget.CustomAttributes.Any(c => c.ConstructorArguments.Any(x => (x.Value as string) == "UpdateTarget")),
               v + ": Provoke." + Sig(taunt) + " braucht einen Spieler als Provokateur; Provoke/Target setzt an MonsterAI.UpdateTarget dieselben Felder wie unser Prefix");
            Ok(press != null && Has(press, "Provoke::Taunt") && !Has(press, "IsBoss") && !Has(taunt, "IsBoss"), v + ": Infernal Cry provoziert ohne Ausnahme fuer Bosse (Neidstange nimmt Bosse auch nicht aus)");
            var fire = PM("PassiveTree.Gems.GemRuntime", "Fire"); var run = PM("PassiveTree.Gems.GemRuntime", "Run");
            Ok(fire != null && fire.IsStatic && fire.Parameters.Count == 1 && fire.Parameters[0].ParameterType.Name == "GemEvent" && run != null && run.IsStatic && run.Parameters.Count == 3 &&
               run.Parameters[0].Name == "e" && run.Parameters[0].ParameterType.Name == "Node" && run.Parameters[1].Name == "ev" && run.Parameters[1].ParameterType.Name == "GemEvent",
               v + ": GemRuntime." + Sig(fire) + " und " + Sig(run) + " (Parameternamen e, ev fuer RuneRunPrefix)");
            var evFields = new[] { "Kind", "Custom", "Target", "Pos", "Weapon", "Boss", "Action" };
            var noField = evFields.Where(n => PF("PassiveTree.Gems.GemEvent", n) == null).ToList();
            Ok(noField.Count == 0 && PF("PassiveTree.Gems.GemEvent", "Custom").FieldType.Name == "String" && PF("PassiveTree.Gems.GemEvent", "Target").FieldType.Name == "Character" &&
               !T("PassiveTree.Gems.GemEvent").Fields.Any(x => x.Name == "Origin" || x.Name == "From"),
               v + ": GemEvent hat " + string.Join(", ", evFields) + " und kein Feld fuer den Ursprung" + (noField.Count > 0 ? " (fehlt " + string.Join(",", noField) + ")" : ""));
            var te = T("PassiveTree.Gems.TriggerEvent"); var ctx = T("PassiveTree.Gems.Ctx");
            Ok(EV(te, "Custom") == 7 && EV(ctx, "Target") == 1 && EV(ctx, "Position") == 2 && EV(ctx, "Weapon") == 4, v + ": TriggerEvent.Custom 7, Ctx Target 1, Position 2, Weapon 4");
            // "von seinem Platz aus": ausgeloeste Zauber starten am Mittelpunkt des Spielers
            int fromCenter = 0;
            foreach (string t in new[] { "PassiveTree.Gems.SpellGems", "PassiveTree.Gems.NewSpells", "PassiveTree.Gems.DropSpells" })
            {
                var td = T(t);
                var r = td != null ? td.Methods.FirstOrDefault(x => x.Name == "Run" && x.Parameters.Count >= 4 && x.Parameters[3].ParameterType.Name == "Boolean") : null;
                if (r != null && Has(r, "Character::GetCenterPoint") && Has(r, "SpellGems::Tip(Player)")) fromCenter++;
            }
            Ok(fromCenter == 3, v + ": SpellGems.Run, NewSpells.Run, DropSpells.Run nehmen ausgeloest den Mittelpunkt des Spielers als Ursprung (" + fromCenter + "/3; Tip nur von Hand)");
            var spellRun = T("PassiveTree.Gems.SpellGems") != null ? T("PassiveTree.Gems.SpellGems").Methods.FirstOrDefault(x => x.Name == "Run" && x.Parameters.Count == 4) : null;
            var castPost = PM("PassiveTree.Gems.SpellGems/Cast", "Postfix");
            Ok(spellRun != null && spellRun.Parameters[0].Name == "e" && spellRun.Parameters[0].ParameterType.Name == "Node" && spellRun.Parameters[3].Name == "triggered" &&
               spellRun.Parameters[3].ParameterType.Name == "Boolean" && castPost != null && Has(castPost, "SpellGems::Run(") && !Has(castPost, "GemRuntime::Run(") && Has(run, "SpellGems::Run("),
               v + ": SpellGems." + Sig(spellRun) + "; Zauber von Hand rufen es direkt (SpellGems/Cast), ausgeloeste ueber GemRuntime.Run (Parameternamen e, triggered fuer RuneHandPrefix)");
            var periodic = PM("PassiveTree.Gems.GemHits", "DealPeriodic"); var deal = PM("PassiveTree.Gems.GemHits", "Deal");
            Ok(periodic != null && periodic.Parameters.Count == 5 && periodic.Parameters[2].Name == "d" && periodic.Parameters[2].ParameterType.Name == "DamageTypes" &&
               periodic.Parameters[4].Name == "e" && periodic.Parameters[4].ParameterType.Name == "Node", v + ": GemHits." + Sig(periodic) + " (Parameternamen d, e fuer RunePeriodicPrefix)");
            Ok(deal != null && deal.Parameters.Count == 7 && deal.Parameters[0].ParameterType.Name == "Character" && deal.Parameters[4].ParameterType.Name == "Node", v + ": GemHits." + Sig(deal));
            var gemOf = PM("PassiveTree.CriticalHits", "GemOf"); var nodeOf = PM("PassiveTree.Gems.GemScope", "NodeOf"); var isDirect = PM("PassiveTree.HitKinds", "IsDirect");
            var echo = PM("PassiveTree.Combat/Echo", "Is");
            Ok(gemOf != null && nodeOf != null && nodeOf.ReturnType.Name == "Node" && isDirect != null && isDirect.ReturnType.Name == "Boolean" && echo != null && echo.Parameters.Count == 1,
               v + ": Knoten eines Treffers (CriticalHits.GemOf, GemScope.NodeOf), HitKinds.IsDirect, Combat/Echo.Is");
            var value = PM("PassiveTree.Gems.GemCatalog", "Value"); var soften = T("PassiveTree.Gems.GemCatalog").Methods.FirstOrDefault(x => x.Name == "Soften" && x.Parameters.Count == 2);
            var draw = PF("PassiveTree.Gems.GemDef", "Drawbacks"); var fix = PF("PassiveTree.Gems.GemDef", "Fixed");
            Ok(draw != null && draw.FieldType.FullName.Contains("HashSet") && draw.FieldType.FullName.Contains("System.String") && fix != null && Seq(value, "GemDef::Drawbacks", "GemCatalog::Soften", 8) &&
               soften != null && Has(soften, "ldc.r4 0,05") | Has(soften, "ldc.r4 0.05"),
               v + ": GemDef.Drawbacks (HashSet<string>) -> GemCatalog.Value macht den Wert mit dem Rang kleiner (Soften, 5 % je Rang ueber 1): {less} des Runensteins");
            var cat = T("PassiveTree.Gems.GemCatalog");
            Ok(cat != null && !HasStr(cat, "hold") && !HasStr(cat, "trigger") && HasStr(cat, "duration") && HasStr(cat, "every") && HasStr(cat, "radius") && HasStr(cat, "limit"),
               v + ": PoVs Katalog kennt keine Werte \"hold\" und \"trigger\" (unser rankFree-Zusatz trifft nur die Falle); duration, every, radius, limit sind bei PoV rankFree-Namen");
            var tag = T("PassiveTree.Gems.Tag");
            Ok(EV(tag, "Damage") == damage && EV(tag, "Hit") == hit && EV(tag, "Area") == area && EV(tag, "Duration") == duration && EV(tag, "Physical") == physical && EV(tag, "Construct") == construct,
               v + ": Tag-Werte Damage, Hit, Area, Duration, Physical, Construct");
            var prefab = PM("PassiveTree.Content", "Prefab");
            Ok(prefab != null && prefab.IsStatic && prefab.Parameters.Count == 1 && prefab.Parameters[0].ParameterType.Name == "GameObject", v + ": Content." + Sig(prefab) + " (eigene Prefabs anmelden)");
            Ok(HasStr(T("PassiveTree.BlueStonePrefabs"), "PT_BlueRunestone") && Has(PM("PassiveTree.BlueStonePrefabs", "RegisterRunestone"), "ZNetScene::GetPrefab") &&
               m.GetTypes().Any(t => HasStr(t, "goblin_totempole")),
               v + ": PoV meldet seinen Runenstein als ZNetScene-Prefab PT_BlueRunestone an; goblin_totempole nutzt PoV selbst als Totem-Vorlage");
            var cue = T("PassiveTree.WaveFx/Cue");
            var cues = new Dictionary<string, long> { { "SlamImpact", 4 }, { "SporeBorn", 7 }, { "GemCurse", 39 }, { "GemEcho", 41 }, { "CryRoar", 109 } };
            var wrong = cues.Where(c => EV(cue, c.Key) != c.Value).Select(c => c.Key).ToList();
            Ok(wrong.Count == 0, v + ": WaveFx.Cue-Zahlen der genutzten Effekte" + (wrong.Count > 0 ? " (anders: " + string.Join(",", wrong) + ")" : ""));
            var scheme = T("PassiveTree.Gems.Node");
            Ok(scheme != null && scheme.Fields.Any(x => x.Name == "Effects") && scheme.Fields.Any(x => x.Name == "State"), v + ": Node.Effects und Node.State (arbeitender Runestone-Knoten mit Zauber daneben)");
        }
        Ok(stands > 0 || povs.Count == 0 || !povs.Any(x => (x.Contains("7.2.") || x.Contains("7.3.") || x.Contains("7.4.") || x.Contains("7.5.") || x.Contains("pov750"))), "PoV 7.2.x geprueft (" + stands + " Stand/Staende; aeltere PoV-Fassungen sind kein Ziel von 2.3)");
        Ok(povs.All(x => x.Contains("7.0.") || x.Contains("7.1.") || x.Contains("server-pov7") || x.Contains("7.2.") || x.Contains("7.3.") || x.Contains("7.4.") || x.Contains("7.5.") || x.Contains("pov750")), "jede uebergebene PoV-Fassung am Pfad erkannt (2.4.4: eine unbekannte Fassung wird nicht still ausgelassen)");

        string managed = dirs.Select(d => Path.Combine(d, "assembly_valheim.dll")).FirstOrDefault(File.Exists);
        Ok(managed != null, "assembly_valheim.dll gefunden");
        if (managed != null)
        {
            var vm = ModuleDefinition.ReadModule(managed);
            Func<string, string, FieldDefinition> VF = (t, n) => { var td = vm.GetType(t); return td != null ? td.Fields.FirstOrDefault(x => x.Name == n) : null; };
            Func<string, string, MethodDefinition> VM = (t, n) => { var td = vm.GetType(t); return td != null ? td.Methods.FirstOrDefault(x => x.Name == n) : null; };
            var upd = VM("MonsterAI", "UpdateTarget");
            Ok(upd != null && upd.Parameters.Count == 4 && VF("MonsterAI", "m_targetCreature") != null && VF("MonsterAI", "m_targetCreature").FieldType.Name == "Character" &&
               VF("MonsterAI", "m_targetStatic") != null && VF("MonsterAI", "m_targetStatic").FieldType.Name == "StaticTarget" && VF("MonsterAI", "m_updateTargetTimer") != null &&
               VF("MonsterAI", "m_updateTargetTimer").FieldType.Name == "Single" && VF("BaseAI", "m_character") != null && VF("BaseAI", "m_character").FieldType.Name == "Character",
               "Valheim: MonsterAI." + Sig(upd) + " mit m_targetCreature, m_targetStatic, m_updateTargetTimer, BaseAI.m_character (___Felder des Prefix)");
            var alert = vm.GetType("MonsterAI").Methods.FirstOrDefault(x => x.Name == "SetAlerted" && x.Parameters.Count == 1);
            Ok(alert != null && alert.Parameters[0].ParameterType.Name == "Boolean" && VM("BaseAI", "IsAlerted") != null && VM("BaseAI", "IsAlerted").IsPublic &&
               Has(upd, "MonsterAI::m_updateTargetTimer") && Has(upd, "BaseAI::FindEnemy"), "Valheim: MonsterAI.SetAlerted(bool), BaseAI.IsAlerted; die eigene Zielsuche laeuft nur, wenn der Timer abgelaufen ist");
            var ai = VM("MonsterAI", "UpdateAI");
            Ok(ai != null && Has(ai, "MonsterAI::m_targetStatic") && Has(ai, "StaticTarget::FindClosestPoint") && Has(ai, "DoAttack"),
               "Valheim: MonsterAI.UpdateAI greift ein statisches Ziel von selbst an (FindClosestPoint, DoAttack)");
            Ok(VF("StaticTarget", "m_primaryTarget") != null && VF("StaticTarget", "m_randomTarget") != null && VM("StaticTarget", "GetCenter") != null && VM("StaticTarget", "FindClosestPoint") != null,
               "Valheim: StaticTarget.m_primaryTarget/m_randomTarget (beide aus: die KI waehlt die Stange nie von selbst), GetCenter, FindClosestPoint");
            var speed = VM("SEMan", "ApplyStatusEffectSpeedMods");
            Ok(speed != null && speed.Parameters.Count >= 1 && speed.Parameters[0].Name == "speed" && speed.Parameters[0].ParameterType.IsByReference && VF("SEMan", "m_character") != null &&
               VF("SEMan", "m_character").FieldType.Name == "Character", "Valheim: SEMan." + Sig(speed) + " und SEMan.m_character (SnareSlowPostfix)");
            var center = VM("Character", "GetCenterPoint"); var dmg = vm.GetType("Character").Methods.FirstOrDefault(x => x.Name == "Damage" && x.Parameters.Count == 1);
            Ok(center != null && center.Parameters.Count == 0 && center.ReturnType.Name == "Vector3" && !vm.GetType("Player").Methods.Any(x => x.Name == "GetCenterPoint") &&
               !vm.GetType("Humanoid").Methods.Any(x => x.Name == "GetCenterPoint") && dmg != null && dmg.Parameters[0].Name == "hit",
               "Valheim: Character.GetCenterPoint() (nur dort, kein Ueberschreiben bei Player/Humanoid), Character.Damage(HitData hit)");
            Ok(center != null && center.Body.CodeSize >= 20 && ((int)center.ImplAttributes & 256) == 0,
               "Valheim: Character.GetCenterPoint hat " + (center != null ? center.Body.CodeSize : 0) + " Byte IL (Mono bettet nur unter 20 ein): der spaet eingehaengte Postfix erreicht alle Aufrufer");
            var ides = vm.GetType("IDestructible"); var hov = vm.GetType("Hoverable"); var dtype = vm.GetType("DestructibleType");
            Ok(ides != null && ides.IsInterface && ides.Methods.Select(x => x.Name).OrderBy(x => x).SequenceEqual(new[] { "Damage", "GetDestructibleType" }) && dtype != null &&
               dtype.Fields.Any(x => x.Name == "Default"), "Valheim: IDestructible hat genau Damage(HitData) und GetDestructibleType(); DestructibleType.Default");
            Ok(hov != null && hov.IsInterface && hov.Methods.Select(x => x.Name).OrderBy(x => x).SequenceEqual(new[] { "GetHoverName", "GetHoverOffset", "GetHoverText" }),
               "Valheim: Hoverable hat genau GetHoverText, GetHoverName, GetHoverOffset (" + (hov != null ? string.Join(",", hov.Methods.Select(x => x.Name)) : "fehlt") + ")");
            var nv = vm.GetType("ZNetView");
            Ok(VF("ZNetView", "m_persistent") != null && VF("ZNetView", "m_distant") != null && VF("ZNetView", "m_type") != null && nv.Methods.Any(x => x.Name == "Register" && x.GenericParameters.Count == 1) &&
               nv.Methods.Any(x => x.Name == "InvokeRPC" && x.Parameters.Count == 2 && x.Parameters[0].ParameterType.Name == "String") && VM("ZNetView", "ClaimOwnership") != null &&
               VM("ZNetView", "Destroy") != null && VM("ZNetView", "IsOwner") != null && VM("ZNetView", "IsValid") != null,
               "Valheim: ZNetView (m_persistent, m_distant, m_type, Register<T>, InvokeRPC(string, object[]), ClaimOwnership, Destroy, IsOwner, IsValid)");
            var orphan = VM("ZDOMan", "RemoveOrphanNonPersistentZDOS"); var remove = VM("ZNetScene", "RemoveObjects"); var peerGone = VM("ZDOMan", "RemovePeer");
            Ok(orphan != null && Has(orphan, "ZDO::get_Persistent") && Has(orphan, "ZDOMan::DestroyZDO") && peerGone != null && Has(peerGone, "RemoveOrphanNonPersistentZDOS") &&
               remove != null && Has(remove, "ZDO::get_Persistent") && Has(remove, "ZDOMan::DestroyZDO"),
               "Valheim: nicht persistente ZDOs verschwinden, wenn ihr Besitzer geht (RemovePeer -> RemoveOrphanNonPersistentZDOS) oder das Gebiet verlaesst (RemoveObjects)");
            var zdo = vm.GetType("ZDO");
            Func<string, string, string, bool> ZM = (n, a, r) => zdo.Methods.Any(x => x.Name == n && x.Parameters.Count == 2 && x.Parameters[0].ParameterType.Name == "String" &&
                                                                                 x.Parameters[1].ParameterType.Name == a && x.ReturnType.Name == r);
            Ok(ZM("Set", "Int64", "Void") && ZM("Set", "Single", "Void") && ZM("GetLong", "Int64", "Int64") && ZM("GetFloat", "Single", "Single") && VM("ZNet", "GetTimeSeconds") != null &&
               VM("ZNet", "GetTimeSeconds").ReturnType.Name == "Double", "Valheim: ZDO.Set/GetLong/GetFloat ueber Namen, ZNet.GetTimeSeconds (double; Lebenszeit als long in Millisekunden)");
            Ok(VF("Trap", "m_visualArmed") != null && VF("Trap", "m_visualUnarmed") != null && VF("WearNTear", "m_new") != null && VF("WearNTear", "m_worn") != null &&
               VF("WearNTear", "m_broken") != null && VF("WearNTear", "m_wet") != null, "Valheim: Trap.m_visualArmed/m_visualUnarmed, WearNTear.m_new/m_worn/m_broken/m_wet (Fassungen der Vorlage)");
            var att = VM("HitData", "GetAttacker"); var dt = vm.GetType("HitData").NestedTypes.FirstOrDefault(x => x.Name == "DamageTypes");
            var kinds = new[] { "m_damage", "m_blunt", "m_slash", "m_pierce", "m_fire", "m_frost", "m_lightning", "m_poison", "m_spirit" };
            Ok(att != null && att.ReturnType.Name == "Character" && dt != null && kinds.All(k => dt.Fields.Any(x => x.Name == k)) && dt.Methods.Any(x => x.Name == "Modify" && x.Parameters.Count == 1),
               "Valheim: HitData.GetAttacker, DamageTypes mit den neun Kampf-Schadensarten und Modify(float)");
            var rr = vm.GetType("ZRoutedRpc");
            Ok(rr != null && rr.Methods.Any(x => x.Name == "Register" && x.GenericParameters.Count == 3) && rr.Methods.Any(x => x.Name == "InvokeRoutedRPC" && x.Parameters.Count == 3),
               "Valheim: ZRoutedRpc.Register<T, U, V> und InvokeRoutedRPC(long, string, object[]) (Tempo-Faktor zum Besitzer des Gegners)");
            Ok(VM("Character", "IsBoss") != null && VM("Character", "GetRadius") != null && VM("Character", "IsTamed") != null && VM("BaseAI", "IsEnemy") != null,
               "Valheim: Character.IsBoss, GetRadius, IsTamed, BaseAI.IsEnemy");
        }

        // ------------------------------------------------------------ 4) Einbau
        Ok(Has(M("InitEffects"), "InitGems23D") && Has(M("InitGems23D"), "BindGems23D") && M("InitGems23D").Body.ExceptionHandlers.Count > 0 && Has(M("Gems23Tick"), "Gems23DTick") && Has(M("Update"), "Gems23Tick"),
           "InitGems23D aus InitEffects (faengt Fehler ab, bindet in BindGems23D), Gems23DTick aus Gems23Tick (Update)");
        var runOwn = M("RunOwn");
        Ok(Has(runOwn, "::Gleipnir(") && Has(runOwn, "::NithingPole(") && Has(runOwn, "Tier23On"), "RunOwn: Gleipnir Snare und Nithing Pole hinter dem Stufenschalter");
        Ok(HasIn(pt, "RegisterPackDefs", "ldstr hold") && HasIn(pt, "RegisterPackDefs", "ldstr trigger"), "rankFree: hold und trigger wachsen nicht mit dem Rang");
        Ok(Has(M("MakeTriggerDefs"), "TriggerSpec::Extras") && Has(M("MakeTriggerDefs"), "TriggerSpec::ExtraValues") && Has(M("MakeTriggerDefs"), "TriggerSpec::ExtraPcts"),
           "MakeTriggerDefs gibt die Zusatzwerte eines Triggers an PoVs GemDef (Runestone: duration, every, radius, less)");
        var init = M("BindGems23D");
        var patches = new[] { "TotemScenePostfix", "SnareSlowPostfix", "PoleTargetPrefix", "Rune23Prefix", "RuneRunPrefix", "RuneHandPrefix", "StoneOriginPostfix", "RunePeriodicPrefix",
                              "RunePeriodicFinalizer" };
        var lost = patches.Where(n => M(n) == null || !HasIn(pt, n == "StoneOriginPostfix" ? "EnsureOriginPatch" : "BindGems23D", "ldstr " + n)).ToList();
        Ok(lost.Count == 0, "neun Patches eingehaengt" + (lost.Count > 0 ? " (fehlt " + string.Join(",", lost) + ")" : ""));
        Ok(!HasIn(pt, "BindGems23D", "ldstr StoneOriginPostfix") && Has(init, "d23Harmony") && Has(init, "mCenterPoint") && Has(M("PlaceStone"), "EnsureOriginPatch") &&
           Has(M("EnsureOriginPatch"), "originPatched") && Has(M("EnsureOriginPatch"), "mCenterPoint") && Seq(M("EnsureOriginPatch"), "originPatched", "ret", 8),
           "Der Postfix an Character.GetCenterPoint kommt erst mit dem ersten eigenen Runenstein (einmal); ohne das Gem bleibt die Funktion unveraendert");
        Ok(Seq(init, "ldstr Rune23Prefix", "ldc.i4 300", 6) && Seq(init, "ldstr RuneRunPrefix", "ldc.i4 800", 6),
           "Rune23Prefix mit Prioritaet 300 (nach PoVs Skalierung mit 400), RuneRunPrefix zuerst (800, vor RunPrefix, der PoVs Run fuer eigene Effekte auslaesst)");
        var targets = new[] { "ZNetScene|Awake", "SEMan|ApplyStatusEffectSpeedMods", "MonsterAI|UpdateTarget", "Character|Damage", "Character|GetCenterPoint" };
        var noTarget = targets.Where(t => !Has(init, "ldtoken " + t.Split('|')[0]) || !Has(init, "ldstr " + t.Split('|')[1])).ToList();
        Ok(noTarget.Count == 0 && Has(init, "mRun") && Has(init, "mDealPeriodic") && Has(init, "PassiveTree.Gems.SpellGems"), "Patch-Ziele: ZNetScene.Awake, SEMan.ApplyStatusEffectSpeedMods, " +
           "MonsterAI.UpdateTarget, Character.Damage, Character.GetCenterPoint, GemRuntime.Run, SpellGems.Run, GemHits.DealPeriodic" + (noTarget.Count > 0 ? " (fehlt " + string.Join(",", noTarget) + ")" : ""));
        var names = new Dictionary<string, string[]>
        {
            { "TotemScenePostfix", new[] { "__instance" } }, { "SnareSlowPostfix", new[] { "___m_character", "speed" } },
            { "PoleTargetPrefix", new[] { "__instance", "___m_character", "___m_targetCreature", "___m_targetStatic", "___m_updateTargetTimer" } },
            { "Rune23Prefix", new[] { "__instance", "hit" } }, { "RuneRunPrefix", new[] { "e", "ev" } }, { "RuneHandPrefix", new[] { "e", "triggered" } },
            { "StoneOriginPostfix", new[] { "__instance", "__result" } },
            { "RunePeriodicPrefix", new[] { "d", "e" } }, { "RunePeriodicFinalizer", new string[0] }
        };
        var badNames = names.Where(kv => M(kv.Key) == null || !M(kv.Key).Parameters.Select(x => x.Name).SequenceEqual(kv.Value)).Select(kv => kv.Key).ToList();
        Ok(badNames.Count == 0, "Parameternamen der Patches wie die Originale bzw. ___Feldnamen" + (badNames.Count > 0 ? " (anders: " + string.Join(",", badNames) + ")" : ""));
        Ok(M("PoleTargetPrefix").ReturnType.Name == "Void" && M("RuneRunPrefix").ReturnType.Name == "Void" && M("Rune23Prefix").ReturnType.Name == "Void" &&
           M("PoleTargetPrefix").Parameters.Skip(2).All(x => x.ParameterType.IsByReference) && M("SnareSlowPostfix").Parameters[1].ParameterType.IsByReference &&
           M("StoneOriginPostfix").Parameters[1].ParameterType.IsByReference && M("RunePeriodicPrefix").Parameters[0].ParameterType.IsByReference,
           "Prefixe lassen das Original immer laufen (void); geaenderte Werte gehen per ref (Ziel-Felder, Tempo, Mittelpunkt, Schaden ueber Zeit)");
        Ok(Has(init, "Content.Prefab") && Has(init, "mContentPrefab") && Has(init, "PassiveTree.Immobilize") && Has(init, "PassiveTree.Combat") && Has(init, "ldstr OpenWound") &&
           Has(init, "ldstr Apply") && Has(init, "SoftenLess") && Has(M("SoftenLess"), "ldstr Drawbacks") && Has(M("SoftenLess"), "ldstr less"),
           "InitGems23D bindet Immobilize.Apply und Combat.OpenWound, meldet fehlende Bindungen ueber failed und setzt less in GemDef.Drawbacks");
        Ok(Has(init, "PassiveTree.Gems.GemEvent") && !Has(init, "PoVGemLevelsPlugin::mFire"),
           "InitGems23D liest mFire nicht (InitTriggers laeuft erst nach InitEffects); es prueft nur, ob GemRuntime.Fire und die Felder des Ereignisses da sind");

        // Objekte: vernetzt, nicht persistent, nur Optik
        var totem = pm.GetType("Senfdeckel.PoVGemLevels.SenfTotem"); var hover = pm.GetType("Senfdeckel.PoVGemLevels.SenfTotemHover");
        Func<TypeDefinition, string, MethodDefinition> TM = (t, n) => t != null ? t.Methods.FirstOrDefault(x => x.Name == n) : null;
        Ok(totem != null && totem.Interfaces.Any(i => i.InterfaceType.Name == "IDestructible") && !totem.Interfaces.Any(i => i.InterfaceType.Name == "Hoverable") &&
           TM(totem, "Damage") != null && TM(totem, "GetDestructibleType") != null && totem.BaseType.Name == "MonoBehaviour" && totem.Fields.Any(x => x.Name == "Kind" && x.IsPublic),
           "SenfTotem: MonoBehaviour + IDestructible (ohne Hoverable), Kind als oeffentliches Feld am Prefab");
        Ok(hover != null && hover.Interfaces.Any(i => i.InterfaceType.Name == "Hoverable") && hover.Methods.Count(x => x.Name.StartsWith("GetHover")) == 3 &&
           Has(M("MakeTotemPrefab"), "AddTotemHover") && Has(M("AddTotemHover"), "SenfTotemHover") && !Has(M("MakeTotemPrefab"), "SenfTotemHover"),
           "SenfTotemHover: eigene Klasse fuer Hoverable, nur ueber AddTotemHover angehaengt (ein Ladefehler trifft nur den Hinweistext)");
        var make = M("MakeTotemPrefab");
        var adds = make.Body.Instructions.Select(i => i.Operand != null ? i.Operand.ToString() : "").Where(s => s.Contains("AddComponent<")).ToList();
        Ok(Has(make, "ZNetView::m_persistent") && Seq(make, "ldc.i4.0", "ZNetView::m_persistent", 2) && Has(make, "mContentPrefab") && Has(make, "summonShelf") &&
           adds.Count == 4 && adds.Any(s => s.Contains("<ZNetView>")) && adds.Any(s => s.Contains("CapsuleCollider")) && adds.Any(s => s.Contains("<StaticTarget>")) &&
           adds.Any(s => s.Contains("SenfTotem>")) && Has(make, "ldstr piece") && Seq(make, "ldc.i4.0", "StaticTarget::m_primaryTarget", 2) && Seq(make, "ldc.i4.0", "StaticTarget::m_randomTarget", 2),
           "MakeTotemPrefab: ZNetView nicht persistent, ueber PoVs Content.Prefab; nur die Neidstange mit Koerper (Schicht piece) und StaticTarget (kein Vorrang-/Zufallsziel); " +
           "sonst keine Komponenten (" + adds.Count + " AddComponent)");
        var copy = M("CopyLook");
        var copyAdds = copy.Body.Instructions.Select(i => i.Operand != null ? i.Operand.ToString() : "").Where(s => s.Contains("AddComponent<")).ToList();
        Ok(copyAdds.Count == 2 && copyAdds.Any(s => s.Contains("MeshFilter")) && copyAdds.Any(s => s.Contains("MeshRenderer")) && !Has(copy, "Object::Instantiate") &&
           Has(copy, "get_sharedMesh") && Has(copy, "get_sharedMaterials") && Has(copy, "LODGroup::GetLODs") && Has(copy, "Trap::m_visualUnarmed") && Has(copy, "WearNTear::m_broken") && Has(copy, "FitScale"),
           "CopyLook kopiert nur Meshes und Materialien (kein Instantiate der Vorlage: kein Bauteil, keine Falle, kein Loot), feinste LOD-Stufe, heile und gespannte Fassung, auf Mass");
        var d23 = pt.Methods.Where(x => new[] { "MakeTotemPrefab", "CopyLook", "SpawnTotem", "Gleipnir", "Snap", "NithingPole", "EndPole", "PlaceStone", "EndStone", "DestroyTotem" }.Contains(x.Name)).ToList();
        var drops = d23.Where(x => Has(x, "ItemDrop") || Has(x, "DropOnDestroyed") || Has(x, "CharacterDrop") || Has(x, "DropTable") || Has(x, "<Piece>")).Select(x => x.Name).ToList();
        Ok(d23.Count == 10 && drops.Count == 0, "nichts auf den Boden: kein ItemDrop, DropOnDestroyed, CharacterDrop, DropTable, Piece in den Bau- und Abbau-Funktionen" +
           (drops.Count > 0 ? " (in " + string.Join(",", drops) + ")" : ""));
        var upd2 = TM(totem, "Update");
        Ok(Has(upd2, "TotemFate") && Has(upd2, "ldstr senf.totem.until") && Has(upd2, "ZNet::GetTimeSeconds") && Has(upd2, "ZNetView::ClaimOwnership") && Has(upd2, "ZNetView::Destroy") &&
           Has(M("SpawnTotem"), "ldstr senf.totem.until") && Has(M("SpawnTotem"), "ldstr senf.totem.owner") && Has(M("SpawnTotem"), "SenfTotem::Mine") && Has(M("SpawnTotem"), "TotemClock"),
           "Lebenszeit am Objekt: SpawnTotem schreibt Ablauf und Werfer ins ZDO, SenfTotem.Update baut bei jedem Client nach TotemFate ab");
        Ok(Has(TM(totem, "Damage"), "HitData::GetAttacker") && Has(TM(totem, "Damage"), "IsPlayer") && Has(TM(totem, "Damage"), "IsTamed") && Has(TM(totem, "Damage"), "PoleDamage") &&
           Has(TM(totem, "Damage"), "ZNetView::InvokeRPC") && Has(TM(totem, "RPC_Hit"), "ZNetView::IsOwner") && Has(TM(totem, "RPC_Hit"), "PoleHit") && Has(M("PoleHit"), "EndPole"),
           "Neidstange: nur Treffer von Gegnern zaehlen (beim Besitzer des Angreifers), der Schaden geht per RPC an den Werfer, bei 0 Leben faellt sie");

        // Wirkung beim Werfer
        Ok(new[] { "SnareTick", "PoleTick", "StoneTick" }.All(n => Has(M(n), "Player::m_localPlayer") && Has(M(n), "ReferenceEquals") && Has(M(n), "Tier23On")) && Has(M("Rune23Prefix"), "Tier23On") &&
           Has(M("Gems23DTick"), "Player::m_localPlayer") && Has(M("Gems23DTick"), "DestroyTotem"),
           "Wirkung nur beim Werfer (eigener Spieler) und hinter dem Stufenschalter; ist der Spieler weg oder tot, wird alles abgebaut");
        Ok(Has(M("Gleipnir"), "WeaponBase") && Has(M("Gleipnir"), "FxNow") && Has(M("Gleipnir"), "DamageTypes::m_pierce") && Has(M("Gleipnir"), "::Heart(") && Has(M("Gleipnir"), "EndSnare") &&
           Has(M("Gleipnir"), "ldstr limit") && Has(M("Gleipnir"), "ldstr trigger") && Has(M("Gleipnir"), "ldstr hold") && Has(M("SnareTick"), "TouchingFoe"),
           "Gleipnir Snare: Stichschaden aus dem Waffen-Grundschaden (share ueber FxNow), hoechstens limit (aelteste weicht), Ausloeser misst bis zum Koerper");
        var snap = M("Snap");
        Ok(Has(snap, "mDeal") && Has(snap, "mOpenWound") && Has(snap, "mImmobilize") && Has(snap, "IsBoss") && Has(snap, "SnareSlow") && Has(snap, "SendSlow") && Has(snap, "SetTotemUntil") &&
           !Has(snap, "Character::Damage("), "Zuschnappen: GemHits.Deal, Blutung (Combat.OpenWound), Festhalten (Immobilize.Apply) bzw. Bosse verlangsamt; kein direktes Damage");
        Ok(Has(M("SendSlow"), "IsOwner") && Has(M("SendSlow"), "InvokeRoutedRPC") && Has(M("OnSnareSlow"), "IsPlayerFoe") && Has(M("OnSnareSlow"), "IsOwner") && Has(M("SetSlow"), "Clamp") &&
           Has(M("Gems23DTick"), "EnsureRpc23D") && Has(M("EnsureRpc23D"), "ldstr senfdeckel_GemSnare") && Has(M("SnareSlowPostfix"), "slowCount"),
           "Tempo-Faktor: beim Besitzer des Gegners (RPC senfdeckel_GemSnare, bei jedem Client angemeldet), nie fuer Spieler oder Zahme, in Grenzen");
        Ok(Has(M("NithingPole"), "::Radius(") && Has(M("NithingPole"), "FxNow") && Has(M("NithingPole"), "ldstr life") && Has(M("NithingPole"), "GetMaxHealth") && Has(M("NithingPole"), "PoleLife") &&
           Has(M("NithingPole"), "EndPole") && Has(M("NithingPole"), "ldstr senf.totem.radius"),
           "Nithing Pole: Leben = life x maximales Leben des Werfers, Umkreis mit Flaeche (Radius), eine zur Zeit, Umkreis im ZDO fuer alle Clients");
        var ptp = M("PoleTargetPrefix");
        Ok(Has(ptp, "PoleNear") && Has(ptp, "::Foe(") && Has(ptp, "SenfTotem::Target") && Has(ptp, "mSetAlerted") && Has(ptp, "ldc.r4 0,5") | Has(ptp, "ldc.r4 0.5") && !Has(ptp, "IsBoss") &&
           Has(M("PoleNear"), "SenfTotem::Radius") && Has(M("TotemAwake"), "poles") && Has(M("TotemGone"), "poles") && Seq(ptp, "poleCount", "ret", 8),
           "PoleTargetPrefix: Gegner im Umkreis bekommen die Stange als statisches Ziel (Timer mindestens 0,5 s, alarmiert), Bosse nicht ausgenommen; Liste der Stangen bei jedem Client");
        Ok(Has(M("Rune23Prefix"), "gems22Pending") && Has(M("Rune23Prefix"), "OwnDirectHit") && Has(M("Rune23Prefix"), "inCopy23") && Has(M("Rune23Prefix"), "BaseAI::IsEnemy") &&
           !Has(M("Rune23Prefix"), "Character::Damage(") && !Has(M("Rune23Prefix"), "::Instantiate") && Has(M("OwnDirectHit"), "mEchoIs") && Has(M("OwnDirectHit"), "mIsDirectHit"),
           "Runestone: der erste eigene direkte Treffer (kein Nachschlag, kein Schaden ueber Zeit) stellt den Stein im naechsten Update, nichts im Treffer selbst");
        Ok(Has(M("PlaceStone"), "FindRuneNode") && Has(M("PlaceStone"), "SpawnTotem") && Has(M("PlaceStone"), "Beside") && Has(M("FindRuneNode"), "fNodeEffects") && Has(M("FindRuneNode"), "mOverCap") &&
           Has(M("FindRuneNode"), "fNodeState") && Has(M("Rune23Prefix"), "G23DRt::stone"),
           "Runestone: nur mit arbeitendem Gem und Zauber daneben, neben dem Ziel, einer zur Zeit");
        var st = M("StoneTick");
        Ok(Has(st, "NearestFoe") && Has(st, "NewEvent") && Has(st, "ldc.i4.s 115") && Has(st, "mFire") && Has(st, "fEvTarget") && Has(st, "fEvAction") && Has(st, "runeCasting") && Has(st, "EndStone") &&
           st.Body.ExceptionHandlers.Any(h => h.HandlerType == Mono.Cecil.Cil.ExceptionHandlerType.Finally),
           "Runestone-Puls: naechster Gegner im Umkreis als Ziel, Ereignis 115 an GemRuntime.Fire, Ursprung und Abzug nur waehrend dieses Aufrufs (finally)");
        var org = M("StoneOriginPostfix");
        Ok(Has(org, "runeCasting") && Has(org, "Time::get_frameCount") && Has(org, "originFor") && Has(org, "ReferenceEquals") && Seq(org, "runeCasting", "ret", 3),
           "StoneOriginPostfix: nur waehrend der Stein ausloest, nur im selben Frame, nur fuer den eigenen Spieler; sonst sofort zurueck");
        Ok(Has(M("RuneRunPrefix"), "fEvCustom") && Has(M("RuneRunPrefix"), "ldstr senf-runestone") && Has(M("RuneRunPrefix"), "runeLess") && Has(M("RuneLessOf"), "NodeOfHit") &&
           Has(M("RuneLessOf"), "inRunePeriodic") && Has(M("Rune23Prefix"), "RuneFactor") && Has(M("Rune23Prefix"), "DamageTypes::Modify") && Has(M("RunePeriodicPrefix"), "RuneFactor") &&
           Has(M("RunePeriodicFinalizer"), "inRunePeriodic") && Has(M("RuneHandPrefix"), "runeLess") && Seq(M("RuneHandPrefix"), "ldarg.1", "ret", 3) &&
           Has(M("StoneTick"), "ldstr less") | Has(M("ReadStone"), "ldstr less"),
           "less: Run merkt die Gems des Steins (ein anderer Ausloeser oder derselbe Zauber von Hand nimmt die Marke weg), Abzug am Treffer und an DealPeriodic, nie doppelt");
        Ok(!HasIn(pt, "StoneTick", "::V(") && !HasIn(pt, "ReadStone", "::V(") && Has(M("ReadStone"), "FxNow"), "rangabhaengige Werte nur ueber FxNow (less, life, share)");
        // Valheim-/Unity-Typen nicht als statische Felder der Plugin-Klasse (sonst bricht der Typ-Initialisierer offline ab)
        var rt = pt.NestedTypes.FirstOrDefault(x => x.Name == "G23DRt");
        var own = new[] { "mImmobilize", "mOpenWound", "mSetAlerted", "rpc23DOn", "runeLess", "d23Ok", "snareOn", "poleOn", "stoneOn", "runeCasting", "originFrame" };
        var unity = pt.Fields.Where(f => own.Contains(f.Name) && (f.FieldType.FullName.Contains("UnityEngine") || f.FieldType.FullName.Contains("Character") || f.FieldType.FullName.Contains("Player") ||
                                                                 f.FieldType.FullName.Contains("ZDOID") || f.FieldType.FullName.Contains("SenfTotem"))).Select(f => f.Name).ToList();
        Ok(rt != null && rt.Fields.Any(x => x.Name == "prefabs") && rt.Fields.Any(x => x.Name == "originFor") && rt.Fields.Any(x => x.Name == "slows") && own.All(n => pt.Fields.Any(f => f.Name == n)) &&
           unity.Count == 0, "Unity-/Valheim-Typen nur in G23DRt, die Felder der Plugin-Klasse sind frei davon" + (unity.Count > 0 ? " (" + string.Join(",", unity) + ")" : ""));

        // je Gem eine Diagnosezeile
        var diag = new Dictionary<string, string[]>
        {
            { "Gleipnir Snare", new[] { "Gleipnir", "Snap", "SnareEndDiag" } }, { "Nithing Pole", new[] { "NithingPole", "PoleEndDiag" } },
            { "Runestone", new[] { "PlaceStone", "StoneTick", "StoneEnd" } }
        };
        var noDiag = new List<string>();
        foreach (var kv in diag)
            foreach (string fn in kv.Value)
                if (!(HasIn(pt, fn, "[Gem-Diag] " + kv.Key) || (HasIn(pt, fn, "ldstr " + kv.Key) && HasIn(pt, fn, "::GemDiag(")))) noDiag.Add(kv.Key + "/" + fn);
        Ok(noDiag.Count == 0, "je Gem der Stufe D eine Zeile [Gem-Diag] am Ausloeseweg (Legen/Stellen, Zuschnappen/Puls, Ende)" + (noDiag.Count > 0 ? " (fehlt " + string.Join(",", noDiag) + ")" : ""));

        // ------------------------------------------------------------ 5) Harmony-Regeln, auf die sich die Patches stuetzen
        // Mit dem 0Harmony aus dem BepInExPack (HarmonyX, dieselbe Datei wie im Spiel), an Attrappen mit denselben Formen wie die
        // Originale: private Felder aus der Basisklasse per ___Name und ref, ref-Argument eines Structs, __result, Finalizer nach
        // einer Ausnahme, und dass ein void-Prefix mit Prioritaet First laeuft, obwohl ein spaeterer Prefix das Original auslaesst.
        string h0 = dirs.Select(d => Path.Combine(d, "0Harmony.dll")).FirstOrDefault(File.Exists);
        Ok(h0 != null, "0Harmony.dll gefunden (BepInExPack)");
        if (h0 != null)
        {
            try
            {
                Assembly ha = Assembly.LoadFrom(h0);
                Type tH = ha.GetType("HarmonyLib.Harmony", true), tHM = ha.GetType("HarmonyLib.HarmonyMethod", true);
                object harmony = Activator.CreateInstance(tH, "test.gems23d");
                MethodInfo patch = tH.GetMethods().First(x => x.Name == "Patch" && x.GetParameters().Length == 6);
                Func<string, int, object> HM = (n, prio) =>
                {
                    object o = Activator.CreateInstance(tHM, typeof(FPatches).GetMethod(n));
                    if (prio >= 0) tHM.GetField("priority").SetValue(o, prio);
                    return o;
                };
                Action<MethodBase, object, object, object> Patch = (orig, pre, post, fin) => patch.Invoke(harmony, new object[] { orig, pre, post, null, fin, null });
                const BindingFlags I = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

                Patch(typeof(FMonsterAI).GetMethod("UpdateTarget", I), HM("PolePre", -1), null, null);
                var ai = new FMonsterAI();
                ai.Tick();
                Ok((string)FPatches.Seen == "troll" && (string)ai.Static == "pole" && ai.Creature == null && Near(ai.Timer, 0.4f) && ai.Ran == 1,
                   "HarmonyX: Prefix mit ___m_character aus der Basisklasse und ref auf private Felder (Ziel, Timer); das Original laeuft danach (Timer 0,5 - dt)");

                Patch(typeof(FSeman).GetMethod("ApplyStatusEffectSpeedMods", I), null, HM("SlowPost", -1), null);
                float speed = 4f;
                new FSeman().Apply(ref speed);
                Ok(Near(speed, 2f), "HarmonyX: Postfix an einer Nicht-Komponente mit ___m_character und ref speed (Tempo-Faktor)");

                var ch = new FChar();
                FV3 plain = ch.Center();
                Patch(typeof(FChar).GetMethod("GetCenterPoint", I), null, HM("CenterPost", -1), null);
                FV3 moved = ch.Center();
                Ok(plain.x == 1f && moved.x == 7f && moved.y == 8f && moved.z == 9f, "HarmonyX: Postfix mit ref __result ersetzt den Rueckgabewert eines Structs, auch nachtraeglich eingehaengt (Ursprung am Stein)");

                // erst der bool-Prefix (wie RunPrefix beim Laden), dann der void-Prefix mit Prioritaet First (wie RuneRunPrefix)
                Patch(typeof(FRuntime).GetMethod("Run"), HM("RunOwn", -1), null, null);
                Patch(typeof(FRuntime).GetMethod("Run"), HM("RunFirst", 800), null, null);
                FRuntime.Go();
                Ok(FRuntime.Order == "AB" && FRuntime.Ran == 0, "HarmonyX: void-Prefix mit Prioritaet First laeuft vor dem Prefix, der das Original auslaesst (Reihenfolge " + FRuntime.Order + ")");
                Patch(typeof(FRuntime).GetMethod("Run2"), HM("RunOwn", -1), null, null);
                Patch(typeof(FRuntime).GetMethod("Run2"), HM("RunFirst", -1), null, null);
                FRuntime.Order = "";
                FRuntime.Go2();
                Console.WriteLine("    zur Kenntnis: ohne Prioritaet First liefe derselbe void-Prefix nach dem auslassenden Prefix " + (FRuntime.Order == "B" ? "NICHT" : "auch") + " (Reihenfolge " + FRuntime.Order + ")");

                Patch(typeof(FRuntime).GetMethod("DealPeriodic"), HM("PeriodicPre", -1), null, HM("PeriodicFin", -1));
                FRuntime.Deal(1);
                bool cutOk = Near(FRuntime.Dealt, 70f) && !FRuntime.Flag;
                bool threw = false;
                try { FRuntime.Deal(-1); } catch (InvalidOperationException) { threw = true; }
                Ok(cutOk && threw && !FRuntime.Flag, "HarmonyX: Prefix kuerzt ein Struct-Argument per ref (object fuer den Knoten), der Finalizer raeumt auch nach einer Ausnahme auf");
            }
            catch (Exception e)
            {
                Exception inner = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
                Ok(false, "Harmony-Regeln pruefbar (" + inner.GetType().Name + ": " + inner.Message + ")");
            }
        }

        Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle)" : "FEHLER: " + bad + " von " + cases);
        return bad;
    }

    // ---- Attrappen fuer Abschnitt 5 (gleiche Formen wie MonsterAI/BaseAI, SEMan, Character, GemRuntime.Run, GemHits.DealPeriodic)
    public struct FV3 { public float x, y, z; }
    public struct FDmg { public float a, b; }
    public class FBaseAI { private object m_character = "troll"; public object Who() { return m_character; } }
    public class FMonsterAI : FBaseAI
    {
        private object m_targetCreature = "player";
        private object m_targetStatic;
        private float m_updateTargetTimer;
        public int Ran;
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private void UpdateTarget(object humanoid, float dt, out bool canHearTarget, out bool canSeeTarget) { canHearTarget = false; canSeeTarget = false; m_updateTargetTimer -= dt; Ran++; }
        public object Creature { get { return m_targetCreature; } }
        public object Static { get { return m_targetStatic; } }
        public float Timer { get { return m_updateTargetTimer; } }
        public void Tick() { bool a, b; UpdateTarget(null, 0.1f, out a, out b); }
    }
    public class FSeman
    {
        private object m_character = "boss";
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        public void ApplyStatusEffectSpeedMods(ref float speed, FV3 dir) { if (m_character == null) speed = 0f; }
        public void Apply(ref float speed) { ApplyStatusEffectSpeedMods(ref speed, new FV3()); }
    }
    public class FChar
    {
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        public FV3 GetCenterPoint() { return new FV3 { x = 1f, y = 2f, z = 3f }; }
        public FV3 Center() { return GetCenterPoint(); }
    }
    public static class FRuntime
    {
        public static int Ran;
        public static string Order = "";
        public static float Dealt;
        public static bool Flag;
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        public static void Run(object e, object ev, object me) { Ran++; }
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        public static void Run2(object e, object ev, object me) { Ran++; }
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        public static void DealPeriodic(object c, object from, FDmg d, int kind, object e = null) { if (kind < 0) throw new InvalidOperationException("x"); Dealt = d.a + d.b; }
        public static void Go() { Run("node", "event", "me"); }
        public static void Go2() { Run2("node", "event", "me"); }
        public static void Deal(int kind) { DealPeriodic(null, null, new FDmg { a = 60f, b = 40f }, kind, "node"); }
    }
    public static class FPatches
    {
        public static object Seen;
        public static void PolePre(FMonsterAI __instance, object ___m_character, ref object ___m_targetCreature, ref object ___m_targetStatic, ref float ___m_updateTargetTimer)
        {
            Seen = ___m_character;
            ___m_targetStatic = "pole";
            ___m_targetCreature = null;
            if (___m_updateTargetTimer < 0.5f) ___m_updateTargetTimer = 0.5f;
        }
        public static void SlowPost(object ___m_character, ref float speed) { if ((string)___m_character == "boss") speed *= 0.5f; }
        public static void CenterPost(FChar __instance, ref FV3 __result) { if (__instance != null) __result = new FV3 { x = 7f, y = 8f, z = 9f }; }
        public static void RunFirst(object e, object ev) { FRuntime.Order += "A"; }
        public static bool RunOwn(object e, object ev, object me) { FRuntime.Order += "B"; return false; }
        public static void PeriodicPre(ref FDmg d, object e) { if (e != null) { d.a *= 0.7f; d.b *= 0.7f; FRuntime.Flag = true; } }
        public static void PeriodicFin() { FRuntime.Flag = false; }
    }

    static bool HasStr(TypeDefinition t, string s)
    {
        if (t == null) return false;
        foreach (var m in t.Methods) if (m.HasBody && m.Body.Instructions.Any(i => i.Operand is string && (string)i.Operand == s)) return true;
        foreach (var n in t.NestedTypes) if (HasStr(n, s)) return true;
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

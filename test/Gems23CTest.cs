// Offline-Pruefung 2.3.0 Stufe C (acht Waffen-Techniken und Starkad's Fury, Docs\SkillGems-2.3-Entwurf.md, Tabelle "Stufe C"):
// (1) Daten: Ids, Namen, Platz (Angriff/Alternativangriff), Tags, Chips, Rang-1-Werte und Schneidestufen wie im Entwurf, Texte mit
//     allen Platzhaltern, Flavor, Stufe (Tier23 = 3), Icons item_/hex_,
// (2) reine Rechnungen: Waffenregel, Passregel, Umwandlung in Frost, Stufen von Joekull's Fall, Kreis, Faecher, Einschlagpunkt, Bahn,
// (3) PoV-IL 7.2.x und Valheim-IL: jede Stelle, die InitGems23C per Reflection bindet oder patcht, mit Signatur und Parameternamen,
// (4) Einbau: Aufrufe aus InitEffects/Gems23Tick/InitGems22, Patches mit Prioritaet, Nachschlaege ohne Damage im Damage, nie ein
//     Gegenstand auf dem Boden, eine "[Gem-Diag]"-Zeile je Gem.
// Bauen: csc /target:exe /platform:x64 /r:<Mono.Cecil.dll> Gems23CTest.cs
// Aufruf: Gems23CTest.exe <Plugin-DLL> <PoV-DLL ...> <Suchordner...> (ein Ordner mit assembly_valheim)
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Mono.Cecil;

public static class Gems23CTest
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    const string Plugin = "Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin";
    const long Damage = 1, Hit = 2, Area = 4, Proj = 8, Lightning = 1024, Fire = 2048, Cold = 4096, Physical = 8192, Attack = 1048576,
               Ethereal = 67108864, Strike = 134217728, Slam = 268435456, Melee = 34359738368L, Minion = 128, Construct = 2147483648L;
    static int bad, cases;
    static Type p;

    sealed class Tech
    {
        public string Id, Name; public int Slot, Cut; public long Tags; public int[] Chips; public float Weapon; public string[] Pars; public float[] Vals; public bool[] Pcts;
        public Tech(string id, string name, int slot, int cut, long tags, int[] chips, float weapon, string[] pars, float[] vals, bool[] pcts)
        { Id = id; Name = name; Slot = slot; Cut = cut; Tags = tags; Chips = chips; Weapon = weapon; Pars = pars; Vals = vals; Pcts = pcts; }
    }

    // Entwurf, Tabelle Stufe C: Platz 1 = Angriff, 2 = Alternativangriff; Chips = PoV Subject (Waffenart, Griff, Platz 187 / 12)
    static readonly Tech[] C =
    {
        new Tech("senf-tech-thunder-shaft", "Thunder Shaft", 1, 30, Damage | Hit | Proj | Lightning | Attack, new[] { 30, 187 }, 0.9f,
                 new[] { "targets", "share", "radius" }, new[] { 3f, 0.5f, 6f }, new[] { false, true, false }),
        new Tech("senf-tech-hraesvelg", "Hraesvelg's Arrow", 2, 45, Damage | Hit | Area | Proj | Ethereal | Attack, new[] { 30, 12 }, 0.8f,
                 new[] { "count", "share" }, new[] { 6f, 0.4f }, new[] { false, true }),
        new Tech("senf-tech-gungnir", "Gungnir's Flight", 2, 30, Damage | Hit | Area | Proj | Lightning | Ethereal | Attack, new[] { 28, 12 }, 1f,
                 new[] { "targets", "radius", "share" }, new[] { 4f, 8f, 0.6f }, new[] { false, false, true }),
        new Tech("senf-tech-fylgja", "Fylgja Blade", 2, 20, Damage | Hit | Proj | Physical | Ethereal | Attack, new[] { 24, 12 }, 0.7f,
                 new[] { "range" }, new[] { 14f }, new[] { false }),
        new Tech("senf-tech-rime-edge", "Rime Edge", 1, 45, Damage | Hit | Proj | Cold | Melee | Attack, new[] { 24, 25, 187 }, 1f,
                 new[] { "count", "share", "range" }, new[] { 3f, 0.35f, 12f }, new[] { false, true, false }),
        // Abweichung vom Entwurf: ohne Tag Area (Melee und Area zusammen: PoV zaehlt die Hiebe nicht mehr als Nahkampftreffer)
        new Tech("senf-tech-surtr", "Surtr's Strike", 1, 60, Damage | Hit | Proj | Fire | Melee | Attack, new[] { 24, 29, 26, 18, 187 }, 1f,
                 new[] { "count", "share", "radius", "size" }, new[] { 3f, 0.3f, 5f, 1.5f }, new[] { false, true, false, false }),
        new Tech("senf-tech-hrimthurs", "Hrimthurs Maul", 1, 80, Damage | Hit | Cold | Melee | Strike | Attack, new[] { 26, 187 }, 1f,
                 new[] { "conv", "share" }, new[] { 0.4f, 0.8f }, new[] { true, true }),
        new Tech("senf-tech-jokull", "Jökull's Fall", 2, 90, Damage | Hit | Area | Cold | Slam | Attack, new[] { 26, 19, 12 }, 1f,
                 new[] { "stages", "radius", "delay", "grow", "fall" }, new[] { 3f, 3f, 1f, 1f, 0.2f }, new[] { false, false, false, false, true }),
    };
    const string StarkadId = "senf-starkad";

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
        if (new Version(ver) < new Version(2, 3, 0)) { Console.WriteLine("  uebersprungen: Gems23CTest gilt ab 2.3.0"); return 0; }

        // ------------------------------------------------------------ 1) Daten
        var techs = new Dictionary<string, object>();
        foreach (object o in (Array)SF("Techs")) techs[(string)F(o, "Id")] = o;
        var sups = new Dictionary<string, object>();
        foreach (object o in (Array)SF("Supports")) sups[(string)F(o, "Id")] = o;
        var cut = (IDictionary)SF("CutLevels");
        var res = new HashSet<string>(pl.GetManifestResourceNames());
        var missing = C.Where(c => !techs.ContainsKey(c.Id)).Select(c => c.Id).ToList();
        Ok(missing.Count == 0 && sups.ContainsKey(StarkadId), "acht Techniken in Techs, Starkad's Fury in Supports" + (missing.Count > 0 ? " (fehlt " + string.Join(",", missing) + ")" : ""));
        var tierC = (string[])SF("TierC");
        Ok(tierC.Length == 9 && tierC.OrderBy(x => x).SequenceEqual(C.Select(c => c.Id).Concat(new[] { StarkadId }).OrderBy(x => x)), "TierC = genau diese 9 Ids");
        Ok(((string[])SF("TechCIds")).SequenceEqual(C.Select(c => c.Id)) && (bool)Call("IsTechC", "senf-tech-jokull") && !(bool)Call("IsTechC", "senf-tech-mjolnir") &&
           !(bool)Call("IsTechC", StarkadId) && !(bool)Call("IsTechC", (object)null), "TechCIds/IsTechC: die acht Techniken, nicht Mjoelnir, nicht der Support");
        foreach (Tech c in C)
        {
            if (!techs.ContainsKey(c.Id)) continue;
            object o = techs[c.Id];
            var pars = ((IList)F(o, "Params")).Cast<string>().ToList();
            var vals = ((IList)F(o, "Values")).Cast<float>().ToList();
            var pcts = ((IList)F(o, "Pcts")).Cast<bool>().ToList();
            var miss = Holes((string)F(o, "Text")).Where(h => !pars.Contains(h)).ToList();
            var unused = pars.Where(x => !Holes((string)F(o, "Text")).Contains(x)).ToList();
            bool values = pars.SequenceEqual(c.Pars) && vals.Count == c.Vals.Length && vals.Select((v, i) => Near(v, c.Vals[i])).All(x => x) && pcts.SequenceEqual(c.Pcts);
            bool icons = res.Contains("icons.item_" + c.Id + ".png") && res.Contains("icons.hex_" + c.Id + ".png");
            bool level = cut.Contains(c.Id) && Convert.ToInt32(cut[c.Id]) == c.Cut;
            Ok((string)F(o, "Name") == c.Name && Convert.ToInt32(F(o, "Slot")) == c.Slot && Convert.ToInt64(F(o, "Tags")) == c.Tags && ((int[])F(o, "Chips")).SequenceEqual(c.Chips) &&
               Near((float)F(o, "WeaponDamage"), c.Weapon) && values && miss.Count == 0 && unused.Count == 0 && ((string)F(o, "Text")).Length > 40 &&
               !string.IsNullOrEmpty((string)F(o, "Flavor")) && icons && level && (int)Call("Tier23", c.Id) == 3,
               c.Id + ": \"" + F(o, "Name") + "\", Platz " + F(o, "Slot") + " (Entwurf " + c.Slot + "), Tags " + F(o, "Tags") + " (Entwurf " + c.Tags + "), Waffenschaden " +
               F(o, "WeaponDamage") + ", Werte " + (values ? "wie Entwurf" : "ANDERS (" + string.Join(",", pars) + ")") + ", Platzhalter" +
               (miss.Count > 0 ? " FEHLT " + string.Join(",", miss) : unused.Count > 0 ? " UNGENUTZT " + string.Join(",", unused) : " ok") + ", Icons " + (icons ? "ok" : "FEHLEN") +
               ", Schneidestufe " + (cut.Contains(c.Id) ? cut[c.Id] : "-") + " (Entwurf " + c.Cut + "), Stufe C");
        }
        Func<string, long> Tags = id => Convert.ToInt64(F(techs[id], "Tags"));
        Ok(C.All(c => !techs.ContainsKey(c.Id) || (Tags(c.Id) & (Melee | Area)) != (Melee | Area)), "keine Technik traegt Melee und Area zusammen (PoV zaehlt solche Hiebe nicht als Nahkampftreffer)");
        Ok((Tags("senf-tech-hraesvelg") & Area) != 0 && (Tags("senf-tech-gungnir") & Area) != 0 && (Tags("senf-tech-jokull") & Area) != 0 &&
           (Tags("senf-tech-thunder-shaft") & Area) == 0 && (Tags("senf-tech-surtr") & Area) == 0, "Area nur an Hraesvelg's Arrow, Gungnir's Flight, Jökull's Fall");
        Ok(C.Where(c => c.Slot == 1).All(c => techs.ContainsKey(c.Id) && ((int[])F(techs[c.Id], "Chips")).Contains(187) && !((int[])F(techs[c.Id], "Chips")).Contains(12)) &&
           C.Where(c => c.Slot == 2).All(c => techs.ContainsKey(c.Id) && ((int[])F(techs[c.Id], "Chips")).Contains(12) && !((int[])F(techs[c.Id], "Chips")).Contains(187)),
           "Chips: Techniken auf dem Angriff tragen PrimaryAttack (187), die anderen AltAttack (12)");
        Ok(Convert.ToInt32(F(techs["senf-tech-mjolnir"], "Slot")) == 2 && Convert.ToInt32(F(techs["senf-tech-ironfist"], "Slot")) == 2, "Mjoelnir und Ironfist bleiben auf dem Alternativangriff (Slot 2)");
        if (sups.ContainsKey(StarkadId))
        {
            object s = sups[StarkadId];
            var have = new List<string> { (string)F(s, "Benefit"), (string)F(s, "Extra") };
            have.AddRange((string[])SF("StarkadMoreNames"));
            var miss = Holes((string)F(s, "Text")).Where(h => !have.Contains(h)).ToList();
            var more = (float[])SF("StarkadMoreValues"); var morePct = (bool[])SF("StarkadMorePcts");
            bool icons = res.Contains("icons.item_" + StarkadId + ".png") && res.Contains("icons.hex_" + StarkadId + ".png");
            Ok((string)F(s, "Name") == "Starkad's Fury" && (string)F(s, "Benefit") == "share" && Near((float)F(s, "BenefitValue"), 0.4f) && (bool)F(s, "BenefitPct") &&
               F(s, "Drawback") == null && (string)F(s, "Extra") == "repeats" && Near((float)F(s, "ExtraValue"), 2f) && !(bool)F(s, "ExtraPct") &&
               ((string[])SF("StarkadMoreNames")).SequenceEqual(new[] { "interval", "speed" }) && Near(more[0], 0.15f) && Near(more[1], 0.1f) && !morePct[0] && morePct[1] &&
               Convert.ToInt64(F(s, "Accepts")) == Melee && miss.Count == 0 && have.All(h => Holes((string)F(s, "Text")).Contains(h)) && !string.IsNullOrEmpty((string)F(s, "Flavor")) &&
               icons && cut.Contains(StarkadId) && Convert.ToInt32(cut[StarkadId]) == 45 && (int)Call("Tier23", StarkadId) == 3 && F(s, "Kind").ToString() == "StarkadsFury" &&
               !(bool)s.GetType().GetProperty("ForEffects").GetValue(s, null) && !(bool)s.GetType().GetProperty("AnyAura").GetValue(s, null),
               StarkadId + ": \"" + F(s, "Name") + "\", share 40 %, repeats 2, interval 0,15 s, speed 10 %, Accepts Melee, Platzhalter" +
               (miss.Count > 0 ? " FEHLT " + string.Join(",", miss) : " ok") + ", Icons " + (icons ? "ok" : "FEHLEN") + ", Schneidestufe " + (cut.Contains(StarkadId) ? cut[StarkadId] : "-") +
               " (Entwurf 45), Stufe C, kein Effekt- und kein Aura-Support");
        }

        // ------------------------------------------------------------ 2) reine Rechnungen
        const int Swords = 1, Knives = 2, Clubs = 3, Polearms = 4, Spears = 5, Axes = 7, Bows = 8, Crossbows = 14;
        Func<string, int, bool, bool> W = (id, skill, two) => (bool)Call("WeaponFitsC", id, skill, two);
        Ok(W("senf-tech-thunder-shaft", Bows, true) && W("senf-tech-hraesvelg", Bows, true) && !W("senf-tech-thunder-shaft", Crossbows, true) && !W("senf-tech-hraesvelg", Spears, false),
           "Waffenregel: Thunder Shaft und Hraesvelg's Arrow nur Boegen (keine Armbrueste)");
        Ok(W("senf-tech-gungnir", Spears, false) && !W("senf-tech-gungnir", Polearms, true) && W("senf-tech-fylgja", Swords, false) && W("senf-tech-fylgja", Swords, true) && !W("senf-tech-fylgja", Knives, false),
           "Waffenregel: Gungnir's Flight Speere (keine Stangenwaffen), Fylgja Blade Schwerter (ein- und zweihaendig)");
        Ok(W("senf-tech-rime-edge", Swords, false) && W("senf-tech-rime-edge", Knives, true) && !W("senf-tech-rime-edge", Axes, false), "Waffenregel: Rime Edge Schwerter und Messer");
        Ok(W("senf-tech-surtr", Swords, false) && W("senf-tech-surtr", Axes, false) && W("senf-tech-surtr", Clubs, false) && !W("senf-tech-surtr", Swords, true) &&
           !W("senf-tech-surtr", Axes, true) && !W("senf-tech-surtr", Knives, false), "Waffenregel: Surtr's Strike nur einhaendige Schwerter, Aexte, Keulen");
        Ok(W("senf-tech-hrimthurs", Clubs, false) && W("senf-tech-hrimthurs", Clubs, true) && !W("senf-tech-hrimthurs", Axes, true) && W("senf-tech-jokull", Clubs, true) &&
           !W("senf-tech-jokull", Clubs, false) && !W("senf-tech-jokull", Axes, true) && !W("senf-tech-mjolnir", Clubs, true),
           "Waffenregel: Hrimthurs Maul alle Keulen, Jökull's Fall nur zweihaendige (Vorschlaghammer); fremde Ids nie");
        Ok((bool)Call("FitsStarkad", Melee | Hit | Damage) && !(bool)Call("FitsStarkad", Melee | Damage) && !(bool)Call("FitsStarkad", Hit | Damage) && !(bool)Call("FitsStarkad", Melee | Hit | Area) &&
           !(bool)Call("FitsStarkad", Melee | Hit | Minion) && !(bool)Call("FitsStarkad", Melee | Hit | Construct), "FitsStarkad: Melee + Hit, nicht Area/Minion/Construct");
        var fitsOwn = C.Where(c => (bool)Call("FitsStarkad", c.Tags)).Select(c => c.Name).ToList();
        Ok(fitsOwn.SequenceEqual(new[] { "Rime Edge", "Surtr's Strike", "Hrimthurs Maul" }), "Starkad's Fury passt an die drei Nahkampf-Techniken der Stufe (" + string.Join(", ", fitsOwn) + ")");

        // HitData.DamageTypes und Vector3 nur ueber Reflexion (der Test baut ohne Valheim- und Unity-Referenz)
        Type tD = p.GetMethod("CombatTotal", S).GetParameters()[0].ParameterType;
        Func<float, float, float, float, float, float, object> D = (blunt, slash, pierce, fire, frost, chop) =>
        {
            object d = Activator.CreateInstance(tD);
            tD.GetField("m_blunt").SetValue(d, blunt); tD.GetField("m_slash").SetValue(d, slash); tD.GetField("m_pierce").SetValue(d, pierce);
            tD.GetField("m_fire").SetValue(d, fire); tD.GetField("m_frost").SetValue(d, frost); tD.GetField("m_chop").SetValue(d, chop);
            return d;
        };
        Func<object, string, float> G = (d, n) => (float)tD.GetField(n).GetValue(d);
        Ok(Near(Fl("CombatTotal", D(10f, 20f, 30f, 5f, 4f, 99f)), 69f), "CombatTotal: Kampfschaden ohne Holzschaden (Axt: chop zaehlt nicht mit)");
        object conv = Call("ToFrost", D(60f, 30f, 10f, 5f, 2f, 7f), 0.4f);
        Ok(Near(G(conv, "m_blunt"), 36f) && Near(G(conv, "m_slash"), 18f) && Near(G(conv, "m_pierce"), 6f) && Near(G(conv, "m_frost"), 42f) && Near(G(conv, "m_fire"), 5f) && Near(G(conv, "m_chop"), 7f) &&
           Near(Fl("CombatTotal", conv), 107f), "ToFrost 40 %: 100 physisch -> 60 physisch + 40 Frost (dazu 2 eigener Frost), Feuer und Summe bleiben");
        object all1 = Call("ToFrost", D(50f, 0f, 0f, 0f, 0f, 0f), 1.7f), none = Call("ToFrost", D(50f, 0f, 0f, 0f, 0f, 0f), -1f);
        Ok(Near(G(all1, "m_frost"), 50f) && G(all1, "m_blunt") == 0f && Near(G(none, "m_blunt"), 50f) && G(none, "m_frost") == 0f, "ToFrost: Anteil auf 0 bis 100 % begrenzt (hohe Level)");
        object slam = Call("AllToFrost", D(80f, 0f, 10f, 6f, 4f, 3f), 0.8f);
        Ok(Near(G(slam, "m_frost"), 80f) && G(slam, "m_blunt") == 0f && G(slam, "m_pierce") == 0f && G(slam, "m_fire") == 0f && Near(G(slam, "m_chop"), 3f),
           "AllToFrost: 100 Kampfschaden x 0,8 = 80 Frost, nichts anderes bleibt");
        object again = Call("AllToFrost", slam, 0.8f);
        Ok(Near(G(again, "m_frost"), 80f), "AllToFrost: ein Treffer aus reinem Frost (Kopie eines umgewandelten) wird nicht noch einmal gemindert");
        Ok((int)Call("JokullStage", false, 0, 0f, 3, 1f) == 1 && (int)Call("JokullStage", true, 1, 0.4f, 3, 1f) == 2 && (int)Call("JokullStage", true, 2, 1f, 3, 1f) == 3 &&
           (int)Call("JokullStage", true, 3, 0.2f, 3, 1f) == 1 && (int)Call("JokullStage", true, 1, 1.01f, 3, 1f) == 1 && (int)Call("JokullStage", false, 2, 0.1f, 3, 1f) == 1,
           "JokullStage: 1 -> 2 -> 3 bei Druck binnen 1 s nach demselben Schlag; nach Stufe 3, zu spaet oder nach einem anderen Angriff wieder 1");
        Ok(Near(Fl("JokullRadius", 3f, 1, 1f), 3f) && Near(Fl("JokullRadius", 3f, 2, 1f), 4f) && Near(Fl("JokullRadius", 3f, 3, 1f), 5f), "JokullRadius: 3 / 4 / 5 m");
        Ok(Near(Fl("JokullFactor", 1, 0.2f), 1f) && Near(Fl("JokullFactor", 2, 0.2f), 0.8f) && Near(Fl("JokullFactor", 3, 0.2f), 0.6f) && Fl("JokullFactor", 5, 0.9f) >= 0.1f,
           "JokullFactor: 100 / 80 / 60 % des Waffenschadens, nie unter 10 %");
        Ok((bool)Call("LastBlow", 3, 2) && !(bool)Call("LastBlow", 3, 0) && !(bool)Call("LastBlow", 3, 1) && (bool)Call("LastBlow", 0, 0) && (bool)Call("LastBlow", 1, 0),
           "LastBlow: dritter Hieb einer Dreierkette; Angriffe ohne Kette (Vorschlaghammer) sind ihr eigener letzter Hieb");
        Type tV3 = p.GetMethod("FanDir", S).GetParameters()[0].ParameterType;
        Func<float, float, float, object> V3 = (x, y, z) => Activator.CreateInstance(tV3, new object[] { x, y, z });
        Func<object, string, float> Co = (o, n) => (float)tV3.GetField(n).GetValue(o);
        Func<object, float> Len = o => (float)Math.Sqrt(Co(o, "x") * Co(o, "x") + Co(o, "y") * Co(o, "y") + Co(o, "z") * Co(o, "z"));
        Func<object, float> Ang = o => (float)(Math.Atan2(Co(o, "x"), Co(o, "z")) * 180.0 / Math.PI);
        var ring = (Array)Call("RingDirs", 6);
        bool ringOk = ring.Length == 6;
        for (int i = 0; i < ring.Length; i++)
        {
            object r = ring.GetValue(i);
            float off = Math.Abs(Ang(r) - i * 60f) % 360f; // 180 Grad kommt je nach Rundung als +180 oder -180
            if (!Near(Len(r), 1f) || Co(r, "y") != 0f || Math.Min(off, 360f - off) > 0.01f) ringOk = false;
        }
        Ok(ringOk && ((Array)Call("RingDirs", 0)).Length == 1 && ((Array)Call("RingDirs", 99)).Length == 24, "RingDirs: 6 waagrechte Einheitsrichtungen alle 60 Grad; Anzahl 1 bis 24");
        object f0 = Call("FanDir", V3(0f, 0f, 5f), 0, 3, 12f), f1 = Call("FanDir", V3(0f, 0f, 5f), 1, 3, 12f), f2 = Call("FanDir", V3(0f, 0f, 5f), 2, 3, 12f);
        object one = Call("FanDir", V3(3f, 0f, 0f), 0, 1, 12f), tilt = Call("FanDir", V3(0f, 0.6f, 0.8f), 0, 2, 14f);
        Ok(Math.Abs(Ang(f0) + 12f) < 0.01f && Math.Abs(Ang(f1)) < 0.01f && Math.Abs(Ang(f2) - 12f) < 0.01f && Near(Len(f0), 1f) && Near(Co(one, "x"), 1f) && Near(Co(tilt, "y"), 0.6f) && Near(Len(tilt), 1f),
           "FanDir: drei Richtungen bei -12 / 0 / +12 Grad, eine allein geradeaus, die Neigung bleibt");
        object b0 = Call("BallPoint", V3(10f, 2f, 20f), 5f, 0f, 0.3f), b1 = Call("BallPoint", V3(10f, 2f, 20f), 5f, 1f, 0.25f), b2 = Call("BallPoint", V3(10f, 2f, 20f), 5f, 0.25f, 0f);
        Ok(Near(Co(b0, "x"), 10f) && Near(Co(b0, "z"), 20f) && Near(Co(b1, "x"), 15f) && Near(Co(b1, "z"), 20f) && Near(Co(b1, "y"), 2f) && Near(Co(b2, "z"), 22.5f),
           "BallPoint: Mitte, Rand (5 m) und halber Radius bei u = 0,25 (gleichverteilt in der Kreisscheibe)");
        float fast = (float)SF("FylgjaFast"), slow = (float)SF("FylgjaSlow");
        Ok(Near(Fl("FylgjaSpeed", 0f, 14f), fast) && Near(Fl("FylgjaSpeed", 14f, 14f), slow) && Fl("FylgjaSpeed", 7f, 14f) < fast && Fl("FylgjaSpeed", 7f, 14f) > slow &&
           Near(Fl("FylgjaSpeed", 99f, 14f), slow) && fast > slow, "FylgjaSpeed: schnell am Anfang, langsam am Ende der Reichweite");
        Ok((int)Call("ShardCount", 3, 0) == 3 && (int)Call("ShardCount", 3, 2) == 5 && (int)Call("ShardCount", 0, -4) == 1 && (int)Call("ShardCount", 9, 9) == 12,
           "ShardCount: Wert des Gems + zusaetzliche Projektile aus Supports, 1 bis 12");
        Ok(Near(Fl("ShardHeight", 1f, 0f, 3.4f), 1f) && Near(Fl("ShardHeight", 5f, 0f, 1f), 1f) && Near(Fl("ShardHeight", -2f, 0f, 1f), 0.3f) && Near(Fl("ShardHeight", 1f, 0f, 0.2f), 0.2f),
           "Rime Edge: Splitter in Brusthoehe des Spielers, aber innerhalb des Ziels");
        Ok(Near(Fl("RepeatDelay", 1, 0.15f), 0.15f) && Near(Fl("RepeatDelay", 2, 0.15f), 0.3f) && Fl("RepeatDelay", 1, 0f) >= 0.05f, "RepeatDelay: 0,15 s und 0,30 s nach dem Treffer");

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
            Func<TypeDefinition, string, long> EV = (td, n) => { var f = td != null ? td.Fields.FirstOrDefault(x => x.Name == n) : null; return f != null && f.HasConstant ? Convert.ToInt64(f.Constant) : -1; };
            var slot = T("PassiveTree.Gems.ActionSlot"); var sub = T("PassiveTree.Subject"); var tag = T("PassiveTree.Gems.Tag");
            Ok(EV(slot, "Attack") == 1 && EV(slot, "AltAttack") == 2, v + ": ActionSlot Attack 1, AltAttack 2");
            var subs = new Dictionary<string, long> { { "AltAttack", 12 }, { "OneHanded", 18 }, { "TwoHanded", 19 }, { "Swords", 24 }, { "Knives", 25 }, { "Clubs", 26 }, { "Spears", 28 },
                                                      { "Axes", 29 }, { "Bows", 30 }, { "PrimaryAttack", 187 } };
            var subBad = subs.Where(kv => EV(sub, kv.Key) != kv.Value).Select(kv => kv.Key).ToList();
            Ok(subBad.Count == 0, v + ": Subject-Zahlen der Chips (Griff, Waffenart, Platz)" + (subBad.Count > 0 ? " (anders: " + string.Join(",", subBad) + ")" : ""));
            Ok(EV(tag, "Lightning") == Lightning && EV(tag, "Fire") == Fire && EV(tag, "Cold") == Cold && EV(tag, "Physical") == Physical && EV(tag, "Attack") == Attack &&
               EV(tag, "Ethereal") == Ethereal && EV(tag, "Strike") == Strike && EV(tag, "Slam") == Slam && EV(tag, "Melee") == Melee && EV(tag, "Area") == Area &&
               EV(tag, "Projectile") == Proj && EV(tag, "Hit") == Hit && EV(tag, "Damage") == Damage, v + ": Tag-Werte der Stufe C");
            var techM = PM("PassiveTree.Gems.HandSkills", "Technique");
            Ok(techM != null && techM.Parameters.Count == 4 && techM.Parameters[1].ParameterType.Name == "Boolean" && techM.Parameters[1].Name == "primary" && Has(techM, "AltAttacks/Provider::Primary"),
               v + ": HandSkills." + Sig(techM) + " (zweiter Parameter = Platz Angriff)");
            var ownP = PM("PassiveTree.AltAttacks", "OwnPrimary"); var animOf = PM("PassiveTree.AltAttacks", "AnimSpeedOf");
            Ok(ownP != null && ownP.IsStatic && ownP.Parameters.Count == 1 && ownP.Parameters[0].ParameterType.Name == "SharedData" && ownP.ReturnType.Name == "Attack",
               v + ": AltAttacks." + Sig(ownP) + " (eigener Erstangriff fuer Hraesvelg's Arrow und Jökull's Fall)");
            var anim = PM("PassiveTree.Effects/CharacterAnimEvent_CustomFixedUpdate", "Postfix");
            Ok(animOf != null && animOf.IsStatic && animOf.Parameters.Count == 1 && animOf.Parameters[0].ParameterType.Name == "Attack" && animOf.ReturnType.Name == "Single" &&
               Has(anim, "AltAttacks::AnimSpeedOf"), v + ": AltAttacks." + Sig(animOf) + ", gelesen im Animations-Tempo des Spielers (Starkad's Fury)");
            var mark = PM("PassiveTree.AltAttacks/Mark", "Prefix");
            Ok(mark != null && mark.Parameters.Count == 2 && mark.Parameters[0].ParameterType.Name == "Attack" && Has(mark, "m_attackAnimation"),
               v + ": AltAttacks/Mark kennzeichnet die Kopie des Angriffs beim Start (MadeBy gilt fuer m_currentAttack, gleiche Animation)");
            var has = PM("PassiveTree.DamageNet", "Has");
            Ok(has != null && has.IsStatic && has.Parameters.Count == 2 && has.Parameters[0].ParameterType.Name == "Character" && has.Parameters[1].ParameterType.Name == "Int32" &&
               has.ReturnType.Name == "Boolean", v + ": DamageNet." + Sig(has) + " (gefroren = Valheims Frost-Status)");
            var gemDef = T("PassiveTree.Gems.GemDef");
            var applies = gemDef != null ? gemDef.Fields.FirstOrDefault(x => x.Name == "TechApplies") : null;
            var onItem = PM("PassiveTree.Gems.GemGrants", "OnItem");
            Ok(applies != null && applies.FieldType.FullName == "System.Func`3<Player,ItemDrop/ItemData,System.Boolean>" && Has(onItem, "GemDef::TechApplies"),
               v + ": GemDef.TechApplies (Func<Player, ItemData, bool>), gelesen in GemGrants.OnItem (Waffenregel mit Griff)");
            var isSlam = PM("PassiveTree.Slams", "IsSlam");
            Ok(isSlam != null && Has(isSlam, "swing_sledge") && Has(isSlam, "m_attackType") && Has(isSlam, "ldc.i4.4"), v + ": Slams.IsSlam = Attack-Art Area (4) mit Animation swing_sledge (Jökull's Fall ist fuer PoV ein Slam)");
            var areaOps = PM("PassiveTree.AttackOps/Area", "Prefix");
            Ok(areaOps != null && Has(areaOps, "m_attackRayWidth"), v + ": AttackOps/Area vergroessert den Radius von Flaechen-Angriffen selbst (kein Radius(...) in Jökull's Fall)");
            var bowAlt = T("PassiveTree.RangedGroup.BowSkills/BowAlt"); var loose = PM("PassiveTree.RangedGroup.BowSkills", "Loose");
            Ok(bowAlt != null && HasStr(bowAlt, "tech-spore-arrow") && loose != null && Has(loose, "m_attackDrawTime") && Has(loose, "StartAttack") && Has(loose, "m_queuedSecondAttackTimer"),
               v + ": PoVs Bogen-Alternativangriff loest nur eigene Gems aus (BowSkills/BowAlt); Vorbild fuer den eigenen Ausloeser ist BowSkills.Loose");
            var supportsFn = PM("PassiveTree.Gems.GemBoard", "Supports");
            Ok(supportsFn != null && supportsFn.IsStatic && supportsFn.Parameters.Count == 2 && supportsFn.ReturnType.Name == "Boolean", v + ": GemBoard." + Sig(supportsFn) + " (Passregel Starkad's Fury ueber __0, __1)");
            var deal = T("PassiveTree.Gems.GemHits") != null ? T("PassiveTree.Gems.GemHits").Methods.FirstOrDefault(x => x.Name == "Deal" && x.Parameters.Count == 7) : null;
            var dealCopy = PM("PassiveTree.Gems.GemHits", "DealCopy"); var shoot = PM("PassiveTree.Gems.GemRuntime", "Shoot"); var projs = PM("PassiveTree.Gems.GemCast", "Projectiles");
            Ok(deal != null && deal.Parameters[4].ParameterType.Name == "Node" && deal.Parameters[6].ParameterType.Name == "Boolean" && dealCopy != null && dealCopy.Parameters.Count == 6 &&
               shoot != null && shoot.Parameters.Count >= 8 && shoot.Parameters[7].ParameterType.Name == "GameObject" && shoot.Parameters[7].Name == "ignore" &&
               (shoot.Parameters.Count == 8 || (shoot.Parameters.Count == 9 && shoot.Parameters[8].ParameterType.Name == "ItemData")) && projs != null && projs.Parameters.Count == 1,
               v + ": GemHits.Deal (7) und DealCopy (6), GemRuntime.Shoot (" + (shoot != null ? shoot.Parameters.Count : 0) + ", achter = zu uebergehendes Objekt" +
               (shoot != null && shoot.Parameters.Count == 9 ? ", neunter = ItemData source ab PoV 7.5.0" : "") + "), GemCast.Projectiles");
            var nodeOfAttack = PM("PassiveTree.Gems.GemTechniques", "NodeOfAttack"); var wbase = PM("PassiveTree.Gems.GemRuntime", "WeaponBase");
            Ok(nodeOfAttack != null && nodeOfAttack.Parameters.Count == 3 && nodeOfAttack.Parameters[1].ParameterType.Name == "Provider" && wbase != null && wbase.Parameters.Count == 2 &&
               wbase.ReturnType.Name == "Single", v + ": GemTechniques.NodeOfAttack(Attack, Provider, ItemData), GemRuntime.WeaponBase");
            var cat = T("PassiveTree.Gems.GemCatalog");
            var free = new[] { "targets", "count", "radius", "range", "size", "delay", "grow", "fall", "interval", "speed" };
            var notFree = free.Where(n => !HasStr(cat, n)).ToList();
            Ok(cat != null && cat.Fields.Any(x => x.Name == "rankFree") && notFree.Count == 0,
               v + ": PoVs rankFree kennt targets, count, radius, range, size, delay, grow, fall, interval, speed" + (notFree.Count > 0 ? " (fehlt " + string.Join(",", notFree) + ")" : ""));
            var cue = T("PassiveTree.WaveFx/Cue");
            var cues = new Dictionary<string, long> { { "CrystalShatter", 10 }, { "EmberTrail", 29 }, { "Throw", 35 }, { "GemFrostWave", 36 }, { "GemFireBurst", 37 }, { "RecallCatch", 57 },
                                                      { "BladeLaunchPhysical", 59 }, { "BladeLaunchFire", 60 }, { "BladeLaunchFrost", 61 }, { "BladeHitPhysical", 66 }, { "BladeHitFrost", 68 },
                                                      { "BladeEndFrost", 75 }, { "FanLaunch", 88 }, { "StormBolt", 104 } };
            var wrong = cues.Where(c => EV(cue, c.Key) != c.Value).Select(c => c.Key).ToList();
            Ok(wrong.Count == 0, v + ": WaveFx.Cue-Zahlen der genutzten Effekte" + (wrong.Count > 0 ? " (anders: " + string.Join(",", wrong) + ")" : ""));
            var eth = PM("Valheiman.Api.Projectiles", "MakeEthereal");
            Ok(eth != null && eth.IsStatic && eth.Parameters.Count == 1 && eth.Parameters[0].ParameterType.Name == "Projectile", v + ": Valheiman.Api.Projectiles.MakeEthereal (Gungnir's Flight, Pfeilkreis)");
        }
        Ok(stands > 0 || povs.Count == 0 || !povs.Any(x => (x.Contains("7.2.") || x.Contains("7.3.") || x.Contains("7.4.") || x.Contains("7.5.") || x.Contains("pov750"))), "PoV 7.2.x geprueft (" + stands + " Stand/Staende; aeltere PoV-Fassungen sind kein Ziel von 2.3)");
        Ok(povs.All(x => x.Contains("7.0.") || x.Contains("7.1.") || x.Contains("server-pov7") || x.Contains("7.2.") || x.Contains("7.3.") || x.Contains("7.4.") || x.Contains("7.5.") || x.Contains("pov750")), "jede uebergebene PoV-Fassung am Pfad erkannt (2.4.4: eine unbekannte Fassung wird nicht still ausgelassen)");

        string managed = dirs.Select(d => Path.Combine(d, "assembly_valheim.dll")).FirstOrDefault(File.Exists);
        Ok(managed != null, "assembly_valheim.dll gefunden");
        if (managed != null)
        {
            var vm = ModuleDefinition.ReadModule(managed);
            var atk = vm.GetType("Attack"); var proj = vm.GetType("Projectile"); var chr = vm.GetType("Character"); var hum = vm.GetType("Humanoid"); var ply = vm.GetType("Player");
            var seman = vm.GetType("SEMan"); var skills = vm.GetType("Skills");
            Func<TypeDefinition, string, FieldDefinition> VF = (t, n) => t.Fields.FirstOrDefault(x => x.Name == n);
            Func<TypeDefinition, string, long> EV = (td, n) => { var f = td != null ? td.Fields.FirstOrDefault(x => x.Name == n) : null; return f != null && f.HasConstant ? Convert.ToInt64(f.Constant) : -1; };
            var start = atk.Methods.FirstOrDefault(x => x.Name == "Start");
            Ok(atk.Methods.Count(x => x.Name == "Start") == 1 && start.ReturnType.Name == "Boolean" && start.Parameters.Any(x => x.Name == "previousAttack" && x.ParameterType.Name == "Attack") &&
               start.Parameters.Any(x => x.Name == "timeSinceLastAttack" && x.ParameterType.Name == "Single"), "Valheim: Attack.Start(..., previousAttack, timeSinceLastAttack, ...) gibt bool");
            Ok(atk.Methods.Count(x => x.Name == "OnAttackTrigger") == 1 && atk.Methods.Count(x => x.Name == "FireProjectileBurst") == 1 && atk.Methods.Any(x => x.Name == "DoAreaAttack"),
               "Valheim: Attack.OnAttackTrigger, FireProjectileBurst (je eine Fassung), DoAreaAttack");
            Ok(VF(atk, "m_currentAttackCainLevel") != null && VF(atk, "m_currentAttackCainLevel").FieldType.Name == "Int32" && VF(atk, "m_weapon") != null && VF(atk, "m_character") != null &&
               VF(atk, "m_character").FieldType.Name == "Humanoid", "Valheim: Attack.m_currentAttackCainLevel (int), m_weapon, m_character (Humanoid)");
            var pub = new[] { "m_attackChainLevels", "m_attackRandomAnimations", "m_attackRayWidth", "m_attackRange", "m_attackHeight", "m_hitTerrain", "m_consumeItem", "m_attackProjectile",
                              "m_bowDraw", "m_drawDurationMin", "m_drawAnimationState", "m_projectileVel", "m_attackStamina", "m_attackAnimation", "m_attackType", "m_damageMultiplier" };
            var notPub = pub.Where(n => VF(atk, n) == null || !VF(atk, n).IsPublic).ToList();
            Ok(notPub.Count == 0, "Valheim: oeffentliche Felder des Angriffs, die TechMakeC setzt" + (notPub.Count > 0 ? " (fehlt " + string.Join(",", notPub) + ")" : ""));
            var at = atk.NestedTypes.FirstOrDefault(x => x.Name == "AttackType");
            Ok(EV(at, "Projectile") == 2 && EV(at, "None") == 3 && EV(at, "Area") == 4, "Valheim: Attack.AttackType Projectile 2, None 3, Area 4");
            var setup = proj.Methods.FirstOrDefault(x => x.Name == "Setup");
            var onHit = proj.Methods.FirstOrDefault(x => x.Name == "OnHit" && x.Parameters.Count == 4);
            Ok(proj.Methods.Count(x => x.Name == "Setup") == 1 && setup.Parameters.Count > 0 && setup.Parameters[0].Name == "owner" && setup.Parameters[0].ParameterType.Name == "Character" &&
               onHit != null && onHit.Parameters[0].Name == "collider" && onHit.Parameters[1].Name == "hitPoint" && onHit.Parameters[2].Name == "water",
               "Valheim: Projectile.Setup(owner, ...) und OnHit(collider, hitPoint, water, normal) (Parameternamen)");
            Ok(VF(proj, "m_spawnItem") != null && VF(proj, "m_spawnItem").IsPublic && VF(proj, "m_respawnItemOnHit") != null && VF(proj, "m_respawnItemOnHit").IsPublic &&
               VF(proj, "m_spawnOnHit") != null && VF(proj, "m_randomSpawnOnHit") != null && VF(proj, "m_ttl") != null && VF(proj, "m_ttl").IsPublic && VF(proj, "m_didHit") != null,
               "Valheim: Projectile.m_spawnItem, m_respawnItemOnHit, m_spawnOnHit, m_randomSpawnOnHit, m_ttl, m_didHit");
            var spawn = proj.Methods.FirstOrDefault(x => x.Name == "SpawnOnHit");
            Ok(spawn != null && Has(spawn, "ItemDrop::DropItem") && Seq(spawn, "Projectile::m_spawnItem", "ItemDrop::DropItem", 12),
               "Valheim: Projectile.SpawnOnHit legt den Gegenstand nur aus m_spawnItem ab (NoItem leert das Feld)");
            Ok(VF(hum, "m_attackDrawTime") != null && VF(hum, "m_attackDrawTime").FieldType.Name == "Single" && VF(hum, "m_currentAttack") != null && VF(chr, "m_zanim") != null &&
               VF(ply, "m_queuedSecondAttackTimer") != null && VF(ply, "m_queuedSecondAttackTimer").FieldType.Name == "Single" && VF(chr, "m_secondaryAttack") != null &&
               VF(chr, "m_secondaryAttack").FieldType.Name == "Boolean" && VF(chr, "m_secondaryAttackHold") != null,
               "Valheim: Humanoid.m_attackDrawTime, m_currentAttack, Character.m_zanim, m_secondaryAttack(Hold), Player.m_queuedSecondAttackTimer");
            Ok(hum.Methods.Any(x => x.Name == "StartAttack" && x.Parameters.Count == 2 && x.Parameters[1].ParameterType.Name == "Boolean" && x.IsPublic), "Valheim: Humanoid.StartAttack(Character, bool) oeffentlich");
            var input = ply.Methods.FirstOrDefault(x => x.Name == "PlayerAttackInput");
            Ok(input != null && Has(input, "m_bowDraw") && Has(input, "UpdateAttackBowDraw"), "Valheim: Player.PlayerAttackInput spannt bei Boegen nur (kein Alternativangriff auf der Taste, darum der eigene Ausloeser)");
            Ok(VF(seman, "s_statusEffectFrost") != null && VF(seman, "s_statusEffectFrost").IsStatic && VF(seman, "s_statusEffectFrost").FieldType.Name == "Int32" &&
               seman.Methods.Any(x => x.Name == "HaveStatusEffect" && x.Parameters.Count == 1 && x.Parameters[0].ParameterType.Name == "Int32"), "Valheim: SEMan.s_statusEffectFrost, HaveStatusEffect(int)");
            var st = skills.NestedTypes.FirstOrDefault(x => x.Name == "SkillType");
            Ok(EV(st, "Swords") == Swords && EV(st, "Knives") == Knives && EV(st, "Clubs") == Clubs && EV(st, "Polearms") == Polearms && EV(st, "Spears") == Spears && EV(st, "Axes") == Axes &&
               EV(st, "Bows") == Bows && EV(st, "Crossbows") == Crossbows, "Valheim: Skills.SkillType-Zahlen der Waffenregel");
        }

        // ------------------------------------------------------------ 4) Einbau
        Ok(Has(M("InitEffects"), "InitGems23C") && Has(M("Gems23Tick"), "Gems23CTick") && Seq(M("InitEffects"), "InitGems23(", "InitGems23C", 12),
           "InitGems23C aus InitEffects (nach InitGems23), Gems23CTick aus Gems23Tick");
        Ok(HasIn(pt, "InitGems22", "IsTechC") && HasIn(pt, "InitGems22", "TechWeaponC") && HasIn(pt, "InitGems22", "TechMakeC") && HasIn(pt, "InitGems22", "TechSpec::Slot"),
           "InitGems22: die acht Techniken bekommen Waffenregel, Angriff und Platz aus Gems23C.cs");
        Ok(Has(M("MakeTechDefs"), "TechSpec::Slot") && HasIn(pt, "RegisterPackDefs", "ldstr stages") && HasIn(pt, "RegisterPackDefs", "ldstr repeats") && Has(M("MakeSupportDef"), "StarkadNums"),
           "MakeTechDefs nimmt den Platz aus der Tabelle; rankFree: stages, repeats; MakeSupportDef ruft StarkadNums");
        var tdp = M("TechDamagePrefix");
        Ok(Has(tdp, "ldstr senf-tech-mjolnir") && Has(tdp, "ldstr senf-tech-ironfist") && Seq(tdp, "TechOfAttack", "ldstr senf-tech-mjolnir", 14),
           "TechDamagePrefix laesst andere Techniken als Mjoelnir und Ironfist aus (gleich nach TechOfAttack)");
        var patches = new[] { "Pre23CPrefix", "Hit23CPrefix", "Start23CPostfix", "Trigger23CPostfix", "Fire23CPrefix", "Fire23CFinalizer", "Setup23CPostfix", "Shot23CHitPrefix",
                              "Shot23CHitPostfix", "Shot23CHitFinalizer", "Starkad23CSupportsPostfix", "Speed23CPostfix" };
        var lost = patches.Where(n => M(n) == null || !HasIn(pt, "InitGems23C", "ldstr " + n)).ToList();
        Ok(lost.Count == 0, "zwoelf Patches eingehaengt" + (lost.Count > 0 ? " (fehlt " + string.Join(",", lost) + ")" : ""));
        var init = M("InitGems23C");
        Ok(Seq(init, "ldstr Pre23CPrefix", "ldc.i4 900", 6) && Seq(init, "ldstr Hit23CPrefix", "ldc.i4 300", 6) && Seq(init, "ldstr Starkad23CSupportsPostfix", "ldc.i4.0", 6),
           "Prioritaeten: Pre23CPrefix 900 (vor PoVs Patches mit 400 bis 800), Hit23CPrefix 300 (danach), Starkads Passregel 0 (nach SupportsPostfix)");
        var names = new Dictionary<string, string[]>
        {
            { "Pre23CPrefix", new[] { "__instance", "hit" } }, { "Hit23CPrefix", new[] { "__instance", "hit" } },
            { "Start23CPostfix", new[] { "__instance", "__result", "previousAttack", "timeSinceLastAttack" } }, { "Trigger23CPostfix", new[] { "__instance" } },
            { "Fire23CPrefix", new[] { "__instance" } }, { "Fire23CFinalizer", new string[0] }, { "Setup23CPostfix", new[] { "__instance", "owner" } },
            { "Shot23CHitPrefix", new[] { "__instance" } }, { "Shot23CHitPostfix", new[] { "__instance", "collider", "hitPoint", "water" } }, { "Shot23CHitFinalizer", new string[0] },
            { "Starkad23CSupportsPostfix", new[] { "__0", "__1", "__result" } }, { "Speed23CPostfix", new[] { "__0", "__result" } }
        };
        var badNames = names.Where(kv => M(kv.Key) == null || !M(kv.Key).Parameters.Select(x => x.Name).SequenceEqual(kv.Value)).Select(kv => kv.Key).ToList();
        Ok(badNames.Count == 0 && M("Fire23CFinalizer").ReturnType.Name == "Void" && M("Shot23CHitFinalizer").ReturnType.Name == "Void",
           "Parameternamen der Patches wie die Originale, Finalizer ohne Rueckgabe (schlucken keine Ausnahme)" + (badNames.Count > 0 ? " (anders: " + string.Join(",", badNames) + ")" : ""));
        var own = AllMethods(pt).Where(md => md.DeclaringType.FullName.Contains("G23CRt") || IsStufeC(md, pm)).ToList();
        var inDamage = new[] { "Pre23CPrefix", "Hit23CPrefix", "ThunderLeap", "RimeShards", "SurtrBalls", "HrimBlow", "StarkadHit", "NewVolley" };
        var direct = inDamage.Where(n => Has(M(n), "::Damage(") || HasF(M(n), "mDeal") || Has(M(n), "::CopyNow(")).ToList();
        Ok(direct.Count == 0 && Has(M("ThunderLeap"), "CopyLater") && Has(M("HrimBlow"), "CopyLater") && Has(M("StarkadHit"), "RepeatJob") && Has(M("RimeShards"), "ShardState") &&
           Has(M("SurtrBalls"), "BallState"), "kein Damage im Damage: aus den Treffer-Hooks nur CopyLater oder ein Auftrag fuer das Update" + (direct.Count > 0 ? " (direkt: " + string.Join(",", direct) + ")" : ""));
        Ok(Has(M("RimeShards"), "ShardHeight"), "Rime Edge nimmt die Flughoehe aus ShardHeight");
        Ok(Has(M("CopyNow"), "inCopy23") && Has(M("CopyNow"), "mDealCopy") && Has(M("Hit23CPrefix"), "inCopy23") && Has(M("Pre23CPrefix"), "inCopy23") && Has(M("Hit23CPrefix"), "GemHit") &&
           Has(M("Pre23CPrefix"), "GemHit") && Has(M("RepeatTick"), "CopyNow") && Has(M("ShardTick"), "CopyNow") && Has(M("BallTick"), "CopyNow"),
           "Nachschlaege ueber GemHits.DealCopy (Echo-Marke); die Hooks lassen eigene Kopien und Gem-Treffer aus (keine Kette aus Nachschlaegen)");
        var drops = own.Where(md => Has(md, "ItemDrop::DropItem") || Has(md, "Inventory::") || Has(md, "CharacterDrop")).Select(md => md.Name).ToList();
        Ok(drops.Count == 0 && Has(M("NoItem"), "m_spawnItem") && Has(M("NoItem"), "m_respawnItemOnHit") && Has(M("NoItem"), "m_spawnOnHit") && Has(M("Setup23CPostfix"), "NoItem") &&
           HasIn(pt, "TechMakeC", "m_consumeItem"), "nie ein Gegenstand auf dem Boden: Gungnirs Wurf verbraucht den Speer nicht und legt nichts ab; kein DropItem in der Stufe" +
           (drops.Count > 0 ? " (" + string.Join(",", drops) + ")" : ""));
        Ok(Has(M("Fire23CPrefix"), "TechOfAttack") && Has(M("Setup23CPostfix"), "spawning23C") && Has(M("HraesvelgBurst"), "spawning23C") && Has(M("Shot23CHitPostfix"), "fProjDidHit") &&
           Has(M("Shot23CHitPostfix"), "forks") && Has(M("HraesvelgBurst"), "forks"),
           "Geschosse: nur die des eigenen Angriffs zaehlen (Fire23CPrefix), der Pfeilkreis bricht nicht wieder auf und Twin Ravens gabelt ihn nicht");
        Ok(Has(M("HraesvelgBurst"), "RingDirs") && Has(M("HraesvelgBurst"), "mShootFx") && Has(M("HraesvelgBurst"), "ShotHit") && Has(M("HraesvelgBurst"), "EtherealShot") &&
           Has(M("HraesvelgBurst"), "ExtraProjectiles") && Has(M("HraesvelgInput"), "StartAttack") && Has(M("HraesvelgInput"), "fSecondaryHold") && Has(M("Gems23CTick"), "HraesvelgInput"),
           "Hraesvelg's Arrow: echte aetherische Pfeile ueber PoVs Shoot, eigener Ausloeser im Update");
        Ok(AllMethods(pt).Any(md => md.Name.Contains("GungnirImpact") && HasF(md, "mDeal")) && Has(M("GungnirImpact"), "gems22Pending") && Has(M("GungnirImpact"), "Radius") && Has(M("Setup23CPostfix"), "EtherealShot"),
           "Gungnir's Flight: Blitze ueber GemHits.Deal im naechsten Update, Radius ueber PoV (Tag Area), Wurf aetherisch");
        Ok(HasF(M("FylgjaTick"), "mDeal") && Has(M("FylgjaTick"), "FoesTouching") && Has(M("FylgjaTick"), "FylgjaSpeed") && Has(M("FylgjaThrow"), "SpawnBlade") && Has(M("SpawnBlade"), "bladePrefab") &&
           Has(M("DropBlade"), "ZNetView::Destroy") && Has(M("Trigger23CPostfix"), "FylgjaThrow") && Has(M("FylgjaThrow"), "m_damageMultiplier"),
           "Fylgja Blade: Start am Ausloesepunkt des Angriffs, gerechnete Bahn mit Treffern bis zum Koerper, Geisterschwert als Optik, Anteil aus dem Waffenschaden des Gems");
        Ok(Has(M("RimeShards"), "volleyAttack") && Has(M("SurtrBalls"), "volleyAttack") && Has(M("ShardTick"), "FoesTouching") && Has(M("BallTick"), "FoesTouching") &&
           Has(M("NewVolley"), "ExtraProjectiles") && Has(M("SurtrBalls"), "BallPoint") && Has(M("RimeShards"), "FanDir"),
           "Rime Edge und Surtr's Strike: eine Salve je Hieb, Anzahl mit zusaetzlichen Projektilen aus Supports");
        Ok(Has(M("Pre23CPrefix"), "ToFrost") && Has(M("Pre23CPrefix"), "AllToFrost") && Has(M("HrimBlow"), "LastBlow") && Has(M("HrimBlow"), "IsFrozen") && Has(M("IsFrozen"), "mHasStatus") &&
           Has(M("IsFrozen"), "s_statusEffectFrost"), "Hrimthurs Maul und Jökull's Fall: Frost vor PoVs Skalierung; letzter Hieb gegen gefrorene Ziele");
        Ok(Has(M("Start23CPostfix"), "JokullStage") && Has(M("Start23CPostfix"), "JokullRadius") && Has(M("Start23CPostfix"), "JokullFactor") && Has(M("Start23CPostfix"), "m_attackRayWidth") &&
           !Has(M("Start23CPostfix"), "Radius(System.Object") && Has(M("Trigger23CPostfix"), "JokullSlam") && HasIn(pt, "TechMakeC", "swing_sledge"),
           "Jökull's Fall: Stufe, Radius und Faktor beim Start des Angriffs; Bodenschlag mit swing_sledge");
        Ok(Has(M("Starkad23CSupportsPostfix"), "FitsStarkad") && Has(M("StarkadHit"), "SupportAt") && Has(M("StarkadHit"), "mIsMeleeHit") && Has(M("StarkadHit"), "RepeatDelay") &&
           Has(M("Speed23CPostfix"), "StarkadSpeed") && Has(M("StarkadSpeed"), "SupportAt") && Has(M("Speed23CPostfix"), "speedAttack"),
           "Starkad's Fury: Passregel, Wiederholungen nur aus Nahkampftreffern, Tempo je Angriff einmal gerechnet");
        Ok(Has(init, "TechApplies") && HasIn(pt, "InitGems23C", "TechWeaponC") && Has(M("TechWeaponC"), "Tier23On") && Has(M("Hit23CPrefix"), "Tier23On") && Has(M("Pre23CPrefix"), "Tier23On") &&
           Has(M("Fire23CPrefix"), "Tier23On") && Has(M("Trigger23CPostfix"), "Tier23On") && Has(M("Start23CPostfix"), "Tier23On") && Has(M("StarkadSpeed"), "Tier23On") &&
           Has(M("HraesvelgInput"), "Tier23On"), "Stufenschalter (Tier23On) an jeder Wirkung, Waffenregel auch in GemDef.TechApplies");
        var failTexts = init.Body.Instructions.Where(i => i.Operand is string && ((string)i.Operand).Contains("fehlt")).Select(i => (string)i.Operand).ToList();
        Ok(failTexts.Count >= 10 && failTexts.All(t => t.Contains("(") && t.EndsWith(")")), "fehlende Bindungen: " + failTexts.Count + " Meldungen \"... fehlt (... ohne Wirkung)\" in InitGems23C");
        // je Gem eine Diagnosezeile
        var diag = new Dictionary<string, string>
        {
            { "Thunder Shaft", "ThunderLeap" }, { "Hraesvelg's Arrow", "HraesvelgBurst" }, { "Gungnir's Flight", "GungnirImpact" }, { "Fylgja Blade", "FylgjaTick" },
            { "Rime Edge", "ShardTick" }, { "Surtr's Strike", "BallTick" }, { "Hrimthurs Maul", "HrimBlow" }, { "Jökull's Fall", "JokullSlam" }, { "Starkad's Fury", "StarkadHit" }
        };
        var noDiag = diag.Where(kv => !HasIn(pt, kv.Value, "ldstr " + kv.Key) || !HasIn(pt, kv.Value, "GemDiag")).Select(kv => kv.Key).ToList();
        Ok(noDiag.Count == 0 && Has(M("GemDiag"), "[Gem-Diag] "), "je Gem der Stufe C eine Zeile [Gem-Diag] am Ausloeseweg" + (noDiag.Count > 0 ? " (fehlt " + string.Join(",", noDiag) + ")" : ""));
        // Typ-Initialisierer: neue statische Felder mit Unity-/Valheim-Typen nur in G23CRt
        var rt = pt.NestedTypes.FirstOrDefault(x => x.Name == "G23CRt");
        var outside = pt.Fields.Where(f => f.IsStatic && new[] { "shots", "shards", "balls", "blades", "repeats", "thunderAt", "firing", "flying", "volleyAttack", "jokullAttack", "speedAttack" }.Contains(f.Name)).Select(f => f.Name).ToList();
        Ok(rt != null && rt.Fields.Count >= 10 && outside.Count == 0, "Laufzeit-Zustand mit Unity-/Valheim-Typen liegt in G23CRt, nicht in der Plugin-Klasse");

        Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle)" : "FEHLER: " + bad + " von " + cases);
        return bad;
    }

    // Methoden der Stufe C: alles, was in PoVGemLevels.Gems23C.cs steht (am Namen: die Liste der Funktionen dort)
    static readonly string[] StufeC =
    {
        "IsTechC", "WeaponFitsC", "FitsStarkad", "CombatTotal", "ToFrost", "AllToFrost", "JokullStage", "JokullRadius", "JokullFactor", "LastBlow", "RingDirs", "FanDir", "BallPoint",
        "FylgjaSpeed", "ShardCount", "RepeatDelay", "StarkadNums", "TechWeaponC", "PrimaryOf", "TechMakeC", "InitGems23C", "Mine", "NodeOfTech", "RankOfNode", "CopyNow", "IsFrozen",
        "Pre23CPrefix", "Hit23CPrefix", "ThunderLeap", "Fire23CPrefix", "Fire23CFinalizer", "Setup23CPostfix", "NoItem", "Shot23CHitPrefix", "Shot23CHitFinalizer", "Shot23CHitPostfix",
        "HraesvelgBurst", "GungnirImpact", "NewVolley", "RimeShards", "ShardTick", "SurtrBalls", "BallTick", "HrimBlow", "Start23CPostfix", "Trigger23CPostfix", "JokullSlam",
        "FylgjaThrow", "SpawnBlade", "DropBlade", "FylgjaTick", "Starkad23CSupportsPostfix", "StarkadHit", "RepeatTick", "Speed23CPostfix", "StarkadSpeed", "HraesvelgInput", "Gems23CTick"
    };

    static bool IsStufeC(MethodDefinition md, ModuleDefinition pm)
    {
        if (md.DeclaringType.FullName == Plugin) return StufeC.Contains(md.Name);
        // Closures: der Name der umgebenden Methode steht in spitzen Klammern
        var mm = Regex.Match(md.Name, @"^<([A-Za-z0-9_]+)>");
        return mm.Success && StufeC.Contains(mm.Groups[1].Value);
    }

    static IEnumerable<MethodDefinition> AllMethods(TypeDefinition t)
    {
        foreach (var m in t.Methods) yield return m;
        foreach (var n in t.NestedTypes) foreach (var m in AllMethods(n)) yield return m;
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

    // Zugriff auf genau dieses Feld (Has sucht Teiltexte: mDeal steckt auch in mDealCopy)
    static bool HasF(MethodDefinition m, string field)
    {
        if (m == null || !m.HasBody) return false;
        foreach (var i in m.Body.Instructions) { var f = i.Operand as FieldReference; if (f != null && f.Name == field) return true; }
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

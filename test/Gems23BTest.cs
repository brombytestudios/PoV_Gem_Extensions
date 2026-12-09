// Offline-Pruefung 2.3.0 Stufe B (Herolde, Golems, Ember Wights; Docs\SkillGems-2.3-Entwurf.md, Tabelle "Stufe B"):
// (1) Daten: Ids, Namen, Texte mit allen Platzhaltern, Flavor, Werte und Schneidestufen wie im Entwurf, Stufe (Tier23 = 2), Icons,
//     Tags, Zonen-Art, Reserve, Look,
// (2) reine Rechnungen: Zusatzschaden, Treffer-Art, Kill-Meldung, Ueberschuss, Blitz-Abstand, Zerspringen, Golem-Grenze, Sorte, Schlag,
// (3) PoV-IL 7.2.x und Valheim-IL: jede Stelle, auf die sich Gems23B.cs stuetzt, mit Signatur und Parameternamen,
// (4) Einbau: Aufrufe aus InitEffects/Gems23Tick/RunOwn/ZonePulse, Patches, Prioritaeten, eine "[Gem-Diag]"-Zeile je Gem.
// Im Spiel geprueft ist damit nichts (Verhalten des StoneGolem-Klons, Optik, Netz): das bleibt dem Spieltest.
// Bauen: csc /target:exe /platform:x64 /r:<Mono.Cecil.dll> Gems23BTest.cs
// Aufruf: Gems23BTest.exe <Plugin-DLL> <PoV-DLL ...> <Suchordner...> (Managed-Ordner mit assembly_valheim zuerst)
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Mono.Cecil;

public static class Gems23BTest
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    const string Plugin = "Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin";
    static int bad, cases;
    static Type p;

    // Id, Name, Tabelle, Schneidestufe (Entwurf, Spalte Stufe)
    static readonly string[][] B =
    {
        new[] { "senf-herald-thunder", "Thunder Skald", "Auras", "30" }, new[] { "senf-herald-ice", "Rime Skald", "Auras", "80" },
        new[] { "senf-herald-ash", "Ember Skald", "Auras", "45" }, new[] { "senf-golem-berg", "Berg-Golem", "Effects", "80" },
        new[] { "senf-golem-muspel", "Muspel-Golem", "Effects", "90" }, new[] { "senf-golem-hrim", "Hrim-Golem", "Effects", "80" },
        new[] { "senf-golem-elding", "Elding-Golem", "Effects", "100" }, new[] { "senf-ember-wights", "Ember Wights", "Effects", "60" },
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

    // Wert eines Parameters aus Params/Values einer Zeile (NaN: fehlt)
    static float V(object spec, string param)
    {
        var names = F(spec, "Params") as IList; var values = F(spec, "Values") as IList;
        if (names == null || values == null) return float.NaN;
        int i = names.IndexOf(param);
        return i < 0 ? float.NaN : Convert.ToSingle(values[i]);
    }

    static bool Pc(object spec, string param)
    {
        var names = F(spec, "Params") as IList; var pcts = F(spec, "Pcts") as IList;
        int i = names != null ? names.IndexOf(param) : -1;
        return i >= 0 && pcts != null && (bool)pcts[i];
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string dll, List<string> povs)
    {
        Assembly pl = Assembly.LoadFrom(dll);
        p = pl.GetType(Plugin, true);
        string ver = (string)p.GetField("PluginVersion", S).GetValue(null);
        Console.WriteLine("Plugin " + ver + ", " + dll);
        if (new Version(ver) < new Version(2, 3, 0)) { Console.WriteLine("  uebersprungen: Gems23BTest gilt ab 2.3.0"); return 0; }

        // ------------------------------------------------------------ 1) Daten
        var byId = new Dictionary<string, object>();
        var tableOf = new Dictionary<string, string>();
        foreach (string t in new[] { "Effects", "CurseSpecs", "Triggers", "Auras", "Supports" })
            foreach (object o in (Array)SF(t)) { byId[(string)F(o, "Id")] = o; tableOf[(string)F(o, "Id")] = t; }
        var missing = B.Where(a => !byId.ContainsKey(a[0])).Select(a => a[0]).ToList();
        Ok(missing.Count == 0, "alle 8 Gems der Stufe B in den Tabellen" + (missing.Count > 0 ? " (fehlt " + string.Join(",", missing) + ")" : ""));
        if (missing.Count > 0) { Console.WriteLine("FEHLER: " + bad + " von " + cases); return bad; }
        Ok(((string[])SF("TierB")).Length == 8 && ((string[])SF("TierB")).OrderBy(x => x).SequenceEqual(B.Select(a => a[0]).OrderBy(x => x)), "TierB = genau diese 8 Ids");
        var cut = (IDictionary)SF("CutLevels");
        var res = new HashSet<string>(pl.GetManifestResourceNames());
        foreach (string[] a in B)
        {
            string id = a[0];
            object o = byId[id];
            string table = tableOf[id];
            var have = new HashSet<string>();
            var pars = F(o, "Params") as IList;
            if (pars != null) foreach (object x in pars) have.Add((string)x);
            if (table == "Auras") have.Add("radius");
            var miss = Holes((string)F(o, "Text")).Where(h => !have.Contains(h)).ToList();
            var unused = pars.Cast<string>().Where(x => !Holes((string)F(o, "Text")).Contains(x)).ToList();
            bool icons = res.Contains("icons.item_" + id + ".png") && res.Contains("icons.hex_" + id + ".png");
            bool level = cut.Contains(id) && Convert.ToInt32(cut[id]).ToString() == a[3];
            Ok(table == a[2] && (string)F(o, "Name") == a[1] && miss.Count == 0 && unused.Count == 0 && ((string)F(o, "Text")).Length > 40 &&
               !string.IsNullOrEmpty((string)F(o, "Flavor")) && icons && level && (int)Call("Tier23", id) == 2,
               id + ": Tabelle " + table + ", Name \"" + F(o, "Name") + "\", Platzhalter" + (miss.Count > 0 ? " FEHLT " + string.Join(",", miss) : " ok") +
               (unused.Count > 0 ? ", Wert ohne Platzhalter " + string.Join(",", unused) : "") + ", Icons " + (icons ? "ok" : "FEHLEN") + ", Schneidestufe " +
               (cut.Contains(id) ? cut[id] : "-") + " (Entwurf " + a[3] + "), Stufe B");
        }
        Ok((bool)Call("TierOn", 2, false, true, false, false) && !(bool)Call("TierOn", 2, true, false, true, true), "TierOn: Stufe B haengt nur am Schalter 'Tier B gems'");

        long dmg = 1, area = 4, dur = 32, minion = 128, buffAura = 512, lightning = 1024, fire = 2048, cold = 4096, kill = 4194304L;
        Func<string, long> Tags = id => Convert.ToInt64(F(byId[id], "Tags"));
        Func<string, int> Zone = id => Convert.ToInt32(F(byId[id], "Zone"));
        object th = byId["senf-herald-thunder"], ice = byId["senf-herald-ice"], ash = byId["senf-herald-ash"];
        Ok(Tags("senf-herald-thunder") == (dmg | area | lightning | kill) && Tags("senf-herald-ice") == (dmg | area | cold | kill) &&
           Tags("senf-herald-ash") == (dmg | area | fire | kill) && (Tags("senf-herald-thunder") & buffAura) == 0,
           "Herolde: Tags Damage | Area | Element | Kill wie im Entwurf, ohne BuffAura (kein Buff fuer Verbuendete)");
        string zThunder = F(th, "Zone").ToString(), zIce = F(ice, "Zone").ToString(), zAsh = F(ash, "Zone").ToString();
        Ok(zThunder == "SkaldThunder" && zIce == "SkaldIce" && zAsh == "SkaldAsh" && Zone("senf-herald-thunder") > 7 && Zone("senf-rime-mantle") == 7 &&
           Convert.ToInt32(F(byId["senf-thunder-aura"], "Zone")) == 3, "Herolde: Zonen-Art SkaldThunder/SkaldIce/SkaldAsh hinter Mantle (7); alte Zahlen bleiben");
        Ok(((IList)F(th, "Params"))[0].Equals("add") && ((IList)F(ice, "Params"))[0].Equals("add") && ((IList)F(ash, "Params"))[0].Equals("add") &&
           Near(V(th, "add"), 0.06f) && Near(V(ice, "add"), 0.06f) && Near(V(ash, "add"), 0.06f) && Pc(th, "add"),
           "Herolde: 'add' 6 % steht vorn (ZoneNow rechnet mit dem ersten Parameter)");
        Ok(Near(V(th, "targets"), 4f) && !Pc(th, "targets") && Near(V(th, "share"), 0.4f) && Near(V(th, "radius"), 10f) && Near(V(ice, "share"), 0.08f) &&
           Near(V(ice, "radius"), 4f) && Near(V(ash, "share"), 0.25f) && Near(V(ash, "radius"), 5f) && !Pc(ash, "radius"),
           "Herolde: Werte wie im Entwurf (Thunder 4 Ziele, 40 %, 10 m; Rime 8 %, 4 m; Ember 25 %, 5 m)");
        var reserves = ((Array)SF("Reserves")).Cast<object>().ToDictionary(r => (string)F(r, "Id"), r => r);
        var lookIds = new HashSet<string>(((Array)SF("Looks")).Cast<object>().Select(l => (string)F(l, "Id")));
        int resOk = 0;
        foreach (string id in new[] { "senf-herald-thunder", "senf-herald-ice", "senf-herald-ash" })
            if (reserves.ContainsKey(id) && Near(Convert.ToSingle(F(reserves[id], "Eitr")), 25f) && !(bool)F(reserves[id], "Pov") &&
                (string)F(reserves[id], "Name") == (string)F(byId[id], "Name") && lookIds.Contains(id)) resOk++;
        Ok(resOk == 3, "Herolde: Reserve 25 Eitr und eigener Look (" + resOk + "/3)");

        string[] golems = { "senf-golem-berg", "senf-golem-muspel", "senf-golem-hrim", "senf-golem-elding" };
        string[] kinds = { "GolemBerg", "GolemMuspel", "GolemHrim", "GolemElding" };
        string[] buffs = { "regen", "damage", "crit", "speed" };
        float[] buffValues = { 0.005f, 0.1f, 0.15f, 0.08f };
        long[] elems = { 0, fire, cold, lightning };
        int golemOk = 0;
        for (int k = 0; k < 4; k++)
        {
            object g = byId[golems[k]];
            bool ok = F(g, "Kind").ToString() == kinds[k] && Tags(golems[k]) == (minion | elems[k]) && Near(V(g, buffs[k]), buffValues[k]) && Pc(g, buffs[k]) &&
                      Near(V(g, "health"), 1.5f) && Near(V(g, "bite"), 0.6f) && Near(V(g, "cooldown"), 20f) && !Pc(g, "cooldown") &&
                      Convert.ToInt32(F(g, "Needs")) == 0 && Convert.ToInt32(F(g, "Any")) == 0;
            if (ok) golemOk++; else Console.WriteLine("    anders: " + golems[k]);
        }
        Ok(golemOk == 4, "Golems: Art, Tags Minion (+ Element, ohne Duration), Buff 0,5 % / 10 % / 15 % / 8 %, Leben 150 %, Schlag 60 %, Ruhezeit 20 s (" + golemOk + "/4)");
        Ok(((IList)F(byId["senf-golem-elding"], "Grows")).Contains("speed"), "Elding-Golem: 'speed' waechst mit dem Rang (steht in PoVs rankFree, deshalb .G)");
        object w = byId["senf-ember-wights"];
        Ok(F(w, "Kind").ToString() == "EmberWights" && Tags("senf-ember-wights") == (minion | dur | fire) && Near(V(w, "count"), 2f) && Near(V(w, "duration"), 6f) &&
           Near(V(w, "limit"), 10f) && Near(V(w, "bite"), 0.15f) && Pc(w, "bite"), "Ember Wights: Minion | Duration | Fire, 2 Wichte, 6 s, hoechstens 10, Biss 15 %");
        Ok(((string[])SF("SkaldIds")).SequenceEqual(new[] { "senf-herald-thunder", "senf-herald-ice", "senf-herald-ash" }) && ((string[])SF("GolemIds")).SequenceEqual(golems) &&
           ((string[])SF("SkaldNames")).SequenceEqual(new[] { "Thunder Skald", "Rime Skald", "Ember Skald" }) &&
           ((string[])SF("GolemNames")).SequenceEqual(new[] { "Berg-Golem", "Muspel-Golem", "Hrim-Golem", "Elding-Golem" }), "Id- und Namenslisten in der Reihenfolge der Sorten");
        foreach (string[] a in B)
        {
            string text = (string)F(byId[a[0]], "Text");
            if (text.Any(c => c > 126)) Ok(false, a[0] + ": Text nur ASCII");
        }

        // ------------------------------------------------------------ 2) reine Rechnungen
        Ok((int)Call("SkaldKind", "senf-herald-thunder") == 0 && (int)Call("SkaldKind", "senf-herald-ice") == 1 && (int)Call("SkaldKind", "senf-herald-ash") == 2 &&
           (int)Call("SkaldKind", "senf-thunder-aura") == -1 && (int)Call("SkaldKind", (object)null) == -1, "SkaldKind: 0 Thunder, 1 Rime, 2 Ember, sonst -1");
        Ok((int)Call("GolemKind", "senf-golem-berg") == 0 && (int)Call("GolemKind", "senf-golem-elding") == 3 && (int)Call("GolemKind", "senf-ember-wights") == -1 &&
           (int)Call("GolemKind", (object)null) == -1, "GolemKind: 0 bis 3, sonst -1");
        Ok(Near(Fl("SkaldExtra", 10f, 100f, 0.06f), 6f) && Fl("SkaldExtra", 0f, 100f, 0.06f) == 0f && Fl("SkaldExtra", 10f, 100f, 0f) == 0f && Fl("SkaldExtra", 10f, 0f, 0.06f) == 0f &&
           Fl("SkaldExtra", -5f, 100f, 0.06f) == 0f, "SkaldExtra: 6 % des ganzen Treffers, nur wenn der Treffer die Schadensart hat");
        Ok((bool)Call("DirectHit", 2) && (bool)Call("DirectHit", 0) && !(bool)Call("DirectHit", 5) && !(bool)Call("DirectHit", 6) && !(bool)Call("DirectHit", 7) && !(bool)Call("DirectHit", 1),
           "DirectHit: PlayerHit (2) und Undefined (0), nicht Burning (5), Freezing (6), Poisoned (7), EnemyHit (1)");
        Ok((int)Call("SkaldFlags", true, false, false, false) == 1 && (int)Call("SkaldFlags", false, true, false, false) == 2 && (int)Call("SkaldFlags", false, false, true, false) == 4 &&
           (int)Call("SkaldFlags", false, false, false, true) == 8 && (int)Call("SkaldFlags", true, true, true, true) == 15, "SkaldFlags: 1 geschockt, 2 unterkuehlt, 4 DoT, 8 Boss");
        Ok((bool)Call("SkaldWants", 1, 1, 0f) && !(bool)Call("SkaldWants", 1, 2, 50f) && (bool)Call("SkaldWants", 2, 2, 0f) && !(bool)Call("SkaldWants", 2, 1, 0f) &&
           (bool)Call("SkaldWants", 4, 0, 5f) && !(bool)Call("SkaldWants", 4, 0, 0f) && !(bool)Call("SkaldWants", 4, 4, 5f) && !(bool)Call("SkaldWants", 0, 3, 5f) &&
           (bool)Call("SkaldWants", 7, 4, 0f) == false && (bool)Call("SkaldWants", 7, 5, 0f),
           "SkaldWants: Thunder braucht Schock, Rime Kaelte, Ember Ueberschuss aus einem echten Treffer (kein DoT); ohne Herold nichts");
        Ok(Near(Fl("Overkill", 20f, 50f, 100f), 30f) && Fl("Overkill", 50f, 50f, 100f) == 0f && Fl("Overkill", 50f, 20f, 100f) == 0f && Fl("Overkill", 0f, 50f, 100f) == 0f &&
           Near(Fl("Overkill", 10f, 99999f, 80f), 80f) && Fl("Overkill", 10f, 99999f, 0f) == 0f,
           "Overkill: Treffer minus Restleben, hoechstens das max. Leben des Toten (Zeit-Tod mit 99999 verbrennt nicht alles)");
        Ok(Near(Fl("StormGap", 2.7f, 4), 0.675f) && Near(Fl("StormGap", 2.7f, 0), 2.7f) && Near(Fl("StormGap", 0f, 4), 0.025f), "StormGap: Dauer durch Zahl der Blitze");
        Ok(Near(Fl("RimeBurst", 1000f, 0.08f, 1000f, false), 80f) && Near(Fl("RimeBurst", 1000f, 0.08f, 100f, false), 25f) && Near(Fl("RimeBurst", 1000f, 0.08f, 1000f, true), 40f) &&
           Fl("RimeBurst", 0f, 0.08f, 100f, false) == 0f, "RimeBurst: 8 % des Lebens des Toten, hoechstens 25 % des Ziels, Bosse die Haelfte");
        Ok((int)Call("GolemRoom", 0, false, 2) == 0 && (int)Call("GolemRoom", 1, false, 2) == 0 && (int)Call("GolemRoom", 2, false, 2) == 2 && (int)Call("GolemRoom", 1, true, 2) == 1 &&
           (int)Call("GolemRoom", 2, true, 2) == 1, "GolemRoom: ein Golem je Sorte (1), hoechstens zwei zugleich (2)");
        Ok((int)SF("GolemMax") == 2 && (int)SF("KindWight") == 4, "GolemMax 2, KindWight 4");
        string[] prefabs = (string[])SF("MinionPrefabs");
        Ok(prefabs.Length == 5 && (int)Call("MinionKindOf", "Senf_GolemBerg(Clone)") == 0 && (int)Call("MinionKindOf", "Senf_GolemMuspel(Clone)") == 1 &&
           (int)Call("MinionKindOf", "Senf_GolemHrim") == 2 && (int)Call("MinionKindOf", "Senf_GolemElding(Clone)") == 3 && (int)Call("MinionKindOf", "Senf_EmberWight(Clone)") == 4 &&
           (int)Call("MinionKindOf", "StoneGolem(Clone)") == -1 && (int)Call("MinionKindOf", "Senf_Pup(Clone)") == -1 && (int)Call("MinionKindOf", "Bat(Clone)") == -1 &&
           (int)Call("MinionKindOf", (object)null) == -1, "MinionKindOf: Sorte aus dem Objektnamen, fremde Kreaturen -1");
        Func<int, string, float> St = (k, f) => { object d = Call("MinionStrike", k, 40f); return (float)d.GetType().GetField(f).GetValue(d); };
        Func<int, float> Sum = k => St(k, "m_blunt") + St(k, "m_slash") + St(k, "m_pierce") + St(k, "m_fire") + St(k, "m_frost") + St(k, "m_lightning") + St(k, "m_poison") +
                                    St(k, "m_spirit") + St(k, "m_chop") + St(k, "m_pickaxe");
        Ok(St(0, "m_blunt") == 40f && St(1, "m_fire") == 40f && St(2, "m_frost") == 40f && St(3, "m_lightning") == 40f && St(4, "m_fire") == 20f && St(4, "m_spirit") == 20f &&
           Sum(0) == 40f && Sum(1) == 40f && Sum(2) == 40f && Sum(3) == 40f && Sum(4) == 40f && St(0, "m_chop") == 0f && St(0, "m_pickaxe") == 0f,
           "MinionStrike: Wucht / Feuer / Frost / Blitz, Wichte halb Feuer halb Geist, nie Holz- oder Spitzhackenschaden");
        object neg = Call("MinionStrike", 1, -5f);
        Ok((float)neg.GetType().GetField("m_fire").GetValue(neg) == 0f, "MinionStrike: nie negativ");

        // ------------------------------------------------------------ 3) PoV-IL 7.2.x und Valheim-IL
        var pm = ModuleDefinition.ReadModule(dll);
        var pt = pm.GetType(Plugin);
        Func<string, MethodDefinition> M = n => pt.Methods.FirstOrDefault(x => x.Name == n);
        Func<TypeDefinition, string, long> EV = (td, n) => { var f = td != null ? td.Fields.FirstOrDefault(x => x.Name == n) : null; return f != null && f.HasConstant ? Convert.ToInt64(f.Constant) : -1; };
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
            var stat = T("PassiveTree.Stat"); var form = T("PassiveTree.Form"); var mod = T("PassiveTree.Mod");
            Ok(EV(stat, "DamagePct") == 12 && EV(stat, "AttackSpeedPct") == 19 && EV(stat, "CritChance") == 25 && EV(stat, "CastSpeedPct") == 258,
               v + ": Stat DamagePct 12, AttackSpeedPct 19, CritChance 25, CastSpeedPct 258 (Golem-Buffs)");
            var la = PM("Valheiman.Api.Creatures", "LeaveAlone");
            Ok(la != null && la.IsStatic && la.IsPublic && la.Parameters.Count == 2 && la.Parameters[0].ParameterType.Name == "String" && la.Parameters[1].ParameterType.Name == "String",
               v + ": Api.Creatures." + Sig(la) + " (Golems und Wichte von PoVs Skalierung zahmer Kreaturen ausgenommen)");
            var modCtor = mod != null ? mod.Methods.FirstOrDefault(x => x.IsConstructor && x.Parameters.Count == 3 && x.Parameters[0].ParameterType.Name == "Stat" &&
                                                                         x.Parameters[1].ParameterType.Name == "Single" && x.Parameters[2].ParameterType.Name == "Boolean") : null;
            Ok(modCtor != null && modCtor.Parameters[2].Name == "more" && EV(form, "More") == 3 && Has(modCtor, "Form"), v + ": Mod(Stat, Single, Boolean more) setzt Form, Form.More = 3");
            // die vier Stats rechnet PoV auch ueber StatSet.MulOf (sonst waere "more" wirkungslos)
            var mulOf = PM("PassiveTree.StatSet", "MulOf");
            Ok(mulOf != null, v + ": StatSet." + Sig(mulOf) + " (Form More)");
            var received = PM("PassiveTree.Gems.GemAuras", "Received"); var encode = PM("PassiveTree.Gems.GemAuras", "Encode");
            Ok(received != null && received.IsStatic && received.Parameters.Count == 4 && received.Parameters[0].ParameterType.Name == "Int64" &&
               received.Parameters[1].ParameterType.Name == "String" && received.Parameters[2].ParameterType.Name == "String" && received.Parameters[3].ParameterType.Name == "Single" &&
               encode != null && encode.Parameters.Count == 1 && encode.Parameters[0].ParameterType.Name == "Mod[]" && encode.ReturnType.Name == "String",
               v + ": GemAuras." + Sig(received) + " und " + Sig(encode));
            var show = T("PassiveTree.TimedStatus") != null ? T("PassiveTree.TimedStatus").Methods.FirstOrDefault(x => x.Name == "Show" && x.Parameters.Count >= 10 && x.Parameters[4].ParameterType.Name == "Single") : null;
            var hide = PM("PassiveTree.TimedStatus", "Hide");
            Ok(show != null && show.IsStatic && show.Parameters[0].ParameterType.Name == "String" && show.Parameters[5].ParameterType.Name == "Boolean" && hide != null && hide.IsStatic &&
               hide.Parameters.Count == 1 && hide.Parameters[0].ParameterType.Name == "String", v + ": TimedStatus.Show (ab 10 Parameter, seconds an Stelle 5) und " + Sig(hide));
            var deal = PM("PassiveTree.Gems.GemHits", "Deal"); var periodic = PM("PassiveTree.Gems.GemHits", "DealPeriodic");
            Ok(deal != null && deal.Parameters.Count == 7 && deal.Parameters[0].ParameterType.Name == "Character" && deal.Parameters[1].ParameterType.Name == "Player" &&
               deal.Parameters[2].ParameterType.Name == "DamageTypes" && deal.Parameters[3].ParameterType.Name == "Vector3" && deal.Parameters[4].ParameterType.Name == "Node" &&
               deal.Parameters[5].ParameterType.Name == "Single" && deal.Parameters[6].ParameterType.Name == "Boolean", v + ": GemHits." + Sig(deal) + " (Blitze des Thunder Skald)");
            Ok(periodic != null && periodic.Parameters.Count == 5 && periodic.Parameters[2].ParameterType.Name == "DamageTypes" && periodic.Parameters[3].ParameterType.Name == "HitType" &&
               periodic.Parameters[4].ParameterType.Name == "Node", v + ": GemHits." + Sig(periodic) + " (Brennen des Ember Skald)");
            var weaponBase = PM("PassiveTree.Gems.GemRuntime", "WeaponBase"); var near = PM("PassiveTree.Gems.GemRuntime", "EnemiesNear");
            Ok(weaponBase != null && weaponBase.Parameters.Count == 2 && weaponBase.ReturnType.Name == "Single" && near != null && near.Parameters.Count == 3,
               v + ": GemRuntime." + Sig(weaponBase) + " und EnemiesNear");
            var netHas = PM("PassiveTree.DamageNet", "Has");
            Ok(netHas != null && netHas.IsStatic && netHas.Parameters.Count == 2 && netHas.Parameters[0].ParameterType.Name == "Character" && netHas.Parameters[1].ParameterType.Name == "Int32" &&
               netHas.ReturnType.Name == "Boolean" && Has(netHas, "s_statusEffectLightning") && Has(netHas, "s_statusEffectFrost"),
               v + ": DamageNet." + Sig(netHas) + " kennt Schock (Lightning) und Kaelte (Frost) auch bei fremden Gegnern");
            var mark = T("PassiveTree.Minions/Mark"); var prefab = PM("PassiveTree.Content", "Prefab");
            var ensure = PM("PassiveTree.EnemyDifficulty", "Ensure"); var scaled = PM("PassiveTree.EnemyDifficulty", "SetScaledMaxHealth");
            Ok(mark != null && prefab != null && prefab.IsStatic && prefab.Parameters.Count == 1 && prefab.Parameters[0].ParameterType.Name == "GameObject" && ensure != null &&
               ensure.Parameters.Count == 1 && scaled != null && scaled.Parameters.Count == 2 && scaled.Parameters[1].ParameterType.Name == "Single",
               v + ": Minions.Mark, Content." + Sig(prefab) + ", EnemyDifficulty.Ensure und " + Sig(scaled));
            var spares = T("PassiveTree.Minions/SparesBuildings");
            Ok(spares != null && spares.Methods.Any(x => x.Name == "Prefix" && x.Parameters.Any(q => q.ParameterType.Name == "WearNTear")), v + ": Minions.SparesBuildings (Kreaturen mit Marke schonen Bauten)");
            Ok(HasStr(T("PassiveTree.Gems.GemSummons"), "Bat"), v + ": Night Brood (GemSummons) klont ebenfalls 'Bat' (Vorbild der Ember Wights)");
            var bonus = PM("PassiveTree.CreatureBonuses", "MinionHealthFactor"); var bonusDmg = PM("PassiveTree.CreatureBonuses", "MinionDamageIncrease");
            Ok(bonus != null && bonus.ReturnType.Name == "Single" && bonusDmg != null, v + ": CreatureBonuses.MinionHealthFactor und MinionDamageIncrease (Leben und Biss der Minions)");
            var cue = T("PassiveTree.WaveFx/Cue");
            var cues = new Dictionary<string, long> { { "CrystalShatter", 10 }, { "GemFrostWave", 36 }, { "GemFireBurst", 37 }, { "GemCorpseFire", 38 }, { "GemSummon", 40 },
                                                      { "BladeHitFire", 67 }, { "StormBolt", 104 } };
            var wrong = cues.Where(c => EV(cue, c.Key) != c.Value).Select(c => c.Key).ToList();
            Ok(wrong.Count == 0, v + ": WaveFx.Cue-Zahlen der genutzten Effekte" + (wrong.Count > 0 ? " (anders: " + string.Join(",", wrong) + ")" : ""));
            var tag = T("PassiveTree.Gems.Tag");
            Ok(EV(tag, "Damage") == dmg && EV(tag, "Area") == area && EV(tag, "Duration") == dur && EV(tag, "Minion") == minion && EV(tag, "BuffAura") == buffAura &&
               EV(tag, "Lightning") == lightning && EV(tag, "Fire") == fire && EV(tag, "Cold") == cold && EV(tag, "Kill") == kill,
               v + ": Tag-Werte Damage, Area, Duration, Minion, BuffAura, Lightning, Fire, Cold, Kill");
        }
        Ok(stands > 0 || povs.Count == 0 || !povs.Any(x => (x.Contains("7.2.") || x.Contains("7.3.") || x.Contains("7.4.") || x.Contains("7.5.") || x.Contains("pov750"))), "PoV 7.2.x geprueft (" + stands + " Stand/Staende; aeltere PoV-Fassungen sind kein Ziel von 2.3)");
        Ok(povs.All(x => x.Contains("7.0.") || x.Contains("7.1.") || x.Contains("server-pov7") || x.Contains("7.2.") || x.Contains("7.3.") || x.Contains("7.4.") || x.Contains("7.5.") || x.Contains("pov750")), "jede uebergebene PoV-Fassung am Pfad erkannt (2.4.4: eine unbekannte Fassung wird nicht still ausgelassen)");

        string managed = dirs.Select(d => Path.Combine(d, "assembly_valheim.dll")).FirstOrDefault(File.Exists);
        Ok(managed != null, "assembly_valheim.dll gefunden");
        if (managed != null)
        {
            var vm = ModuleDefinition.ReadModule(managed);
            Func<string, TypeDefinition> VT = n => vm.GetTypes().FirstOrDefault(x => x.FullName == n);
            Func<TypeDefinition, string, FieldDefinition> VF = (t, n) => t != null ? t.Fields.FirstOrDefault(x => x.Name == n) : null;
            Func<TypeDefinition, string, MethodDefinition> VM = (t, n) => t != null ? t.Methods.FirstOrDefault(x => x.Name == n) : null;
            Func<TypeDefinition, string[], List<string>> Lost = (t, fields) => fields.Where(n => VF(t, n) == null || !VF(t, n).IsPublic).ToList();
            var chr = VT("Character"); var hd = VT("HitData");
            var damage = chr.Methods.FirstOrDefault(x => x.Name == "Damage" && x.Parameters.Count == 1);
            var rpcDamage = chr.Methods.FirstOrDefault(x => x.Name == "RPC_Damage" && x.Parameters.Count == 2);
            var apply = VM(chr, "ApplyDamage");
            Ok(damage != null && damage.Parameters[0].Name == "hit" && rpcDamage != null && rpcDamage.Parameters[1].Name == "hit" && rpcDamage.Parameters[0].ParameterType.Name == "Int64" &&
               apply != null && apply.Parameters.Count == 4 && apply.Parameters[0].Name == "hit" && chr.Methods.Count(x => x.Name == "ApplyDamage") == 1 &&
               chr.Methods.Count(x => x.Name == "OnDeath") == 1, "Valheim: Character.Damage(hit), RPC_Damage(sender, hit), ApplyDamage(hit, ...) und OnDeath je genau einmal");
            Ok(Has(apply, "GetTotalDamage") && Has(apply, "stfld HitData Character::m_lastHit") && !Has(apply, "Character::OnDeath") && Has(VM(chr, "CheckDeath"), "Character::OnDeath") &&
               !Has(rpcDamage, "Character::OnDeath") && Has(rpcDamage, "Character::ApplyDamage"),
               "Valheim: ApplyDamage rechnet mit GetTotalDamage und merkt m_lastHit; der Tod folgt erst in CheckDeath (nach unserem Postfix)");
            var hitType = VT("HitData/HitType");
            Ok(EV(hitType, "Undefined") == 0 && EV(hitType, "EnemyHit") == 1 && EV(hitType, "PlayerHit") == 2 && EV(hitType, "Burning") == 5 && EV(hitType, "Freezing") == 6 &&
               EV(hitType, "Poisoned") == 7 && VF(hd, "m_hitType") != null && VF(hd, "m_attacker") != null, "Valheim: HitData.HitType Undefined 0, EnemyHit 1, PlayerHit 2, Burning 5, Freezing 6, Poisoned 7");
            var seman = VT("SEMan");
            Ok(VF(seman, "s_statusEffectLightning") != null && VF(seman, "s_statusEffectFrost") != null && VF(seman, "s_statusEffectLightning").IsStatic, "Valheim: SEMan.s_statusEffectLightning/Frost");
            var lostChr = Lost(chr, new[] { "m_faction", "m_name", "m_boss", "m_defeatSetGlobalKey", "m_deathEffects" });
            Ok(lostChr.Count == 0 && EV(VT("Character/Faction"), "PlayerSpawned") == 11 && VF(VT("EffectList/EffectData"), "m_inheritParentScale") != null &&
               VF(VT("EffectList"), "m_effectPrefabs") != null, "Valheim: Character.m_faction/m_name/m_boss/m_defeatSetGlobalKey/m_deathEffects, Faction.PlayerSpawned 11, EffectData.m_inheritParentScale" +
               (lostChr.Count > 0 ? " (fehlt " + string.Join(",", lostChr) + ")" : ""));
            var lostAi = Lost(VT("MonsterAI"), new[] { "m_sleeping", "m_wakeupRange", "m_noiseWakeup", "m_fallAsleepDistance", "m_wakeUpDelayMin", "m_wakeUpDelayMax", "m_enableHuntPlayer",
                                                        "m_attackPlayerObjects", "m_fleeIfLowHealth", "m_fleeIfNotAlerted" });
            lostAi.AddRange(Lost(VT("BaseAI"), new[] { "m_pathAgentType", "m_avoidFire", "m_afraidOfFire" }));
            var follow = VM(VT("MonsterAI"), "SetFollowTarget");
            Ok(lostAi.Count == 0 && VM(VT("MonsterAI"), "MakeTame") != null && follow != null && follow.Parameters.Count == 1 && follow.Parameters[0].ParameterType.Name == "GameObject" &&
               VM(VT("MonsterAI"), "GetFollowTarget") != null && EV(VT("Pathfinding/AgentType"), "Humanoid") == 1,
               "Valheim: MonsterAI-Felder fuer den wachen Klon, MakeTame, SetFollowTarget(GameObject), AgentType.Humanoid 1" + (lostAi.Count > 0 ? " (fehlt " + string.Join(",", lostAi) + ")" : ""));
            Ok(Has(VM(VT("MonsterAI"), "Awake"), "IsSleeping") || Has(VM(VT("MonsterAI"), "Start"), "IsSleeping") || VM(VT("MonsterAI"), "IsSleeping") != null,
               "Valheim: MonsterAI.IsSleeping (liest s_sleeping mit m_sleeping als Vorgabe)");
            var ctd = VT("CharacterTimedDestruction");
            Ok(ctd != null && ctd.Methods.Any(x => x.Name == "Trigger" && x.Parameters.Count == 1 && x.Parameters[0].ParameterType.Name == "Single") && VF(ctd, "m_triggerOnAwake") != null &&
               VF(ctd, "m_timeoutMin") != null && VF(ctd, "m_timeoutMax") != null, "Valheim: CharacterTimedDestruction.Trigger(float), m_triggerOnAwake, m_timeoutMin/Max");
            var zdoMan = VT("ZDOMan"); var scene = VT("ZNetScene");
            Ok(VF(VT("ZNetView"), "m_persistent") != null && Has(VM(zdoMan, "RemovePeer"), "RemoveOrphanNonPersistentZDOS") && Has(VM(scene, "RemoveObjects"), "get_Persistent") &&
               Has(VM(scene, "RemoveObjects"), "DestroyZDO") && Has(VM(zdoMan, "ReleaseNearbyZDOS"), "get_Persistent") && VM(VT("ZNetView"), "ClaimOwnership") != null,
               "Valheim: nicht dauerhafte ZDOs raeumt der Server beim Abmelden ab (RemovePeer), der Besitzer ausserhalb seines Bereichs (RemoveObjects); kein Besitzerwechsel (ReleaseNearbyZDOS)");
            Ok(Has(VM(zdoMan, "RemoveOrphanNonPersistentZDOS"), "get_Persistent") && Has(VM(zdoMan, "RemoveOrphanNonPersistentZDOS"), "IsPeerConnected"),
               "Valheim: RemoveOrphanNonPersistentZDOS prueft Persistent und ob der Besitzer noch verbunden ist");
            var hum = VT("Humanoid");
            var lostHum = Lost(hum, new[] { "m_defaultItems", "m_randomWeapon", "m_randomArmor", "m_randomShield", "m_randomSets", "m_randomItems" });
            Ok(lostHum.Count == 0 && VF(VT("Humanoid/ItemSet"), "m_items") != null && VF(VT("Humanoid/RandomItem"), "m_prefab") != null && Has(VM(hum, "PickupPrefab"), "Instantiate") &&
               Has(VM(VT("ItemDrop"), "Awake"), "GetItemPrefab"),
               "Valheim: Humanoid-Ausruestung (m_defaultItems, m_random*), PickupPrefab nimmt eine Instanz des Prefabs, ItemDrop.Awake findet das Original ueber den Namen" +
               (lostHum.Count > 0 ? " (fehlt " + string.Join(",", lostHum) + ")" : ""));
            var shared = VT("ItemDrop/ItemData/SharedData"); var attack = VT("Attack");
            var lostItem = Lost(shared, new[] { "m_damages", "m_damagesPerLevel", "m_attackForce", "m_aiAttackRange", "m_aiAttackRangeMin", "m_attack", "m_secondaryAttack" });
            lostItem.AddRange(Lost(attack, new[] { "m_attackRange", "m_attackHeight", "m_attackOffset", "m_attackRayWidth", "m_attackRayWidthCharExtra", "m_attackHeightChar1", "m_attackHeightChar2" }));
            Ok(lostItem.Count == 0 && Has(VM(attack, "DoMeleeAttack"), "ItemDrop/ItemData::GetDamage") && !Has(VM(attack, "DoMeleeAttack"), "GetTotalDamage"),
               "Valheim: SharedData- und Attack-Felder der Golem-Angriffe; der Nahkampf nimmt den Schaden aus dem Gegenstand" + (lostItem.Count > 0 ? " (fehlt " + string.Join(",", lostItem) + ")" : ""));
            var dt = VT("HitData/DamageTypes");
            Ok(Lost(dt, new[] { "m_blunt", "m_slash", "m_pierce", "m_chop", "m_pickaxe", "m_fire", "m_frost", "m_lightning", "m_poison", "m_spirit" }).Count == 0, "Valheim: HitData.DamageTypes mit allen zehn Arten");
            // Prefabs, die geklont werden (Namen aus dem Asset-Verzeichnis des Spiels)
            string manifest = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(managed)), "StreamingAssets", "SoftRef", "manifest_extended");
            if (File.Exists(manifest))
            {
                string all = System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(manifest));
                var gone = new[] { "/StoneGolem.prefab", "/Bat.prefab", "/Surtling.prefab" }.Where(n => all.IndexOf(n, StringComparison.Ordinal) < 0).ToList();
                Ok(gone.Count == 0, "Valheim-Assets: StoneGolem, Bat und Surtling sind Prefabs des Spiels" + (gone.Count > 0 ? " (fehlt " + string.Join(",", gone) + ")" : ""));
            }
            else Console.WriteLine("  --   Asset-Verzeichnis nicht gefunden (" + manifest + "), Prefab-Namen ungeprueft");
            string physics = dirs.Select(d => Path.Combine(d, "UnityEngine.PhysicsModule.dll")).FirstOrDefault(File.Exists);
            if (physics != null)
            {
                var rb = ModuleDefinition.ReadModule(physics).GetType("UnityEngine.Rigidbody");
                Ok(rb != null && rb.Methods.Any(x => x.Name == "set_linearVelocity"), "Unity: Rigidbody.linearVelocity (Zurueckholen des Golems)");
            }
        }

        // ------------------------------------------------------------ 4) Einbau
        Ok(Has(M("InitEffects"), "InitGems23B") && Has(M("Gems23Tick"), "Gems23BTick") && Has(M("Update"), "Gems23Tick"), "InitGems23B aus InitEffects, Gems23BTick aus Gems23Tick (Update)");
        Ok(Has(M("Scene23BPostfix"), "LeaveAlone23B") && Has(M("LeaveAlone23B"), "Valheiman.Api.Creatures") && Has(M("LeaveAlone23B"), "MinionPrefabs"),
           "Golems und Wichte: LeaveAlone je Prefab, einmal, vor dem Anlegen der Prefabs");
        Ok(Has(M("AshTick"), "noCrit23") && Has(M("Seal23Prefix"), "noCrit23") && Has(M("Seal23Prefix"), "mNoCrit"), "Ember Skald: Tick ohne Krit-Wurf, ohne Knoten");
        var run = M("RunOwn");
        Ok(Has(run, "SummonGolem") && Has(run, "SummonWights") && Has(run, "Tier23On"), "RunOwn: Golems und Ember Wights, hinter dem Stufenschalter");
        Ok(Has(M("ZonePulse"), "Skald23BPulse") && !Has(M("Skald23BPulse"), "zonesNow"), "Herolde: Wert aus dem Aura-Puls (ZonePulse), nichts im Zonen-Text des ZDO");
        Ok(Has(M("MakeAuraDef"), "Contains"), "MakeAuraDef: eine Aura mit eigenem 'radius' bekommt keinen zweiten");
        var init = M("InitGems23B");
        var patches = new[] { "Skald23BHitPrefix", "Skald23BApplyPrefix", "Skald23BApplyPostfix", "Death23BPrefix", "Scene23BPostfix", "Minion23BHitPrefix" };
        var lost = patches.Where(n => M(n) == null || !HasIn(pt, "InitGems23B", "ldstr " + n)).ToList();
        Ok(lost.Count == 0, "sechs Patches eingehaengt" + (lost.Count > 0 ? " (fehlt " + string.Join(",", lost) + ")" : ""));
        Ok(Seq(init, "ldstr Skald23BHitPrefix", "ldc.i4 301", 6), "Skald23BHitPrefix laeuft mit Prioritaet 301 (nach PoVs Skalierung mit 400, vor Hit23Prefix mit 300)");
        Ok(Seq(init, "ldstr Minion23BHitPrefix", "ldc.i4 801", 6), "Minion23BHitPrefix laeuft mit Prioritaet First + 1 (vor PackDamagePrefix)");
        var names = new Dictionary<string, string[]>
        {
            { "Skald23BHitPrefix", new[] { "__instance", "hit" } }, { "Skald23BApplyPrefix", new[] { "__instance", "__state" } },
            { "Skald23BApplyPostfix", new[] { "__instance", "hit", "__state" } }, { "Death23BPrefix", new[] { "__instance" } },
            { "Scene23BPostfix", new[] { "__instance" } }, { "Minion23BHitPrefix", new[] { "__instance", "hit" } }
        };
        var badNames = names.Where(kv => M(kv.Key) == null || !M(kv.Key).Parameters.Select(x => x.Name).SequenceEqual(kv.Value)).Select(kv => kv.Key).ToList();
        Ok(badNames.Count == 0 && M("Skald23BApplyPrefix").Parameters[1].IsOut && M("Skald23BApplyPrefix").ReturnType.Name == "Void" && M("Skald23BHitPrefix").ReturnType.Name == "Void" &&
           M("Minion23BHitPrefix").ReturnType.Name == "Void" && M("Death23BPrefix").ReturnType.Name == "Void",
           "Parameternamen der Patches wie die Originale, kein Patch ueberspringt das Original" + (badNames.Count > 0 ? " (anders: " + string.Join(",", badNames) + ")" : ""));
        Ok(!Has(M("Skald23BHitPrefix"), "::Damage(") && !Has(M("Skald23BApplyPostfix"), "::Damage(") && !Has(M("Death23BPrefix"), "::Damage(") && !Has(M("OnSkald23B"), "::Damage(") &&
           !Has(M("Death23BPrefix"), "mDeal") && !Has(M("OnSkald23B"), "mDeal") && !Has(M("Minion23BHitPrefix"), "::Damage("),
           "kein Damage im Damage: Prefixe, Tod und Kill-Meldung setzen nur Zustand");
        Ok(Has(M("OnSkald23B"), "gems22Pending") && Has(M("OnSkald23B"), "StormStart") && Has(M("Gems23BTick"), "StormTick") && Has(M("Gems23BTick"), "AshTick"),
           "Kill-Wirkungen laufen im naechsten Update (gems22Pending, StormTick, AshTick)");
        Ok(Has(M("Skald23BHitPrefix"), "inSkald23B") && Has(M("Skald23BHitPrefix"), "inCopy23") && Has(M("StormTick"), "inSkald23B") && Has(M("RimeShatter"), "inSkald23B") &&
           Has(M("Skald23BHitPrefix"), "DirectHit") && Has(M("Skald23BHitPrefix"), "IsEnemy"),
           "Herolde: Zusatz nur auf echte Treffer gegen Gegner, nicht auf die eigenen Blitze, das Zerspringen oder Kopien der Stufe A");
        Ok(Has(M("Death23BPrefix"), "IsOwner") && Has(M("Death23BPrefix"), "senf.skald") && Has(M("Death23BPrefix"), "SkaldWants") && Has(M("Death23BPrefix"), "s_statusEffectLightning") &&
           Has(M("Death23BPrefix"), "s_statusEffectFrost") && Has(M("Death23BPrefix"), "SendSkald") && Has(M("SendSkald"), "senfdeckel_GemSkald") && Has(M("EnsureRpc23B"), "senfdeckel_GemSkald") &&
           Has(M("Gems23BTick"), "EnsureRpc23B") && Has(M("Gems23BTick"), "senf.skald"),
           "Herolde: Tod beim Besitzer des Ziels, Meldung nur an Spieler mit Herold (senf.skald im Spieler-ZDO), RPC in jedem Update angemeldet");
        Ok(Has(M("StormTick"), "mDeal") && Has(M("StormTick"), "boltAt") && Has(M("OnSkald23B"), "boltAt") && Has(M("StormStart"), "mWeaponBase") && Has(M("StormTick"), "Struck"),
           "Thunder Skald: Blitze ueber GemHits.Deal, jeder Gegner hoechstens einmal je Sturm, Kills der eigenen Blitze starten keinen neuen Sturm");
        Ok(Has(M("RimeShatter"), "RimeBurst") && Has(M("RimeShatter"), "FoesNear") && Seq(M("RimeShatter"), "ldarg.1", "FoesNear", 8) && Has(M("RimeShatter"), "IsBoss") &&
           Has(M("RimeShatter"), "stsfld System.Boolean " + Plugin + "::inCopy23"),
           "Rime Skald: fester Frosttreffer mit Deckel (ohne die Treffer-Wirkungen der Stufe A, inCopy23), Suche vom Fuss des Toten, Bosse die Haelfte");
        Ok(Has(M("AshBurn"), "burns") && Has(M("AshTick"), "Periodic23") && Has(M("Skald23BApplyPostfix"), "Overkill") && Has(M("Skald23BApplyPrefix"), "ashNear"),
           "Ember Skald: Ueberschuss aus ApplyDamage (nur wenn ein Ember Skald in der Naehe ist), Brennen ueber GemHits.DealPeriodic");
        var setup = M("MinionPrefabSetup");
        Ok(Has(setup, "CharacterDrop") && Has(setup, "DestroyImmediate") && Has(setup, "m_persistent") && Has(setup, "tMarkComp") && Has(setup, "m_faction") &&
           Has(setup, "m_sleeping") && Has(setup, "m_defeatSetGlobalKey") && Has(setup, "GolemItems") && Has(setup, "m_inheritParentScale"),
           "Prefabs: ohne CharacterDrop (keine Beute), nicht dauerhaft, PoV-Minion-Marke, Fraktion PlayerSpawned, Golem wach, eigene Angriffe");
        Ok(Has(M("GolemItem"), "m_damages") && Has(M("GolemItem"), "m_damagesPerLevel") && Has(M("GolemItem"), "set_name") && Has(M("GolemItem"), "Instantiate") &&
           Has(M("GolemReachOf"), "m_attackRange") && !Has(M("GolemItem"), "ObjectDB") && !Has(M("GolemItem"), "m_chop") && !Has(M("GolemItem"), "m_pickaxe"),
           "Golem-Angriffe: Kopien mit neuem Schaden (nur 1 Wucht als Platzhalter, also 0 Holz und 0 Spitzhacke), das Original in ObjectDB bleibt unveraendert");
        Ok(Has(M("Scene23BPostfix"), "StoneGolem") && Has(M("Scene23BPostfix"), "ldstr Bat") && Has(M("Scene23BPostfix"), "mContentPrefab") && Has(M("Scene23BPostfix"), "summonShelf") &&
           Has(M("BorrowFlames"), "Surtling") && Has(M("BorrowFlames"), "UnityEngine.ParticleSystem"),
           "Prefabs: Golems aus StoneGolem, Wichte aus Bat (wie Night Brood), Flammen vom Surtling nur als Partikel");
        Ok(Has(M("SummonGolem"), "senf.pup.owner") && Has(M("SummonWights"), "senf.pup.owner") && Has(M("SummonGolem"), "senf.b23.hit") && Has(M("SummonWights"), "senf.b23.hit") &&
           Has(M("Minion23BHitPrefix"), "senf.b23.hit") && Has(M("Minion23BHitPrefix"), "MinionStrike") && Has(M("Minion23BHitPrefix"), "MinionKindOf"),
           "Minions: Halter-Schluessel senf.pup.owner (Death-Song), Schlag und Biss als Zahl im ZDO, ersetzt beim Besitzer des Ziels");
        Ok(Has(M("SummonGolem"), "GolemRoom") && Has(M("SummonGolem"), "ownReady") && Has(M("GolemEnd"), "ownReady") && !Has(M("SummonGolem"), "Resting") &&
           Has(M("Death23BPrefix"), "Died") && Has(M("SummonGolem"), "SetTamed") && Has(M("SummonGolem"), "MakeTame") && Has(M("SummonGolem"), "SetFollowTarget") &&
           !Has(M("SummonGolem"), "CharacterTimedDestruction"),
           "Golems: ein Golem je Sorte und hoechstens zwei (GolemRoom), Ruhezeit erst ab dem Tod (OnDeath beim Halter), zahm und folgend, ohne Zeitablauf");
        Ok(Has(M("GolemBeat"), "mReceived") && Has(M("GolemBeat"), "Heal") && Has(M("GolemBeat"), "GolemStatus") && Has(M("GolemBeat"), "GemWorks23B") && Has(M("GolemBeat"), "Tier23On") &&
           Has(M("GolemBeat"), "GolemRecallNow") && Has(M("GolemEnd"), "mStatusHide23B") && Has(M("GolemPayload"), "cMod") && Has(M("GolemPayload"), "ldc.i4.1"),
           "Golem-Buff: nur beim Halter, im Sekundentakt solange der Golem lebt (GemAuras.Received mit Mod 'more', Berg heilt direkt), Status endet mit dem Golem");
        Ok(Has(M("SummonWights"), "Trigger") && Has(M("SummonWights"), "Dismiss23B") && Has(M("SummonWights"), "MinionHealthFactor") && Has(M("Dismiss23B"), "ZNetScene") &&
           !Has(M("Dismiss23B"), "ItemDrop"), "Ember Wights: Dauer ueber CharacterTimedDestruction.Trigger, ueber dem Limit gehen die aeltesten ohne Tod");
        Ok(HasIn(pt, "Gems23BTick", "Clear") && Has(M("Gems23BTick"), "get_instance"), "neue Welt: Zustand der Stufe B wird geleert");
        foreach (string n in new[] { "Skald23BHitPrefix", "Skald23BApplyPostfix", "Death23BPrefix", "OnSkald23B", "Minion23BHitPrefix", "Gems23BTick", "Scene23BPostfix", "GolemItem", "BorrowFlames" })
        {
            var md = M(n);
            if (md == null || !md.HasBody || !md.Body.HasExceptionHandlers) Ok(false, n + ": faengt Ausnahmen (nie eine Ausnahme im Spiel)");
        }
        Ok(true, "Patches, Update und Prefab-Aufbau fangen Ausnahmen (jede Abweichung steht als FALSCH darueber)");
        // je Gem eine Diagnosezeile
        var diag = new Dictionary<string, string[]>
        {
            { "Thunder Skald", new[] { "StormStart", "StormEnd" } }, { "Rime Skald", new[] { "RimeShatter" } }, { "Ember Skald", new[] { "AshBurn", "AshTick" } },
            { "Golem gerufen", new[] { "SummonGolem" } }, { "Wichte gerufen", new[] { "SummonWights" } }, { "Schlaege des Golems", new[] { "MinionHitsFlush" } },
            { "Bisse der Wichte", new[] { "MinionHitsFlush" } }
        };
        var noDiag = diag.Where(kv => kv.Value.Any(fn => !HasIn(pt, fn, kv.Key))).Select(kv => kv.Key).ToList();
        Ok(noDiag.Count == 0 && HasIn(pt, "Skald23BHitPrefix", "[Gem-Diag] ") && HasIn(pt, "StormStart", "[Gem-Diag] ") && HasIn(pt, "RimeShatter", "[Gem-Diag] ") &&
           HasIn(pt, "AshBurn", "[Gem-Diag] ") && HasIn(pt, "SummonGolem", "[Gem-Diag] ") && HasIn(pt, "SummonWights", "[Gem-Diag] ") && HasIn(pt, "MinionHitsFlush", "[Gem-Diag] ") &&
           HasIn(pt, "GolemRecallNow", "[Gem-Diag] ") && Has(M("GolemEnd"), "GemDiag") && Has(M("Skald23BHitPrefix"), "SkaldNames"),
           "je Gem der Stufe B eine Zeile [Gem-Diag] am Ausloeseweg" + (noDiag.Count > 0 ? " (fehlt " + string.Join(",", noDiag) + ")" : ""));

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

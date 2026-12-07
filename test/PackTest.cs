// Offline-Pruefung des Gem-Pakets 1.6.0 (PoVGemLevels.Pack.cs), Stufe 1: Datentabellen (Auren, Reserven, Looks, Supports),
// Uncut Aura Gem (Opens, IsUncut), Loot-Einbau mit Ersatz-Katalog, Werte der Effekt-Supports auf Ersatz-SupportMods,
// Zonen-Text. PoVs eigene Typen laden offline nicht (Tunables/Player); der Test setzt deshalb Ersatz-Felder ein.
// Bauen: csc /target:exe /platform:x64 /r:<BepInEx.dll> PackTest.cs ; Aufruf: PackTest.exe <Plugin-DLL> <Suchordner...>
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;

public sealed class FakeDef { public int Role; public string Id; public float P(string s) { return 0f; } }
public sealed class FakeMods { public float DamageMore = 1f, CooldownMore = 1f, CostMore = 1f, AreaInc = 0f; }
public sealed class FakeGi { public object Def; public int Rank = 1; public string Iid; }
public sealed class FakeNode { public object Gem; public List<object> Supports = new List<object>(); public FakeMods Mods = new FakeMods(); }
public sealed class FakeCur { public string Id, Family; public float Weight; public int Tier; }
public sealed class FakeEnt { public string Id; public float Weight; }
public sealed class FakeTab { public string Id; public List<FakeEnt> Entries = new List<FakeEnt>(); }

public static class FakeLoot
{
    public static List<FakeCur> Currency = new List<FakeCur>();
    public static List<FakeTab> Tables = new List<FakeTab>();
}

public static class PackTest
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    const BindingFlags I = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static Type p;
    static int bad, cases;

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

    static object F(object o, string name) { return o.GetType().GetField(name, I).GetValue(o); }
    static object SF(string name) { return p.GetField(name, S).GetValue(null); }
    static void SetSF(string name, object v) { p.GetField(name, S).SetValue(null, v); }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string[] args)
    {
        Assembly pl = Assembly.LoadFrom(args[0]);
        p = pl.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin", true);
        SetSF("log", new BepInEx.Logging.ManualLogSource("test"));
        string path = Path.Combine(Path.GetTempPath(), "povgemlevels-packtest.cfg");
        if (File.Exists(path)) File.Delete(path);
        var cfg = new ConfigFile(path, false);
        p.GetMethod("BindConfig", S).Invoke(null, new object[] { cfg });

        // 1) Tabellen
        var auras = (Array)SF("Auras");
        var reserves = (Array)SF("Reserves");
        var looks = (Array)SF("Looks");
        var supports = (Array)SF("Supports");
        string fireId = (string)p.GetField("FireId", S).GetValue(null);
        var reserveIds = new HashSet<string>();
        foreach (object r in reserves) reserveIds.Add((string)F(r, "Id"));
        var lookIds = new HashSet<string>();
        foreach (object l in looks) lookIds.Add((string)F(l, "Id"));
        int missRes = 0, missLook = 0, zones = 0, empty = 0;
        foreach (object a in auras)
        {
            string id = (string)F(a, "Id");
            if (!reserveIds.Contains(id)) { missRes++; Console.WriteLine("    ohne Reserve: " + id); }
            if (!lookIds.Contains(id)) { missLook++; Console.WriteLine("    ohne Look: " + id); }
            bool zone = Convert.ToInt32(F(a, "Zone")) != 0;
            if (zone) zones++;
            if (!zone && ((IList)F(a, "ModStats")).Count == 0) { empty++; Console.WriteLine("    weder Stat noch Zone: " + id); }
        }
        Ok(auras.Length == 36 && missRes == 0 && missLook == 0 && empty == 0,
           "Auren " + auras.Length + " (erwartet 23 + 9 + 1 Rime Mantle + 3 Herolde der Stufe B aus 2.3), jede mit fester Reserve und eigenem Look; Zonen-Auren " + zones);
        Ok(zones == 9, "Zonen-Auren: Dread Presence, Fimbulwinter, Thunder Circle, Hearthfire Cloak, Calm Waters, Rime Mantle, Thunder/Rime/Ember Skald (" + zones + ")");
        Ok(looks.Length == 37 && looks.Length <= 64 && lookIds.Contains(fireId), "Looks " + looks.Length + " (36 Auren + Living Pyre), Maske passt in 64 Bit");
        Ok(reserves.Length == 9 + 37, "Reserve-Zeilen " + reserves.Length + " (9 PoV + 37 eigene)");
        int eff = 0;
        foreach (object s in supports)
        {
            bool fe = (bool)s.GetType().GetProperty("ForEffects", I).GetValue(s, null);
            long acc = (long)F(s, "Accepts"); // 2.0.0: 64-Bit-Tags (PoV 7)
            if (fe) { eff++; if (acc == 512) Console.WriteLine("    Effekt-Support mit Aura-Tags: " + F(s, "Id")); }
        }
        int anyAura = 0;
        foreach (object s in supports) if ((bool)s.GetType().GetProperty("AnyAura", I).GetValue(s, null)) anyAura++;
        Ok(supports.Length == 19 && eff == 9 && anyAura == 2, // Stufe 5: + Thousand Edges, Phantom Host; 2.3.0: + Splintering Blow, Twin Ravens, Thread-Cutter; Stufe C: + Starkad's Fury
           "Supports " + supports.Length + ", davon Effekt-Supports " + eff + " (Frost und Storm Infusion getrennt, Thousand Edges, Phantom Host), an jeder Aura " + anyAura + " (Quiet Mind, Tempered Facet)");

        // 2) Uncut Aura Gem: Opens und IsUncut
        SetSF("fDefRole", typeof(FakeDef).GetField("Role"));
        SetSF("uncutMade", true);
        var auraDef = new FakeDef { Role = 3, Id = "rune-aura" };
        var effectDef = new FakeDef { Role = 1, Id = "effect-fire" };
        MethodInfo opens = p.GetMethod("OpensAura", S);
        Func<string, object, bool, bool> O = (uncut, g, pov) => { var a = new object[] { uncut, g, pov }; opens.Invoke(null, a); return (bool)a[2]; };
        Ok(O("PT_GemUncutAura", auraDef, false), "Uncut Aura Gem oeffnet eine Aura");
        Ok(!O("PT_GemUncutAura", effectDef, false), "Uncut Aura Gem oeffnet keinen Effekt");
        Ok(!O("PT_GemUncutEffect", auraDef, true), "Uncut Effect Gem oeffnet keine Aura mehr (PoV sagte ja)");
        Ok(O("PT_GemUncutEffect", effectDef, true), "Uncut Effect Gem oeffnet weiter Effekte und Flueche");
        Ok(O("PT_GemUncutTrigger", auraDef, false) == false, "Uncut Trigger Gem bleibt wie bei PoV");
        var cfgAura = (ConfigEntry<bool>)SF("cfgAuraUncut");
        cfgAura.Value = false;
        Ok(O("PT_GemUncutEffect", auraDef, true), "Schalter aus: Uncut Effect Gem oeffnet Auren wie bis 1.5.0");
        Ok(O("PT_GemUncutAura", auraDef, false), "Schalter aus: Uncut Aura Gem oeffnet trotzdem Auren");
        cfgAura.Value = true;
        SetSF("uncutMade", false);
        Ok(O("PT_GemUncutEffect", auraDef, true), "Rohstein nicht angelegt (PoV geaendert): Auren bleiben beim Uncut Effect Gem");
        SetSF("uncutMade", true);
        var isu = new object[] { "PT_GemUncutAura", false };
        p.GetMethod("IsUncutPostfix", S).Invoke(null, isu);
        Ok((bool)isu[1], "IsUncut(PT_GemUncutAura) = true (Rang beim Drop, Rechtsklick, Haendler-Waehrung)");

        // 3) Loot mit Ersatz-Katalog
        FakeLoot.Currency.Add(new FakeCur { Id = "PT_GemUncutTrigger", Family = "skill-gems", Weight = 110 });
        FakeLoot.Currency.Add(new FakeCur { Id = "PT_GemUncutEffect", Family = "skill-gems", Weight = 130, Tier = 1 });
        FakeLoot.Currency.Add(new FakeCur { Id = "PT_GemUncutSupport", Family = "skill-gems", Weight = 130 });
        FakeLoot.Currency.Add(new FakeCur { Id = "PT_GemPatternChisel", Family = "skill-gems", Weight = 70 });
        FakeLoot.Currency.Add(new FakeCur { Id = "PT_RuneX", Family = "runes", Weight = 500 });
        var tg = new FakeTab { Id = "treasure-gems" };
        tg.Entries.Add(new FakeEnt { Id = "PT_GemUncutTrigger", Weight = 110 });
        tg.Entries.Add(new FakeEnt { Id = "PT_GemUncutEffect", Weight = 130 });
        var tj = new FakeTab { Id = "treasure-jewels" };
        tj.Entries.Add(new FakeEnt { Id = "PT_Jewel", Weight = 5 });
        FakeLoot.Tables.Add(tg);
        FakeLoot.Tables.Add(tj);
        SetSF("fLootCurrency", typeof(FakeLoot).GetField("Currency"));
        SetSF("fLootTables", typeof(FakeLoot).GetField("Tables"));
        SetSF("fCurId", typeof(FakeCur).GetField("Id"));
        SetSF("fCurWeight", typeof(FakeCur).GetField("Weight"));
        SetSF("fCurFamily", typeof(FakeCur).GetField("Family"));
        SetSF("fTabId", typeof(FakeTab).GetField("Id"));
        SetSF("fTabEntries", typeof(FakeTab).GetField("Entries"));
        SetSF("fEntId", typeof(FakeEnt).GetField("Id"));
        SetSF("fEntWeight", typeof(FakeEnt).GetField("Weight"));
        MethodInfo add = p.GetMethod("AddAuraLoot", S);
        add.Invoke(null, null);
        add.Invoke(null, null); // zweimal: darf nichts doppeln
        FakeCur mine = FakeLoot.Currency.Find(c => c.Id == "PT_GemUncutAura");
        int count = FakeLoot.Currency.FindAll(c => c.Id == "PT_GemUncutAura").Count;
        Ok(mine != null && count == 1 && mine.Family == "skill-gems" && mine.Weight == 130f && mine.Tier == 1,
           "Waehrungs-Pool: eine neue Zeile, Kopie des Uncut Effect Gem (Familie skill-gems, Tier 1, Gewicht 130), auch nach zweitem Laden");
        Ok(FakeLoot.Currency.Find(c => c.Id == "PT_GemUncutEffect").Weight == 130f, "Uncut Effect Gem behaelt Gewicht 130");
        Ok(tg.Entries.FindAll(e => e.Id == "PT_GemUncutAura").Count == 1 && tg.Entries.Find(e => e.Id == "PT_GemUncutAura").Weight == 130f &&
           tj.Entries.Count == 1, "Schatzkarte treasure-gems bekommt den Uncut Aura Gem (130), Tabellen ohne Uncut Effect Gem bleiben");
        string shares = (string)p.GetMethod("FamilyShares", S).Invoke(null, new object[] { FakeLoot.Currency });
        Console.WriteLine("  Anteile: " + shares);
        Ok(shares.Contains("29,5") || shares.Contains("29.5"), "Familie skill-gems: Uncut Effect vorher 130/440 = 29,5 %");
        ((ConfigEntry<float>)SF("cfgAuraUncutWeight")).Value = 50f;
        Ok(mine.Weight == 50f && tg.Entries.Find(e => e.Id == "PT_GemUncutAura").Weight == 50f, "Config-Gewicht 50 (wie vom Server synchronisiert) wirkt sofort");

        // 4) Effekt-Supports auf Ersatz-SupportMods
        SetSF("fDamageMore", typeof(FakeMods).GetField("DamageMore"));
        SetSF("fCooldownMore", typeof(FakeMods).GetField("CooldownMore"));
        SetSF("fCostMore", typeof(FakeMods).GetField("CostMore"));
        SetSF("fAreaInc", typeof(FakeMods).GetField("AreaInc"));
        MethodInfo on = p.GetMethod("PackSupportOn", S);
        Func<string, float, float, FakeMods> Sup = (id, b, d) =>
        {
            object spec = null;
            foreach (object s in supports) if ((string)F(s, "Id") == id) spec = s;
            var m = new FakeMods();
            on.Invoke(null, new object[] { spec, b, d, m });
            return m;
        };
        FakeMods hm = Sup("senf-hair-trigger", 0.25f, 0.5f);
        Ok(Math.Abs(hm.CostMore - 1.5f) < 0.001f && hm.CooldownMore == 1f, "Hair Trigger: Kosten x1,5 (Ruhezeit-Kuerzung kommt nach PoVs Fire)");
        FakeMods tw = Sup("senf-twin-echo", 0.4f, 0.3f);
        Ok(Math.Abs(tw.CooldownMore - 1.3f) < 0.001f, "Twin Echo: Trigger ruht 30 % laenger");
        FakeMods nf = Sup("senf-narrow-focus", 0.25f, 0.3f);
        Ok(Math.Abs(nf.DamageMore - 1.25f) < 0.001f && Math.Abs(nf.AreaInc + 0.3f) < 0.001f, "Narrow Focus: 25 % mehr Schaden, 30 % weniger Flaeche");
        FakeMods kf = Sup("senf-keen-facet", 0.05f, 0.1f);
        Ok(Math.Abs(kf.DamageMore - 0.9f) < 0.001f, "Keen Facet: 10 % weniger Schaden (Krit beim Treffer)");
        FakeMods ab = Sup("senf-afterburn", 0.1f, 0.15f);
        Ok(Math.Abs(ab.DamageMore - 0.85f) < 0.001f, "Afterburn: 15 % weniger Sofortschaden");
        FakeMods fi = Sup("senf-frost-infusion", 0f, 0f);
        Ok(fi.DamageMore == 1f && fi.CooldownMore == 1f && fi.CostMore == 1f, "Frost Infusion: keine Werte-Aenderung (Umwandlung beim Treffer)");
        FakeMods te = Sup("senf-thousand-edges", 2f, 0.15f);
        Ok(Math.Abs(te.DamageMore - 0.85f) < 0.001f, "Thousand Edges: 15 % weniger Schaden je Stern");
        FakeMods ph = Sup("senf-phantom-host", 1f, 0.2f);
        Ok(Math.Abs(ph.DamageMore - 0.8f) < 0.001f, "Phantom Host: 20 % weniger Schaden je Pfeil");

        // 5) Zonen-Text
        var zs = (Array)p.GetMethod("ParseZones", S).Invoke(null, new object[] { "1,8,0.08,0;2,10.5,0.112,1;x;4,8,1,0" });
        Ok(zs.Length == 3 && Convert.ToInt32(F(zs.GetValue(0), "Kind")) == 1 && Math.Abs((float)F(zs.GetValue(1), "Value") - 0.112f) < 0.0001f &&
           (bool)F(zs.GetValue(1), "Self") && Math.Abs((float)F(zs.GetValue(1), "Radius") - 10.5f) < 0.001f,
           "Zonen-Text: Dread 8 m 8 %, Winter 10,5 m 11,2 % nur Traeger, kaputter Teil uebersprungen, Hearth");

        Ok(((Array)p.GetMethod("ParseZones", S).Invoke(null, new object[] { "6,8,0.1,0" })).Length == 1, "Zonen-Text: Raven's Cry (Art 6) wird gelesen");

        // 6) Stufe 2: Effekte und Flueche (Tabellen, Texte)
        var effects = (Array)SF("Effects");
        var curses = (Array)SF("CurseSpecs");
        var ids = new HashSet<string>();
        int dup = 0;
        foreach (Array arr in new[] { auras, supports, effects, curses })
            foreach (object o in arr) if (!ids.Add((string)F(o, "Id"))) { dup++; Console.WriteLine("    doppelte Id: " + F(o, "Id")); }
        Ok(effects.Length == 31 && curses.Length == 9 && dup == 0, // 2.2.0: +4 Effekte, +2 Flueche; 2.3.0 Stufe A: +7 Effekte, +4 Marken; Stufe B: +5 (4 Golems, Ember Wights); Stufe D: +2 (Gleipnir Snare, Nithing Pole)
           "Effekte " + effects.Length + ", Flueche " + curses.Length + ", alle Ids eindeutig");
        int holes = 0;
        foreach (object fx in effects) holes += Holes((string)F(fx, "Text"), (IList)F(fx, "Params"), (string)F(fx, "Id"));
        foreach (object c in curses)
        {
            var have = new List<string> { (string)F(c, "Param"), "duration", "boss" };
            foreach (object x in (IList)F(c, "Extras")) have.Add((string)x); // 2.3.0: Zusatzwerte der Marken
            holes += Holes((string)F(c, "Text"), have, (string)F(c, "Id"));
        }
        foreach (object s in supports)
        {
            var have = new List<string>();
            foreach (string n in new[] { "Benefit", "Drawback", "Extra" }) { var v = F(s, n) as string; if (v != null) have.Add(v); }
            if ((string)F(s, "Id") == "senf-starkad") have.AddRange((string[])SF("StarkadMoreNames")); // 2.3 Stufe C: weitere Werte ueber StarkadNums
            holes += Holes((string)F(s, "Text"), have, (string)F(s, "Id"));
        }
        Ok(holes == 0, "jeder {Wert} in den Texten hat einen Param (sonst zeigt PoV die Klammer)");
        int noCtx = 0;
        foreach (object fx in effects)
        {
            int needs = (int)F(fx, "Needs"), any = (int)F(fx, "Any");
            bool fits = false;
            foreach (int prov in new[] { 15, 143, 23, 38, 102 }) // Hit, Crit, Block/Parry, KillBurning, KillBleeding
                if ((prov & needs) == needs && (any == 0 || (prov & any) != 0)) fits = true;
            if (!fits) { noCtx++; Console.WriteLine("    kein PoV-Trigger liefert: " + F(fx, "Id")); }
        }
        Ok(noCtx == 0, "jeder Effekt passt an mindestens einen PoV-Trigger (Kontexte)");

        // 7) Tempered Facet: Hoechstlevel je Gem
        int gemMax = (int)SF("gemMax");
        var tempered = (HashSet<string>)SF("temperedIids");
        tempered.Add("gem-A");
        MethodInfo maxFor = p.GetMethod("MaxForIid", S);
        Func<string, int> M = iid => (int)maxFor.Invoke(null, new object[] { iid });
        MethodInfo lvlFrom = p.GetMethod("GemLevelFromXp", S, null, new[] { typeof(float), typeof(int), typeof(float).MakeByRefType(), typeof(float).MakeByRefType() }, null);
        Func<float, int, int> L = (xp, max) => (int)lvlFrom.Invoke(null, new object[] { xp, max, 0f, 0f });
        Ok(M("gem-A") == gemMax + 5 && M("gem-B") == gemMax, "Tempered Facet: verbundene Aura bis " + M("gem-A") + ", andere bis " + M("gem-B"));
        Ok(L(1e9f, gemMax + 5) == gemMax + 5 && L(1e9f, gemMax) == gemMax, "XP-Tabelle reicht bis Level " + (gemMax + 5) + ", ohne Facet bleibt es bei " + gemMax);
        ((ConfigEntry<int>)SF("cfgTemperBonus")).Value = 0;
        Ok(M("gem-A") == gemMax, "Tempered Facet: Config 0 Level (vom Server) schaltet ihn ab");
        ((ConfigEntry<int>)SF("cfgTemperBonus")).Value = 5;
        tempered.Clear();

        // 8) Quiet Mind: Reserve auf Ersatz-Knoten (Tailwind, fest 25 Eitr)
        SetSF("nodeGem", (Func<object, object>)(n => ((FakeNode)n).Gem));
        SetSF("giDef", (Func<object, object>)(g => ((FakeGi)g).Def));
        SetSF("giRank", (Func<object, int>)(g => ((FakeGi)g).Rank));
        SetSF("giIid", (Func<object, string>)(g => ((FakeGi)g).Iid));
        SetSF("defId", (Func<object, string>)(d => ((FakeDef)d).Id));
        SetSF("fNodeSupports", typeof(FakeNode).GetField("Supports"));
        SetSF("fNodeMods", typeof(FakeNode).GetField("Mods"));
        SetSF("mDefP", typeof(FakeDef).GetMethod("P"));
        SetSF("mCatValue", typeof(PackTest).GetMethod("FakeValue", S));
        var quiet = new FakeDef { Role = 2, Id = "senf-quiet-mind" };
        SetSF("quietDef", quiet);
        var node = new FakeNode { Gem = new FakeGi { Def = new FakeDef { Role = 3, Id = "senf-tailwind-aura" }, Iid = "aura-1" } };
        MethodInfo resPost = p.GetMethod("ReservePostfix", S);
        Func<float, float> R = eff2 => { var a = new object[] { node, eff2, 100f, 0f }; resPost.Invoke(null, a); return (float)a[3]; };
        Ok(Math.Abs(R(0f) - 25f) < 0.01f, "ohne Quiet Mind: Tailwind reserviert fest 25 (" + R(0f) + ")");
        node.Supports.Add(new FakeNode { Gem = new FakeGi { Def = quiet, Rank = 1 } });
        fakeValue = 0.10f;
        Ok(Math.Abs(R(0f) - 22.5f) < 0.01f, "Quiet Mind 10 %: 22,5 (" + R(0f) + ")");
        fakeValue = 0.60f;
        Ok(Math.Abs(R(0f) - 15f) < 0.01f, "Quiet Mind mit hohem Level: hoechstens 40 % weniger = 15 (" + R(0f) + ")");
        ((ConfigEntry<float>)SF("cfgQuietMax")).Value = 0.5f;
        Ok(Math.Abs(R(0f) - 12.5f) < 0.01f, "Deckel 50 % (Config): nie unter die Haelfte des festen Werts = 12,5 (" + R(0f) + ")");
        ((ConfigEntry<float>)SF("cfgQuietMax")).Value = 0.4f;
        Ok(Math.Abs(R(0.6f) - 10f) < 0.01f, "schon unter der Haelfte (Effizienz 60 % aus dem Baum): Quiet Mind senkt nicht weiter, hebt nicht an = 10 (" + R(0.6f) + ")");
        node.Supports.Add(new FakeNode { Gem = new FakeGi { Def = quiet, Rank = 1 } });
        fakeValue = 0.10f;
        Ok(Math.Abs(R(0f) - 22.5f) < 0.01f, "zwei Quiet Mind stapeln nicht (" + R(0f) + ")");

        // 9) Support-Regeln: Quiet Mind und Tempered Facet an jeder Aura, an keinem Effekt
        var byDef = (IDictionary)SF("supportByDef");
        object qmSpec = null;
        foreach (object s in supports) if ((string)F(s, "Id") == "senf-quiet-mind") qmSpec = s;
        byDef[quiet] = qmSpec;
        MethodInfo supPost = p.GetMethod("SupportsPostfix", S);
        Func<object, bool, bool> SP = (target, pov) => { var a = new object[] { quiet, target, pov }; supPost.Invoke(null, a); return (bool)a[2]; };
        Ok(SP(new FakeDef { Role = 3, Id = "plague-aura" }, false) && SP(new FakeDef { Role = 3, Id = "senf-dread-aura" }, false),
           "Quiet Mind passt an PoV-Auren ohne BuffAura-Tag und an Zonen-Auren");
        Ok(!SP(new FakeDef { Role = 1, Id = "effect-fire" }, true) && !SP(new FakeDef { Role = 0, Id = "trigger-hit" }, true), "Quiet Mind passt an keinen Effekt und keinen Trigger");
        // Stufe 5: Thousand Edges nur an Wraith Stars, Phantom Host nur an Phantom Bows
        var teDef = new FakeDef { Role = 2, Id = "senf-thousand-edges" };
        var phDef = new FakeDef { Role = 2, Id = "senf-phantom-host" };
        foreach (object s in supports)
        {
            if ((string)F(s, "Id") == teDef.Id) byDef[teDef] = s;
            if ((string)F(s, "Id") == phDef.Id) byDef[phDef] = s;
        }
        Func<object, string, bool> SP2 = (sup, target) => { var a = new object[] { sup, new FakeDef { Role = 1, Id = target }, true }; supPost.Invoke(null, a); return (bool)a[2]; };
        Ok(byDef.Contains(teDef) && SP2(teDef, "senf-wraith-stars") && SP2(teDef, "senf-einherjar-blades") && !SP2(teDef, "senf-phantom-bows") &&
           !SP2(teDef, "senf-hail-of-shafts"), "Thousand Edges passt nur an Wraith Stars und Einherjar Blades");
        Ok(byDef.Contains(phDef) && SP2(phDef, "senf-phantom-bows") && !SP2(phDef, "senf-wraith-stars") && !SP2(phDef, "effect-fire"),
           "Phantom Host passt nur an Phantom Bows");
        byDef.Remove(teDef);
        byDef.Remove(phDef);
        MethodInfo starN = p.GetMethod("StarCount", S), bowN = p.GetMethod("BowCount", S), arrowN = p.GetMethod("ArrowCount", S);
        Func<int, int, int, int> SN = (b, x, r) => (int)starN.Invoke(null, new object[] { b, x, r });
        Ok(SN(3, 0, 0) == 3 && SN(3, 0, 1) == 5 && SN(3, 0, 2) == 5 && SN(3, 0, 3) == 6 && SN(3, 0, 5) == 7 && SN(3, 0, 20) == 7 && SN(3, 1, 5) == 8 && SN(3, 5, 25) == 8,
           "Wraith Stars: 3, mit Thousand Edges +2 / +3 (Rang 3) / +4 (Rang 5 und Level), Deckel 8");
        MethodInfo edgeB = p.GetMethod("EdgesBlades", S);
        Func<int, int> EB = r => (int)edgeB.Invoke(null, new object[] { r });
        Ok(EB(0) == 0 && EB(1) == 1 && EB(4) == 1 && EB(5) == 2 && EB(20) == 2, "Thousand Edges an Einherjar Blades: +1 Schwert, ab Rang 5 +2");
        Func<int, int> BN = h => (int)bowN.Invoke(null, new object[] { h });
        Func<int, int, int> AN = (h, x) => (int)arrowN.Invoke(null, new object[] { h, x });
        Ok(BN(0) == 1 && BN(1) == 2 && BN(5) == 3 && AN(0, 0) == 1 && AN(1, 0) == 2 && AN(1, 1) == 3 && AN(5, 4) == 3 && AN(0, 2) == 3,
           "Phantom Bows: 1 Bogen, Host +1 (Rang 5 +2), Pfeile 1 + Host + Branching, Deckel 3");
        byDef.Remove(quiet);

        // 10) Stufe 3: Trigger (Tabelle, Ereignis-Nummern, Texte, Kontexte, Ruhezeit mit Rang)
        var triggers = (Array)SF("Triggers");
        int tdup = 0;
        var events = new HashSet<int>();
        foreach (object t in triggers)
        {
            if (!ids.Add((string)F(t, "Id"))) { tdup++; Console.WriteLine("    doppelte Id: " + F(t, "Id")); }
            events.Add((int)F(t, "Event"));
        }
        bool evOk = events.Count == triggers.Length;
        foreach (int ev in events) if (ev < 101) evOk = false; // PoV nutzt 1..6
        Ok(triggers.Length == 15 && tdup == 0 && evOk, // 2.2.0: Ragnar's Destiny (112); 2.3.0: Death-Song (113), Seidr Chant (114); Stufe D: Runestone (115)
           "Trigger " + triggers.Length + ", Ids eindeutig, Ereignisse 101.." + (100 + triggers.Length) + " ohne Ueberschneidung mit PoV");
        int tholes = 0;
        foreach (object t in triggers)
        {
            var have = new List<string> { "gain", "energy", "cooldown" };
            foreach (object x in (IList)F(t, "Extras")) have.Add((string)x); // 2.3.0 Stufe D: Zusatzwerte (Runestone)
            tholes += Holes((string)F(t, "Text"), have, (string)F(t, "Id"));
        }
        Ok(tholes == 0, "Trigger-Texte (2.0.0 Energie): nur {gain}, {energy}, {cooldown} und die Zusatzwerte des Triggers");
        int starved = 0;
        foreach (object t in triggers)
        {
            int prov = (int)F(t, "Provides"), fed = 0;
            foreach (object fx in effects)
            {
                int needs = (int)F(fx, "Needs"), any = (int)F(fx, "Any");
                if ((prov & needs) == needs && (any == 0 || (prov & any) != 0)) fed++;
            }
            if (fed == 0) { starved++; Console.WriteLine("    kein eigener Effekt passt an: " + F(t, "Id")); }
        }
        Ok(starved == 0, "jeder neue Trigger kann mindestens einen der neuen Effekte ausloesen (Kontexte)");
        int badTags = 0;
        foreach (object t in triggers)
        {
            long tagv = (long)F(t, "Tags");
            if (tagv != 1048576 && tagv != 2097152 && tagv != 5242880 && tagv != 16777216 && tagv != 128 && tagv != (16777216L | 33554432L) &&
                tagv != 2147483648L) { badTags++; Console.WriteLine("    unbekannte Tags: " + F(t, "Id")); } // Stufe D: Construct (Runestone)
            float gain = (float)F(t, "Gain"), cd = (float)F(t, "Cooldown"); // 2.0.0: Energie je Ereignis statt Chance und Kosten
            if (gain <= 0f || gain > 100f || cd <= 0f || cd > 30f) { badTags++; Console.WriteLine("    Werte ausserhalb PoVs Rahmen: " + F(t, "Id")); }
        }
        Ok(badTags == 0, "Trigger-Tags wie PoVs Trigger (Attack, Block, Kill, Spell; 2.3: Minion, Spell|Channeling), Energie 1..100 je Ereignis, Ruhezeit bis 30 s");
        var tByDef = (IDictionary)SF("triggerByDef");
        object lastStand = null, onKill = null;
        foreach (object t in triggers)
        {
            if ((string)F(t, "Id") == "senf-last-stand") lastStand = t;
            if ((string)F(t, "Id") == "senf-on-kill") onKill = t;
        }
        var dLast = new FakeDef { Role = 0, Id = "senf-last-stand" };
        var dKill = new FakeDef { Role = 0, Id = "senf-on-kill" };
        tByDef[dLast] = lastStand;
        tByDef[dKill] = onKill;
        SetSF("mRank", typeof(PackTest).GetMethod("FakeRank", S));
        MethodInfo restScale = p.GetMethod("RankRestScale", S);
        Func<object, int, float> RS = (d, rank) => (float)restScale.Invoke(null, new object[] { d, new FakeGi { Def = d, Rank = rank } });
        Ok(Math.Abs(RS(dLast, 3) - 1f / 1.2f) < 0.001f && Math.Abs(RS(dLast, 1) - 1f) < 0.001f,
           "Last Stand: Ruhezeit mit Rang kuerzer (Rang 3: 30 s -> " + (30f * RS(dLast, 3)).ToString("0.0") + " s)");
        Ok(RS(dKill, 3) == 1f && RS(new FakeDef { Role = 0, Id = "trigger-hit" }, 3) == 1f, "On Kill und PoV-Trigger: Ruhezeit bleibt (kein RankRest)");
        tByDef.Clear();
        SetSF("mRank", null);

        Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle)" : "FEHLER: " + bad + " von " + cases);
        return bad;
    }

    static float fakeValue = 0.1f;
    static float FakeValue(object def, string param, int rank) { return fakeValue; }
    static float FakeRank(float b, int rank) { return b * (1f + 0.1f * (rank - 1)); } // wie PoVs Rang 5 = 1,4

    static int Holes(string text, IList have, string id)
    {
        int n = 0, at = 0;
        while ((at = text.IndexOf('{', at)) >= 0)
        {
            int end = text.IndexOf('}', at);
            if (end < 0) break;
            string key = text.Substring(at + 1, end - at - 1);
            if (!have.Contains(key)) { n++; Console.WriteLine("    " + id + ": {" + key + "} ohne Param"); }
            at = end + 1;
        }
        return n;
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

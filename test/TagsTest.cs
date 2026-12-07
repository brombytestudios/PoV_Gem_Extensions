// Offline-Pruefung 2.3.5 (Auftrag Hauptchat 07.12.2026): PoV 7.3.0 macht GemDef.Tags vom Feld zur Property. GE 2.3.4 legte
// deshalb unter 7.3.0 keinen der 15 Trigger-Gems an, und die Suite blieb gruen, weil kein Test die Anlage ausfuehrte.
// Dieser Test fuehrt GEs echten Code gegen PoVs echte GemDef aus (System.Reflection, die PoV-DLL wird geladen):
// (1) PovField bindet GemDef.Tags als Feld (bis 7.2.1) oder Property (ab 7.3.0); Schreiben und Lesen an einer echten GemDef,
// (2) MakeTriggerDefs laeuft durch und legt alle Trigger an (Tags, CustomEvent, Zahlenwerte). PoVs Katalog (GemCatalog.T,
//     Find) laedt unter .NET Framework nicht; an seine Stelle tritt hier ein Ersatz, der eine echte GemDef zurueckgibt.
//     Dass GemCatalog.T in PoV existiert, wird getrennt an den Metadaten geprueft,
// (3) SupportsPostfix (Splintering Blow, Twin Ravens, Thread-Cutter) und Starkad23CSupportsPostfix mit echten GemDefs,
// (4) BindSpellDef und SpellTypedDef, (5) Getter<T>/Setter<T> ueber Feld und Property,
// (6) laute Meldung: fehlt GemDef.Tags, steht ein Fehler mit "TRIGGER-GEMS FEHLEN" und "GemDef.Tags" im Log.
// Eine DLL, bei der Trigger fehlen, endet hier mit Exit 1 (Gegenprobe: GE 2.3.4 gegen PoV 7.3.0).
// Bauen: csc /target:exe /platform:x64 /r:<BepInEx.dll> TagsTest.cs
// Aufruf: TagsTest.exe <Plugin-DLL> <PoV-DLL> <Suchordner...> (BepInEx\core, Jotunn, ...\Managed, PoV-Ordner)
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Logging;

public static class FakeCat
{
    public static Type DefType;
    public static int Made;
    // wie GemCatalog.T(string id, string name, TriggerEvent on, Ctx provides, string glyph, string text)
    public static object T(string id, string name, object on, object provides, string glyph, string text)
    {
        object d = Activator.CreateInstance(DefType);
        Put(d, "Id", id); Put(d, "Name", name); Put(d, "Event", on); Put(d, "Provides", provides); Put(d, "Glyph", glyph); Put(d, "Text", text);
        Made++;
        return d;
    }
    public static object Find(string id) { return null; }
    static void Put(object d, string f, object v)
    {
        FieldInfo fi = DefType.GetField(f, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if (fi != null) fi.SetValue(d, v);
    }
}

// Eine "GemDef" ohne Tags: so sah PoV 7.3.0 fuer GE 2.3.4 aus
public class FakeDefNoTags { public string Id, CustomEvent; }

public static class TagsTest
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    const BindingFlags I = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    const string Plugin = "Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin";
    static int bad, cases;
    const long Raven = 137438953472L; // PoV 7.3.0: Tag.Raven (2^37)
    static Type p, tDef, tTag;
    static readonly List<string> logged = new List<string>();

    static int Main(string[] args)
    {
        for (int i = 2; i < args.Length; i++) dirs.Add(args[i]);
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

    static FieldInfo PF(string name) { return p.GetField(name, S); }
    static bool Has(string name) { return PF(name) != null; }
    static void Set(string name, object v) { FieldInfo f = PF(name); if (f == null) throw new MissingFieldException(Plugin, name); f.SetValue(null, v); }
    static object Get(string name) { FieldInfo f = PF(name); if (f == null) throw new MissingFieldException(Plugin, name); return f.GetValue(null); }
    static object Call(string m, params object[] a)
    {
        MethodInfo mi = p.GetMethod(m, S);
        if (mi == null) throw new MissingMethodException(Plugin, m);
        try { return mi.Invoke(null, a); }
        catch (TargetInvocationException e) { throw e.InnerException ?? e; }
    }
    static MethodInfo Generic(string name)
    {
        foreach (MethodInfo m in p.GetMethods(S)) if (m.Name == name && m.IsGenericMethodDefinition && m.GetParameters().Length == 1) return m;
        throw new MissingMethodException(Plugin, name);
    }
    static long ConstL(string name) { return Convert.ToInt64(PF(name).GetRawConstantValue()); }

    // GEs eigene Suche (ab 2.3.5 PovField), sonst wie GE bis 2.3.4: nur Felder
    static FieldInfo Bind(Type t, string name)
    {
        MethodInfo pf = p.GetMethod("PovField", S);
        if (pf != null) return (FieldInfo)pf.Invoke(null, new object[] { t, name });
        for (Type c = t; c != null; c = c.BaseType) { FieldInfo f = c.GetField(name, S | I | BindingFlags.DeclaredOnly); if (f != null) return f; }
        return null;
    }

    static object NewDef(string id, int role, long tags)
    {
        object d = Activator.CreateInstance(tDef);
        tDef.GetField("Id").SetValue(d, id);
        FieldInfo fRole = tDef.GetField("Role");
        fRole.SetValue(d, Enum.ToObject(fRole.FieldType, role));
        RawSetTags(d, tags);
        return d;
    }

    // Tags roh, ohne GE: Feld Tags (bis 7.2.1) oder Feld OwnTags (ab 7.3.0)
    static FieldInfo RawTags() { return tDef.GetField("Tags", I) ?? tDef.GetField("OwnTags", I); }
    static void RawSetTags(object d, long tags) { RawTags().SetValue(d, Enum.ToObject(tTag, tags)); }
    static long RawGetTags(object d) { return Convert.ToInt64(RawTags().GetValue(d)); }

    static bool Postfix(string method, object support, object target, bool start)
    {
        MethodInfo mi = p.GetMethod(method, S);
        if (mi == null) throw new MissingMethodException(Plugin, method);
        object[] a = { support, target, start };
        mi.Invoke(null, a);
        return (bool)a[2];
    }

    static int Body(string[] args)
    {
        Assembly pov = Assembly.LoadFrom(args[1]);
        Assembly pl = Assembly.LoadFrom(args[0]);
        p = pl.GetType(Plugin, true);
        string ver = (string)p.GetField("PluginVersion").GetRawConstantValue();
        tDef = pov.GetType("PassiveTree.Gems.GemDef", true);
        tTag = pov.GetType("PassiveTree.Gems.Tag", true);
        Type tCtx = pov.GetType("PassiveTree.Gems.Ctx", true);
        Type tCatReal = pov.GetType("PassiveTree.Gems.GemCatalog", true);
        Type tRows = pov.GetType("PassiveTree.Gems.GemTagRows", false);
        bool rawField = tDef.GetField("Tags", I) != null, rawProp = tDef.GetProperty("Tags", I) != null;
        string povVer = "?";
        try { povVer = (string)pov.GetType("PassiveTree.Plugin", true).GetField("VERSION", S).GetRawConstantValue(); } catch (Exception) { }
        Console.WriteLine("TagsTest: GE " + ver + " gegen PoV " + povVer + " (GemDef.Tags: " + (rawField ? "Feld" : rawProp ? "Property" : "FEHLT") + ")");

        var src = new ManualLogSource("test");
        src.LogEvent += delegate(object s, LogEventArgs e) { logged.Add(e.Level + ": " + e.Data); };
        Set("log", src);

        // ---------------------------------------------------------------- (1) Bindung und Zugriff
        Console.WriteLine("(1) GemDef.Tags binden, schreiben, lesen");
        Ok(rawField || rawProp, "PoV: GemDef.Tags gibt es als Feld oder Property");
        FieldInfo fTags = Bind(tDef, "Tags");
        Ok(fTags != null, "GE findet GemDef.Tags" + (p.GetMethod("PovField", S) != null ? " ueber PovField" : " (GE vor 2.3.5: nur Feld-Suche)"));
        if (p.GetMethod("MemberKind", S) != null)
            Ok((string)Call("MemberKind", fTags) == (rawField ? "Feld" : "Property"), "MemberKind = " + Call("MemberKind", fTags));
        if (tRows != null) tRows.GetField("Test", S).SetValue(null, (bool?)false); // PoVs eigener Testschalter: Heralds() ohne Spielstand
        if (fTags != null)
        {
            object d = Activator.CreateInstance(tDef);
            long want = 5242880L;
            fTags.SetValue(d, Enum.ToObject(tTag, want));
            Ok(RawGetTags(d) == want, "Schreiben ueber GE kommt in PoVs Feld " + RawTags().Name + " an (" + RawGetTags(d) + ")");
            RawSetTags(d, 1048576L);
            Ok(Convert.ToInt64(fTags.GetValue(d)) == 1048576L, "Lesen ueber GE liefert den rohen Wert (" + Convert.ToInt64(fTags.GetValue(d)) + ")");
            Ok(fTags.FieldType == tTag, "FieldType = " + fTags.FieldType.Name);
            if (tRows != null)
            {
                // 7.3.0: get_Tags = GemTagRows.Of(OwnTags). Projektil-Gems (Bit 8) ohne Raven-Tag fragen dort den Spielstand (Heralds,
                // UnityEngine.Time): das laeuft offline nicht. Mit Raven-Tag gibt Of den Wert unveraendert zurueck.
                RawSetTags(d, 8L | Raven);
                Ok(Convert.ToInt64(fTags.GetValue(d)) == (8L | Raven), "ab 7.3.0 liest GE ueber get_Tags (Projektil mit Raven-Tag: " + Convert.ToInt64(fTags.GetValue(d)) + ")");
            }
        }
        // andere Felder bleiben echte Felder
        foreach (string n in new[] { "Id", "Role", "CustomEvent", "Takes", "Flavor", "NotInDrops", "Level", "Params", "Accepts" })
        {
            FieldInfo f = Bind(tDef, n);
            Ok(f != null && f.GetType().Name != "PropField", "GemDef." + n + " ist ein Feld");
        }

        // ---------------------------------------------------------------- (2) Trigger-Anlage
        Console.WriteLine("(2) MakeTriggerDefs");
        MethodInfo realT = null;
        foreach (MethodInfo m in tCatReal.GetMethods(S)) if (m.Name == "T") { if (realT != null) realT = null; else realT = m; }
        Ok(realT != null && realT.GetParameters().Length == 6, "PoV: GemCatalog.T gibt es genau einmal, mit 6 Parametern");
        Type tEvT = pov.GetType("PassiveTree.Gems.TriggerEvent", true);
        Ok(Enum.IsDefined(tEvT, 7) && Enum.GetName(tEvT, 7) == "Custom", "PoV: TriggerEvent.Custom = 7");
        Ok(Bind(tDef, "CustomEvent") != null, "PoV: GemDef.CustomEvent");

        FakeCat.DefType = tDef;
        FieldInfo fId = tDef.GetField("Id");
        Set("tGemDef", tDef); Set("tTag", tTag); Set("tCtx", tCtx); Set("tCat", typeof(FakeCat));
        Set("mCatFind", typeof(FakeCat).GetMethod("Find"));
        Set("mDefNum", tDef.GetMethod("Num", I));
        Set("fDefFlavor", Bind(tDef, "Flavor")); Set("fDefNotInDrops", Bind(tDef, "NotInDrops"));
        Set("fDefBossKey", Bind(tDef, "BossKey")); Set("fDefBossName", Bind(tDef, "BossName")); Set("fDefLevel", Bind(tDef, "Level"));
        Set("defId", (Func<object, string>)(d => (string)fId.GetValue(d)));
        Array specs = (Array)Get("Triggers");
        Type tSpec = specs.GetType().GetElementType();
        FieldInfo sId = tSpec.GetField("Id"), sTags = tSpec.GetField("Tags"), sGain = tSpec.GetField("Gain");
        var fresh = new List<object>();
        logged.Clear();
        Call("MakeTriggerDefs", fresh);
        Ok(fresh.Count == specs.Length, "Trigger angelegt: " + fresh.Count + "/" + specs.Length);
        Ok(FakeCat.Made == specs.Length, "Katalog-Ersatz " + FakeCat.Made + "-mal gerufen");
        IList packFresh = (IList)Get("packFresh");
        Ok(packFresh.Count == specs.Length, "packFresh: " + packFresh.Count + " Paare (daraus wird triggerByDef)");
        var byId = new Dictionary<string, object>();
        foreach (object d in fresh) byId[(string)fId.GetValue(d)] = d;
        int tagsOk = 0, evOk = 0, numOk = 0;
        FieldInfo fCustom = tDef.GetField("CustomEvent"), fParams = tDef.GetField("Params");
        var wrong = new List<string>();
        foreach (object s in specs)
        {
            string id = (string)sId.GetValue(s);
            object d;
            if (!byId.TryGetValue(id, out d)) { wrong.Add(id + " fehlt"); continue; }
            long want = Convert.ToInt64(sTags.GetValue(s));
            if (RawGetTags(d) == want) tagsOk++; else wrong.Add(id + " Tags " + RawGetTags(d) + " statt " + want);
            if ((string)fCustom.GetValue(d) == id) evOk++; else wrong.Add(id + " CustomEvent");
            var have = new Dictionary<string, float>();
            foreach (object kv in (IEnumerable)fParams.GetValue(d))
                have[(string)kv.GetType().GetProperty("Key").GetValue(kv, null)] = (float)kv.GetType().GetProperty("Value").GetValue(kv, null);
            float gain;
            if (have.TryGetValue("gain", out gain) && gain == (float)sGain.GetValue(s) && have.ContainsKey("energy") && have.ContainsKey("cooldown") &&
                have.ContainsKey("capacity")) numOk++;
            else wrong.Add(id + " Zahlenwerte");
        }
        Ok(tagsOk == specs.Length, "Tags wie in der Tabelle: " + tagsOk + "/" + specs.Length);
        Ok(evOk == specs.Length, "CustomEvent = Gem-Id: " + evOk + "/" + specs.Length);
        Ok(numOk == specs.Length, "gain, energy, cooldown, capacity gesetzt: " + numOk + "/" + specs.Length);
        foreach (string w in wrong) Console.WriteLine("         " + w);
        Ok(specs.Length == 15, "Tabelle hat 15 Trigger (" + specs.Length + ")");
        bool anyLoud = false;
        foreach (string l in logged) if (l.StartsWith("Error") || l.StartsWith("Warning")) { anyLoud = true; Console.WriteLine("         Log: " + l); }
        Ok(!anyLoud, "keine Warnung und kein Fehler im Log bei der Anlage");

        // ---------------------------------------------------------------- (3) Support-Regeln
        Console.WriteLine("(3) Support-Regeln mit echten GemDefs");
        long melee = ConstL("TagMelee"), hit = ConstL("TagHit"), area = ConstL("TagArea"), minion = ConstL("TagMinion"), proj = ConstL("TagProjectile");
        if (tRows != null) proj |= Raven; // siehe (1): ohne Raven-Tag fragt PoVs Getter den Spielstand
        int roleAura = Convert.ToInt32(PF("RoleAura").GetRawConstantValue());
        Set("fDefRole", Bind(tDef, "Role"));
        Array sups = (Array)Get("Supports");
        FieldInfo kKind = sups.GetType().GetElementType().GetField("Kind");
        IDictionary supportByDef = (IDictionary)Get("supportByDef");
        var supDef = new Dictionary<string, object>();
        foreach (object s in sups)
        {
            string k = kKind.GetValue(s).ToString();
            if (k != "SplinteringBlow" && k != "TwinRavens" && k != "ThreadCutter" && k != "StarkadsFury") continue;
            object d = NewDef("test-support-" + k, 2, 0L);
            supportByDef[d] = s;
            supDef[k] = d;
        }
        Ok(supDef.Count == 4, "vier Supports in der Tabelle (" + string.Join(", ", new List<string>(supDef.Keys).ToArray()) + ")");
        if (Has("starkadOn")) Set("starkadOn", true);
        // (Support, Tags des Ziels, Rolle, erwartet)
        object[][] rows =
        {
            new object[] { "SplinteringBlow", melee | hit, 1, true, "Nahkampf mit Treffer" },
            new object[] { "SplinteringBlow", melee | hit | area, 1, false, "Nahkampf mit Flaeche" },
            new object[] { "SplinteringBlow", proj | hit, 1, false, "Projektil" },
            new object[] { "SplinteringBlow", melee | hit, roleAura, false, "Aura" },
            new object[] { "TwinRavens", proj | hit, 1, true, "Projektil" },
            new object[] { "TwinRavens", melee | hit, 1, false, "Nahkampf" },
            new object[] { "ThreadCutter", hit | 1L, 1, true, "Treffer mit Waffe" },
            new object[] { "ThreadCutter", hit, 1, false, "Treffer ohne Waffe" },
            new object[] { "StarkadsFury", melee | hit, 1, true, "Nahkampf mit Treffer" },
            new object[] { "StarkadsFury", melee | hit | minion, 1, false, "Minion" },
            new object[] { "StarkadsFury", proj | hit, 1, false, "Projektil" },
        };
        int fits = 0;
        foreach (object[] r in rows)
        {
            string k = (string)r[0];
            object sd;
            if (!supDef.TryGetValue(k, out sd)) { Ok(false, k + " fehlt in der Tabelle"); continue; }
            object target = NewDef("test-ziel", (int)r[2], (long)r[1]);
            bool want = (bool)r[3];
            // Start mit dem Gegenteil: die Regel muss das Ergebnis selbst setzen
            bool got = Postfix(k == "StarkadsFury" ? "Starkad23CSupportsPostfix" : "SupportsPostfix", sd, target, !want);
            if (got) fits++;
            Ok(got == want, k + " an " + r[4] + ": " + (got ? "passt" : "passt nicht"));
        }
        Ok(fits == 4, "jeder der vier Supports passt an mindestens einen Gem (" + fits + "/4)");

        // ---------------------------------------------------------------- (4) Spell-Umwandlung
        Console.WriteLine("(4) BindSpellDef, SpellTypedDef");
        if (p.GetMethod("BindSpellDef", S) == null) Ok(false, "BindSpellDef fehlt (GE vor 2.3.5): Bindung der Spell-Felder nicht ausfuehrbar");
        else
        {
            Call("BindSpellDef");
            Ok(Get("fDefTakes") != null, "fDefTakes gebunden");
            Ok(Get("fDefTagsSp") != null, "fDefTagsSp gebunden (" + Call("MemberKind", Get("fDefTagsSp")) + ")");
            FieldInfo fTakes = tDef.GetField("Takes");
            object fire = NewDef("test-spell", 1, 1L | hit);
            fTakes.SetValue(fire, Enum.ToObject(fTakes.FieldType, 32)); // Fire
            Ok((bool)Call("SpellTypedDef", fire), "Zauber mit Waffen-Tag und Art Feuer: wird umgewandelt");
            object noWeapon = NewDef("test-spell-2", 1, hit);
            fTakes.SetValue(noWeapon, Enum.ToObject(fTakes.FieldType, 32));
            Ok(!(bool)Call("SpellTypedDef", noWeapon), "Zauber ohne Waffen-Tag: nicht");
            object noTakes = NewDef("test-spell-3", 1, 1L | hit);
            Ok(!(bool)Call("SpellTypedDef", noTakes), "Zauber ohne Art: nicht");
        }

        // ---------------------------------------------------------------- (5) schnelle Zugriffe
        Console.WriteLine("(5) Getter<T>, Setter<T>");
        if (fTags != null)
        {
            object d = NewDef("test-emit", 1, 34359738368L);
            Delegate get = (Delegate)Generic("Getter").MakeGenericMethod(tTag).Invoke(null, new object[] { fTags });
            Ok(Convert.ToInt64(get.DynamicInvoke(d)) == 34359738368L, "Getter<Tag>(GemDef.Tags) liest " + Convert.ToInt64(get.DynamicInvoke(d)));
            Delegate set = (Delegate)Generic("Setter").MakeGenericMethod(tTag).Invoke(null, new object[] { fTags });
            set.DynamicInvoke(d, Enum.ToObject(tTag, 128L));
            Ok(RawGetTags(d) == 128L, "Setter<Tag>(GemDef.Tags) schreibt " + RawGetTags(d));
            Delegate getId = (Delegate)Generic("Getter").MakeGenericMethod(typeof(string)).Invoke(null, new object[] { Bind(tDef, "Id") });
            Ok((string)getId.DynamicInvoke(d) == "test-emit", "Getter<string>(GemDef.Id) wie bisher");
        }
        else Ok(false, "Getter/Setter: GemDef.Tags nicht gebunden");

        // ---------------------------------------------------------------- (6) laute Meldung
        Console.WriteLine("(6) Meldung, wenn Trigger fehlen");
        Set("tGemDef", typeof(FakeDefNoTags));
        var none = new List<object>();
        logged.Clear();
        Call("MakeTriggerDefs", none);
        Set("tGemDef", tDef);
        bool err = false, names = false;
        foreach (string l in logged) { if (l.StartsWith("Error") && l.Contains("TRIGGER-GEMS FEHLEN")) err = true; if (l.Contains("GemDef.Tags")) names = true; }
        Ok(none.Count == 0, "ohne GemDef.Tags wird kein Trigger angelegt");
        Ok(err, "dann steht ein Fehler \"TRIGGER-GEMS FEHLEN\" im Log");
        Ok(names, "die Meldung nennt GemDef.Tags");
        if (p.GetMethod("SelfCheckProblems", S) == null) Ok(false, "SelfCheckProblems fehlt (GE vor 2.3.5): keine Selbstpruefung beim Start");
        else
        {
            Set("packAttempted", true);
            var probs = (List<string>)Call("SelfCheckProblems");
            bool trig = false;
            foreach (string s in probs) if (s.StartsWith("Trigger-Gems 0/15") && s.Contains("GemDef.Tags")) trig = true;
            Ok(trig, "Selbstpruefung meldet \"Trigger-Gems 0/15 angelegt (in PoV fehlt: GemDef.Tags)\"");
            logged.Clear();
            Call("SelfCheck");
            bool loud = false;
            foreach (string l in logged) if (l.StartsWith("Error") && l.Contains("GEMS FEHLEN ODER WIRKEN NICHT")) loud = true;
            Ok(loud, "SelfCheck schreibt dann einen Fehler \"GEMS FEHLEN ODER WIRKEN NICHT\" ins Log");
        }

        Console.WriteLine(cases + " Faelle, " + bad + " FALSCH (GE " + ver + ", PoV " + povVer + ")");
        return bad == 0 ? 0 : 1;
    }
}

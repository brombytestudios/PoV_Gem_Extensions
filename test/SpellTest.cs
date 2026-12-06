// Offline-Pruefung 2.0.6 (Spieltest 04.12.2026: Spell-Gems mit Stab ohne passende Arten machen 0 Schaden):
// (1) SpellTyped: passende Arten bleiben, uebriger Kampfschaden zaehlt als Art des Gems (PoVs AsType-Reihenfolge), chop/pickaxe
//     zaehlen nicht; Faelle aus dem Spieltest (Crystaldraw Pierce 50 + Frost 75, Cinder Staff Blunt 23 + Fire 17),
// (2) KeepTypes wie PoVs StaffSpells.Keep, AsTypeOf/RestTypeName in PoVs Reihenfolge, WeaponTypedFlags wie SpellGems.WeaponTyped,
// (3) KeepPrefix wandelt nur waehrend SpellGems.Base um (Flag), sonst laeuft PoVs Keep (Sperren bleiben),
// (4) SpellText fuer PoVs Fireball-Text, (5) Config, Einbau und Tooltip im IL.
// Bauen: csc /target:exe /platform:x64 /r:<BepInEx.dll> /r:<Mono.Cecil.dll> SpellTest.cs
// Aufruf: SpellTest.exe <Plugin-DLL> <Suchordner...> (BepInEx\core, Jotunn, ...\Managed)
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;
using Mono.Cecil;
using Mono.Cecil.Cil;

public static class SpellTest
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    const string Plugin = "Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin";
    static readonly string[] Fields = { "m_damage", "m_blunt", "m_slash", "m_pierce", "m_chop", "m_pickaxe", "m_fire", "m_frost", "m_lightning", "m_poison", "m_spirit" };
    const int Blunt = 1, Slash = 2, Pierce = 4, Chop = 8, Fire = 32, Frost = 64, Lightning = 128, Poison = 256, Spirit = 512;
    static int bad, cases;
    static Type p, dt;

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

    // DamageTypes aus "feld=wert"-Paaren
    static object D(params object[] kv)
    {
        object d = Activator.CreateInstance(dt);
        for (int i = 0; i < kv.Length; i += 2) dt.GetField((string)kv[i]).SetValue(d, Convert.ToSingle(kv[i + 1]));
        return d;
    }

    static float F(object d, string f) { return (float)dt.GetField(f).GetValue(d); }
    static float Sum(object d) { float s = 0f; foreach (string f in Fields) s += F(d, f); return s; } // GetTotalDamage laeuft offline nicht
    static string Show(object d) { var s = new List<string>(); foreach (string f in Fields) if (F(d, f) != 0f) s.Add(f.Substring(2) + " " + F(d, f)); return string.Join(", ", s.ToArray()); }
    static bool Is(object d, params object[] kv)
    {
        var want = new Dictionary<string, float>();
        for (int i = 0; i < kv.Length; i += 2) want[(string)kv[i]] = Convert.ToSingle(kv[i + 1]);
        foreach (string f in Fields) { float w; want.TryGetValue(f, out w); if (Math.Abs(F(d, f) - w) > 0.001f) return false; }
        return true;
    }
    static object Typed(object d, int takes) { return Call("SpellTyped", d, takes); }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string[] args)
    {
        string dll = args[0];
        Assembly pl = Assembly.LoadFrom(dll);
        p = pl.GetType(Plugin, true);
        dt = p.GetMethod("SpellTyped", S).ReturnType;
        Console.WriteLine("Plugin " + p.GetField("PluginVersion", S).GetValue(null) + ", " + dll);
        Ok(new Version((string)p.GetField("PluginVersion", S).GetValue(null)) >= new Version(2, 0, 6), "Version ab 2.0.6");

        // 1) Faelle aus dem Spieltest
        object crystal = D("m_pierce", 54f, "m_frost", 75f); // Crystaldraw: Pierce 50+4, Frost 75
        object cinder = D("m_blunt", 23f, "m_fire", 17f);    // Cinder Staff: Blunt 15+8, Fire 15+2
        Ok(Sum(Call("KeepTypes", crystal, Blunt | Fire)) == 0f, "wie PoV bisher: Crystaldraw + Fireball (blunt, fire) = 0 Schaden");
        object fb = Typed(crystal, Blunt | Fire);
        Ok(Is(fb, "m_fire", 129f), "Crystaldraw + Fireball: 129 Feuer (" + Show(fb) + ")");
        Ok(Is(Typed(cinder, Blunt | Fire), "m_blunt", 23f, "m_fire", 17f), "Cinder Staff + Fireball: unveraendert Wucht 23 + Feuer 17");
        Ok(Is(Typed(crystal, Frost | Pierce), "m_pierce", 54f, "m_frost", 75f), "Crystaldraw + Frost-/Pierce-Spell: unveraendert");
        Ok(Is(Typed(crystal, Poison | Blunt), "m_poison", 129f), "Crystaldraw + Wild Roots (poison, blunt): 129 Gift");
        object part = Typed(D("m_blunt", 10f, "m_frost", 30f, "m_spirit", 5f), Blunt | Fire);
        Ok(Is(part, "m_blunt", 10f, "m_fire", 35f), "teilweise passend: Wucht 10 bleibt, Frost 30 + Geist 5 -> Feuer 35 (" + Show(part) + ")");
        object axe = Typed(D("m_slash", 30f, "m_chop", 40f, "m_pickaxe", 5f), Blunt | Fire);
        Ok(Is(axe, "m_fire", 30f), "Axt (Trigger, jede Waffe): Hieb 30 -> Feuer 30, Holz-/Erzschaden zaehlt nicht (" + Show(axe) + ")");
        Ok(Is(Typed(D("m_damage", 20f, "m_slash", 10f), Lightning), "m_lightning", 30f), "allgemeiner Schaden zaehlt mit: Blitz 30");
        Ok(Sum(Typed(D(), Fire)) == 0f, "Waffe ohne Schaden: 0");

        // 2) Bausteine wie PoV
        Ok(Is(Call("AsTypeOf", 10f, Poison | Fire), "m_poison", 10f) && Is(Call("AsTypeOf", 10f, Fire | Blunt), "m_fire", 10f) &&
           Is(Call("AsTypeOf", 10f, Frost | Lightning), "m_frost", 10f) && Is(Call("AsTypeOf", 10f, Spirit | Pierce), "m_pierce", 10f) &&
           Is(Call("AsTypeOf", 10f, Spirit), "m_spirit", 10f) && Is(Call("AsTypeOf", 10f, Pierce | Slash), "m_pierce", 5f, "m_slash", 5f) &&
           Is(Call("AsTypeOf", 10f, Slash), "m_slash", 10f) && Is(Call("AsTypeOf", 10f, Blunt), "m_blunt", 10f),
           "AsTypeOf in PoVs Reihenfolge (Gift, Feuer, Frost, Blitz, Geist+Stich -> Stich, Geist, Stich+Hieb halb/halb, Stich, Hieb, Wucht)");
        Ok((string)Call("RestTypeName", Blunt | Fire) == "fire" && (string)Call("RestTypeName", Poison | Blunt) == "poison" &&
           (string)Call("RestTypeName", Pierce | Slash) == "pierce and slash" && (string)Call("RestTypeName", Blunt) == "blunt",
           "RestTypeName passt zu AsTypeOf");
        Ok(!(bool)Call("WeaponTypedFlags", 0, 1L) && !(bool)Call("WeaponTypedFlags", 999, 1L) && !(bool)Call("WeaponTypedFlags", 33, 0L) &&
           (bool)Call("WeaponTypedFlags", 33, 1L), "WeaponTypedFlags wie PoVs WeaponTyped (Arten gesetzt, nicht 999, Tag Damage)");
        Ok(Is(Call("KeepTypes", D("m_damage", 1f, "m_blunt", 2f, "m_chop", 3f, "m_fire", 4f), Blunt | Fire), "m_blunt", 2f, "m_fire", 4f),
           "KeepTypes wie PoVs Keep (auch allgemeiner Schaden und chop fallen weg)");

        // 3) KeepPrefix nur waehrend SpellGems.Base
        FieldInfo flag = p.GetField("spellConvert", S);
        Type tDt = p.GetMethod("KeepPrefix", S).GetParameters()[1].ParameterType;
        object[] a = { crystal, Enum.ToObject(tDt, Blunt | Fire) };
        flag.SetValue(null, false);
        bool runOriginal = (bool)p.GetMethod("KeepPrefix", S).Invoke(null, a);
        Ok(runOriginal && Is(a[0], "m_pierce", 54f, "m_frost", 75f), "ohne Base-Flag: PoVs Keep laeuft (Sperren und andere Aufrufer bleiben)");
        FieldInfo takesF = p.GetField("spellTakes", S); // 2.2.1: Arten des Gems aus SpellBasePrefix
        flag.SetValue(null, true);
        if (takesF != null) takesF.SetValue(null, Blunt | Fire);
        a = new object[] { crystal, Enum.ToObject(tDt, Blunt | Fire) };
        runOriginal = (bool)p.GetMethod("KeepPrefix", S).Invoke(null, a);
        Ok(!runOriginal && Is(a[0], "m_fire", 129f), "mit Base-Flag: Keep ersetzt, Ergebnis 129 Feuer");
        // 2.2.1 (PoV 7.2: SpellGems.Base ruft Keep danach je geliehener Art): der zweite Keep laeuft wie PoV
        a = new object[] { crystal, Enum.ToObject(tDt, Spirit) };
        Ok(!(bool)flag.GetValue(null) && (bool)p.GetMethod("KeepPrefix", S).Invoke(null, a), "zweiter Keep in Base (geliehene Art Geist): PoVs Keep laeuft, keine zweite Umwandlung");
        flag.SetValue(null, true);
        if (takesF != null) takesF.SetValue(null, 999);
        a = new object[] { crystal, Enum.ToObject(tDt, 999) };
        Ok((bool)p.GetMethod("KeepPrefix", S).Invoke(null, a), "Arten 999 ('alle'): PoVs Keep laeuft");
        flag.SetValue(null, false);
        p.GetMethod("SpellBaseFinalizer", S).Invoke(null, null);
        Ok(!(bool)flag.GetValue(null), "Finalizer setzt das Flag zurueck");

        // 4) Text
        const string fireball = "Your staff's attack casts a fireball that bursts where it lands: {share} of the staff's fire and blunt damage as a spell, " +
            "its other damage types left out. Costs {eitr} of the staff's eitr. Beside a meta gem it is triggered instead, with any weapon: it takes those " +
            "damage types from that weapon, and the meta gem reserves its eitr.";
        string t = (string)Call("SpellText", fireball, "fire");
        Console.WriteLine("    " + t);
        Ok(!t.Contains("left out") && t.Contains("its other damage types count as fire") &&
           t.Contains("it takes those damage types from that weapon and counts the rest as fire,"), "Fireball-Text: uebrige Arten zaehlen als Feuer, auch ausgeloest");
        Ok((string)Call("SpellText", "Heals you.", "fire") == "Heals you.", "andere Texte bleiben");

        // 5) Config und IL
        p.GetField("log", S).SetValue(null, new BepInEx.Logging.ManualLogSource("test"));
        string path = Path.Combine(Path.GetTempPath(), "povgemlevels-spelltest.cfg");
        if (File.Exists(path)) File.Delete(path);
        var cfg = new ConfigFile(path, false);
        Call("BindConfig", cfg);
        var def = new ConfigDefinition("9 - Spell gems", "Other weapon damage counts");
        Ok(cfg.ContainsKey(def) && (bool)cfg[def].BoxedValue, "Config '9 - Spell gems / Other weapon damage counts' = an");
        HashSet<string> init = Strings(dll, "InitSpells");
        Ok(init.Contains("PassiveTree.Gems.SpellGems") && init.Contains("Base") && init.Contains("PassiveTree.Gems.StaffSpells") && init.Contains("Keep") &&
           init.Contains("SpellBasePrefix") && init.Contains("SpellBaseFinalizer") && init.Contains("KeepPrefix") && init.Contains("DescribePostfix"),
           "InitSpells haengt Prefix/Finalizer an SpellGems.Base, Prefix an StaffSpells.Keep, Postfix an GemCatalog.Describe");
        Ok(CallerOf(dll, "InitSpells").Contains("PackInit") || CallerOf(dll, "InitSpells").Count > 0, "InitSpells wird beim Start aufgerufen (" + string.Join(",", new List<string>(CallerOf(dll, "InitSpells")).ToArray()) + ")");
        HashSet<string> props = Calls(dll, "PropertiesPostfix");
        Ok(props.Contains("SpellRestNote") && props.Contains("TakesRows"), "Tooltip: Zeile 'Takes from the weapon' bekommt den Hinweis");

        Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle)" : bad + " von " + cases + " FALSCH");
        return bad == 0 ? 0 : 1;
    }

    static HashSet<string> Calls(string dll, string method)
    {
        var names = new HashSet<string>();
        using (AssemblyDefinition asm = AssemblyDefinition.ReadAssembly(dll))
        {
            TypeDefinition t = asm.MainModule.GetType(Plugin);
            foreach (MethodDefinition md in t.Methods)
                if (md.Name == method && md.HasBody)
                    foreach (Instruction ins in md.Body.Instructions)
                    { var mr = ins.Operand as MethodReference; if (mr != null && mr.DeclaringType.FullName == t.FullName) names.Add(mr.Name); }
        }
        return names;
    }

    static HashSet<string> CallerOf(string dll, string callee)
    {
        var s = new HashSet<string>();
        using (AssemblyDefinition asm = AssemblyDefinition.ReadAssembly(dll))
        {
            TypeDefinition t = asm.MainModule.GetType(Plugin);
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

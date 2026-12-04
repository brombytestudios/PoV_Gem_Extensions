// Offline-Pruefung 2.0.4 (Entscheidungen des Nutzers 04.12.2026 zu den Dopplungen mit PoV 7):
// (1) Skyfall: HammerDamage halb Wucht, halb Blitz; Skyfall ruft HammerDamage und Character.Stagger,
// (2) Thunder Circle: ThunderSkips nur mit Will of Thunder und nassem Ziel; ThunderPulse fragt IsWet/ThunderWillActive,
// (3) Hail of Shafts: RainSeen merkt Regen-Ereignisse fuer Twin Echo und vergisst sie nach 3 s; InitShafts haengt
//     RainHitPrefix/RainHitFinalizer an Projectile.OnHit,
// (4) Bog Breath: keine Wolke mehr (clouds nicht angefasst), NearestFoe als Ersatzziel,
// (5) Texte und Werte in den Gem-Tabellen (.cctor): War Cry / Death Mark statt Raven's Cry / Raven's Mark, Tailwind mit
//     ProjectileSpeedPct statt RunStaminaPct.
// Bauen: csc /target:exe /platform:x64 /r:<Mono.Cecil.dll> DuplicateTest.cs
// Aufruf: DuplicateTest.exe <Plugin-DLL> <Suchordner...> (BepInEx\core, Jotunn, ...\Managed)
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;

public static class DuplicateTest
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

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string[] args)
    {
        string dll = args[0];
        Assembly pl = Assembly.LoadFrom(dll);
        p = pl.GetType(Plugin, true);
        Console.WriteLine("Plugin " + p.GetField("PluginVersion", S).GetValue(null) + ", " + dll);
        Ok(new Version((string)p.GetField("PluginVersion", S).GetValue(null)) >= new Version(2, 0, 4), "Version ab 2.0.4");

        // 1) Skyfall
        object d = Call("HammerDamage", 10f);
        Type dt = d.GetType();
        float blunt = (float)dt.GetField("m_blunt").GetValue(d), light = (float)dt.GetField("m_lightning").GetValue(d);
        float other = 0f;
        foreach (string f in new[] { "m_damage", "m_slash", "m_pierce", "m_chop", "m_pickaxe", "m_fire", "m_frost", "m_poison", "m_spirit" })
            other += (float)dt.GetField(f).GetValue(d);
        Ok(Math.Abs(blunt - 5f) < 0.001f && Math.Abs(light - 5f) < 0.001f && other == 0f,
           "HammerDamage(10): Wucht 5 + Blitz 5, sonst nichts (" + blunt + "/" + light + "/" + other + ")");
        object z = Call("HammerDamage", -3f);
        Ok((float)dt.GetField("m_blunt").GetValue(z) == 0f && (float)dt.GetField("m_lightning").GetValue(z) == 0f, "HammerDamage(-3) = 0");
        HashSet<string> sky = AllCalls(dll, "Skyfall");
        Ok(sky.Contains(Plugin + "::HammerDamage"), "Skyfall rechnet ueber HammerDamage");
        Ok(sky.Contains("Character::Stagger"), "Skyfall laesst Gegner taumeln (Character.Stagger)");
        Ok(sky.Contains("Character::IsBoss"), "Skyfall prueft Bosse (taumeln nicht)");

        // 2) Thunder Circle
        Ok(!(bool)Call("ThunderSkips", false, false) && !(bool)Call("ThunderSkips", false, true) &&
           !(bool)Call("ThunderSkips", true, false) && (bool)Call("ThunderSkips", true, true),
           "ThunderSkips: nur mit Will of Thunder und nassem Gegner auslassen");
        HashSet<string> th = AllCalls(dll, "ThunderPulse");
        Ok(th.Contains(Plugin + "::ThunderWillActive") && th.Contains(Plugin + "::IsWet") && th.Contains(Plugin + "::ThunderSkips"),
           "ThunderPulse fragt Will of Thunder und Naesse ab");
        HashSet<string> init = Strings(dll, "InitEffects");
        Ok(init.Contains("PassiveTree.StormLord") && init.Contains("Wet") && init.Contains("ThunderWill") &&
           init.Contains("PassiveTree.Gems.GemGrants") && init.Contains("Working"),
           "InitEffects bindet StormLord.Wet, GemGrants.Working und Stat ThunderWill (wie PoVs StormLord.Tick)");

        // 3) Hail of Shafts / Arrow Rain
        var seen = new List<KeyValuePair<object, float>>();
        object evRain = new object(), evNormal = new object(), evLate = new object();
        Func<object, bool, float, bool> rs = (ev, rain, now) => (bool)Call("RainSeen", seen, ev, rain, now);
        Ok(rs(evRain, true, 10f), "RainSeen: Treffer aus Regenpfeil wird erkannt");
        Ok(seen.Count == 1, "RainSeen: Ereignis gemerkt");
        Ok(rs(evRain, false, 10.5f), "RainSeen: Twin Echo desselben Ereignisses 0,5 s spaeter wird erkannt");
        Ok(!rs(evNormal, false, 10.6f), "RainSeen: normaler Schuss loest aus");
        Ok(seen.Count == 1, "RainSeen: normaler Schuss wird nicht gemerkt");
        Ok(!rs(evRain, false, 13.2f) && seen.Count == 0, "RainSeen: nach 3 s vergessen");
        Ok(!rs(null, true, 14f) && seen.Count == 0, "RainSeen: ohne Ereignis nichts gemerkt");
        Ok(rs(evLate, true, 20f) && rs(evLate, false, 22.9f) && !rs(evLate, false, 23.1f), "RainSeen: Grenze 3 s");
        bool foundHail;
        HashSet<string> hail = Calls(dll, "HailOfShafts", out foundHail);
        Ok(foundHail && hail.Contains("RainSeen"), "HailOfShafts fragt RainSeen ab");
        HashSet<string> shafts = Strings(dll, "InitShafts");
        Ok(shafts.Contains("RainHitPrefix") && shafts.Contains("RainHitFinalizer") && shafts.Contains("OnHit") &&
           shafts.Contains("PassiveTree.Marksman") && shafts.Contains("Rain") && shafts.Contains("RainFall"),
           "InitShafts haengt RainHitPrefix/RainHitFinalizer an Projectile.OnHit, Typ Marksman.Rain.RainFall");
        HashSet<string> pre = AllCalls(dll, "RainHitPrefix");
        Ok(pre.Contains("UnityEngine.Component::GetComponent"), "RainHitPrefix sucht die Komponente am Geschoss");

        // 4) Bog Breath
        HashSet<string> bogF = Fields(dll, "BogBreath");
        bool foundBog;
        HashSet<string> bog = Calls(dll, "BogBreath", out foundBog);
        Ok(foundBog && !bogF.Contains("clouds") && !bog.Contains("DealArea"), "Bog Breath legt keine Wolke an und trifft keinen Bereich");
        Ok(bog.Contains("NearestFoe"), "Bog Breath nimmt ohne Ziel den naechsten Gegner");

        // 5) Gem-Tabellen
        HashSet<string> tab = Strings(dll, ".cctor");
        Ok(tab.Contains("War Cry") && tab.Contains("Death Mark"), "Namen War Cry und Death Mark in den Gem-Tabellen");
        Ok(!tab.Contains("Raven's Cry") && !tab.Contains("Raven's Mark"), "alte Namen Raven's Cry / Raven's Mark nicht mehr in den Tabellen");
        Ok(tab.Contains("ProjectileSpeedPct") && !tab.Contains("RunStaminaPct"), "Tailwind: ProjectileSpeedPct statt RunStaminaPct");
        Ok(Any(tab, "+{proj} projectile speed"), "Tailwind-Text nennt Projektiltempo");
        Ok(Any(tab, "half as blunt and half as lightning") && Any(tab, "bosses do not"), "Skyfall-Text: halb Wucht, halb Blitz, Bosse taumeln nicht");
        Ok(Any(tab, "Poisons the struck enemy") && !Any(tab, "A poison cloud hangs"), "Bog-Breath-Text: Gift auf Treffer, keine Wolke");
        Ok(Any(tab, "never from the arrows of Arrow Rain"), "Hail-of-Shafts-Text nennt Arrow Rain");
        Ok(Any(tab, "With Will of Thunder, wet enemies are left to it."), "Thunder-Circle-Text nennt Will of Thunder");

        Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle)" : bad + " von " + cases + " FALSCH");
        return bad == 0 ? 0 : 1;
    }

    static bool Any(HashSet<string> s, string part) { foreach (string x in s) if (x.Contains(part)) return true; return false; }

    // Alle aufgerufenen Methoden einer Plugin-Methode als "Typ::Name" (IL ueber Mono.Cecil, laedt keine Typen)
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

    static HashSet<string> Calls(string dll, string method, out bool found)
    {
        var names = new HashSet<string>(); found = false;
        using (AssemblyDefinition asm = AssemblyDefinition.ReadAssembly(dll))
        {
            TypeDefinition t = asm.MainModule.GetType(Plugin);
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

    static HashSet<string> Fields(string dll, string method)
    {
        var s = new HashSet<string>();
        using (AssemblyDefinition asm = AssemblyDefinition.ReadAssembly(dll))
        {
            TypeDefinition t = asm.MainModule.GetType(Plugin);
            foreach (MethodDefinition md in t.Methods)
                if (md.Name == method && md.HasBody)
                    foreach (Instruction ins in md.Body.Instructions) { var fr = ins.Operand as FieldReference; if (fr != null) s.Add(fr.Name); }
        }
        return s;
    }

    // Zeichenketten einer Methode, dazu die ihrer Lambdas/Delegates (Compiler-Methoden "<Methode>b__..." in verschachtelten Typen)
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

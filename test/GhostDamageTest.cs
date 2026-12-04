// Offline-Pruefung der Schadensarten der Geisterwaffen (Fehler gemeldet 04.12.2026: Einherjar Blades machten nur Geistschaden,
// gegen die in PoV 6.0.16 geist-immunen Gegner also 0). Prueft: (1) TypedLike verteilt den Betrag auf die Kampf-Schadensarten
// der Waffe, (2) gegen einen Gegner mit Geist-Immunitaet bleibt der Schaden erhalten, (3) im IL rufen SummonBlades, ThrowStars
// und SummonBows WeaponTyped auf, und keine setzt m_spirit selbst (IL ueber Mono.Cecil aus BepInEx\core).
// Bauen: csc /target:exe /platform:x64 /r:<BepInEx\core\Mono.Cecil.dll> GhostDamageTest.cs ; Aufruf: GhostDamageTest.exe <Plugin-DLL> <Suchordner...>
// (Suchordner mit assembly_valheim.dll und UnityEngine*.dll, z. B. ...\valheim_server_Data\Managed)
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;

public static class GhostDamageTest
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static int bad, cases;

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

    static bool Near(float a, float b) { return Math.Abs(a - b) < 0.001f; }

    // HitData.DamageTypes mit Werten (Feldname, Wert, ...); SetValue auf dem geboxten Struct aendert die Box
    static object Dmg(Type tD, params object[] kv)
    {
        object d = Activator.CreateInstance(tD);
        for (int i = 0; i < kv.Length; i += 2) tD.GetField((string)kv[i]).SetValue(d, Convert.ToSingle(kv[i + 1]));
        return d;
    }

    static float G(object d, string f) { return (float)d.GetType().GetField(f).GetValue(d); }

    // Schaden nach Valheims Resistenzrechnung gegen einen Gegner, der gegen Geist immun ist (sonst alles normal)
    static float AfterSpiritImmunity(Type tHit, Type tMods, Type tMod, object dmg)
    {
        object hit = Activator.CreateInstance(tHit);
        tHit.GetField("m_damage").SetValue(hit, dmg);
        object mods = Activator.CreateInstance(tMods);
        tMods.GetField("m_spirit").SetValue(mods, Enum.Parse(tMod, "Immune"));
        object[] a = { mods, null };
        tHit.GetMethod("ApplyResistance").Invoke(hit, a);
        return Sum(tHit.GetField("m_damage").GetValue(hit)); // HitData.GetTotalDamage laedt offline nicht (Default-Interface-Methoden)
    }

    // Summe der Kampf-Schadensarten (ohne Hacken/Spitzhacke)
    static float Sum(object d)
    {
        float s = 0f;
        foreach (string f in new[] { "m_blunt", "m_slash", "m_pierce", "m_fire", "m_frost", "m_lightning", "m_poison", "m_spirit" }) s += G(d, f);
        return s;
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string[] args)
    {
        Assembly pl = Assembly.LoadFrom(args[0]);
        Type p = pl.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin", true);
        Assembly va = Assembly.Load("assembly_valheim");
        Type tHit = va.GetType("HitData", true), tD = va.GetType("HitData+DamageTypes", true);
        Type tMods = va.GetType("HitData+DamageModifiers", true), tMod = va.GetType("HitData+DamageModifier", true);
        Console.WriteLine("Plugin " + p.GetField("PluginVersion", S).GetValue(null) + ", " + args[0]);

        // Gegenprobe der Testmittel: reiner Geistschaden gegen Geist-Immunitaet ist 0 (der Fehler), Hieb bleibt
        float spiritOnly = AfterSpiritImmunity(tHit, tMods, tMod, Dmg(tD, "m_spirit", 10f));
        float slashOnly = AfterSpiritImmunity(tHit, tMods, tMod, Dmg(tD, "m_slash", 10f));
        Ok(spiritOnly == 0f && Near(slashOnly, 10f), "Gegenprobe Geist-Immunitaet: 10 Geist -> " + spiritOnly + ", 10 Hieb -> " + slashOnly);

        // 1) Aufteilung auf die Schadensarten der Waffe
        MethodInfo typed = p.GetMethod("TypedLike", S);
        Ok(typed != null, "TypedLike vorhanden");
        if (typed != null)
        {
            object r = typed.Invoke(null, new object[] { Dmg(tD, "m_slash", 50f), 10f });
            Ok(Near(G(r, "m_slash"), 10f) && G(r, "m_spirit") == 0f, "Waffe nur Hieb 50, Betrag 10: 10 Hieb, 0 Geist");
            Ok(Near(Sum(r), 10f), "Summe gleich Betrag");
            r = typed.Invoke(null, new object[] { Dmg(tD, "m_slash", 40f, "m_spirit", 10f), 10f });
            Ok(Near(G(r, "m_slash"), 8f) && Near(G(r, "m_spirit"), 2f), "Hieb 40 + Geist 10: 8 Hieb, 2 Geist");
            r = typed.Invoke(null, new object[] { Dmg(tD, "m_blunt", 30f, "m_fire", 10f, "m_chop", 20f, "m_pickaxe", 5f), 8f });
            Ok(Near(G(r, "m_blunt"), 6f) && Near(G(r, "m_fire"), 2f) && G(r, "m_chop") == 0f && G(r, "m_pickaxe") == 0f,
               "Stumpf 30 + Feuer 10 + Hacken/Spitzhacke: 6 Stumpf, 2 Feuer, Hacken und Spitzhacke 0");
            r = typed.Invoke(null, new object[] { Dmg(tD, "m_chop", 20f), 7f });
            Ok(Near(G(r, "m_blunt"), 7f) && G(r, "m_chop") == 0f, "ohne Kampfschaden (nur Hacken): 7 Stumpf");
            r = typed.Invoke(null, new object[] { Dmg(tD), 7f });
            Ok(Near(G(r, "m_blunt"), 7f), "ohne Waffe: 7 Stumpf");

            // 2) Gegner mit Geist-Immunitaet (PoV 6.0.16: Tiere, Greydwarfs, Trolle, Goblins, Dvergr, Seeker, Bosse)
            float hit = AfterSpiritImmunity(tHit, tMods, tMod, typed.Invoke(null, new object[] { Dmg(tD, "m_slash", 50f), 10f }));
            Ok(Near(hit, 10f), "Waffe ohne Geist gegen Geist-Immunitaet: " + hit + " von 10");
            hit = AfterSpiritImmunity(tHit, tMods, tMod, typed.Invoke(null, new object[] { Dmg(tD, "m_slash", 40f, "m_spirit", 10f), 10f }));
            Ok(Near(hit, 8f), "Waffe mit 20 % Geist gegen Geist-Immunitaet: " + hit + " von 10 (nur der Geist-Anteil faellt weg)");
        }

        // 3) Alle drei Geisterwaffen rechnen ueber WeaponTyped, keine setzt m_spirit selbst
        Ok(p.GetMethod("WeaponTyped", S) != null, "WeaponTyped vorhanden");
        foreach (string m in new[] { "SummonBlades", "ThrowStars", "SummonBows" })
        {
            bool found, calls, writes;
            Scan(args[0], m, out found, out calls, out writes);
            if (!found) { Ok(false, m + " fehlt"); continue; }
            Ok(calls, m + " ruft WeaponTyped auf");
            Ok(!writes, m + " setzt m_spirit nicht selbst");
        }

        Console.WriteLine(bad == 0 ? "GhostDamageTest: alle " + cases + " Faelle ok" : "GhostDamageTest: " + bad + " von " + cases + " FALSCH");
        return bad == 0 ? 0 : 1;
    }

    // Liest das IL mit Mono.Cecil (aus BepInEx\core; laedt keine Typen, PoV-7-Typen gingen offline nicht):
    // Aufruf von WeaponTyped? Schreibzugriff (stfld/ldflda) auf HitData.DamageTypes.m_spirit?
    static void Scan(string dll, string method, out bool found, out bool calls, out bool writes)
    {
        found = calls = writes = false;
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
                    if (mr != null && (ins.OpCode == OpCodes.Call || ins.OpCode == OpCodes.Callvirt) && mr.Name == "WeaponTyped" &&
                        mr.DeclaringType.FullName == t.FullName) calls = true;
                    var fr = ins.Operand as FieldReference;
                    if (fr != null && (ins.OpCode == OpCodes.Stfld || ins.OpCode == OpCodes.Ldflda) && fr.Name == "m_spirit" &&
                        fr.DeclaringType.FullName == "HitData/DamageTypes") writes = true;
                }
            }
        }
    }
}
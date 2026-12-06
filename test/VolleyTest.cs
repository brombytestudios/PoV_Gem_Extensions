// Offline-Pruefung 2.0.12 (Live-Fehler 05.12.2026: Angriff mit 3 Projektilen kostet 3x Ausdauer/Eitr):
// (1) Config "11 - Projectiles / Extra projectiles cost resources" = aus; VolleyCost 0 bzw. Kosten; VolleyUseStamina zieht nur bei
//     Config an ab (IL),
// (2) VolleyRewrite auf PoVs echtem IL von ProjectileMods/VolleyResources.Postfix: genau hinter GetAttackStamina() und
//     GetAttackEitr(Character, ItemData) steht VolleyCost; die so gespeicherten Kosten sind die, die PoV vor UseStamina/UseEitr
//     auf "> 0" prueft (kein Abzug), und Kosten x Rate steuern den Deckel "Vorrat / Kosten" (kein Deckel); Projektilzahl und
//     Munition (Charge) bleiben,
// (3) JarRewrite auf PoVs MeadJarl.Release: VolleyCost am Deckel-Wert hinter ThrownShots (vor Game.m_staminaRate), der
//     UseStamina-Aufruf "Kosten x Zusatzwuerfe" wird VolleyUseStamina, der Grundpreis des Wurfs bleibt,
// (4) fremdes IL bleibt unveraendert, (5) Einbau: InitVolley beim Start, BindVolleyConfig in BindConfig.
// Offline laedt .NET Framework Valheims Character/Player nicht (IMonoUpdater mit Default-Interface-Methoden). Das PoV-IL kommt
// deshalb per Cecil, die Methoden-/Feld-Operanden sind Stubs mit gleichem Typ-Namen, Namen und Parametern (das Plugin prueft
// nur diese). Dass Harmony das IL im Spiel kompiliert, zeigt die Server-Sonde.
// Bauen: csc /target:exe /platform:x64 /r:<BepInEx.dll> /r:<0Harmony.dll> /r:<Mono.Cecil.dll> VolleyTest.cs
// Aufruf: VolleyTest.exe <Plugin-DLL> <PoV-DLL> [<weitere PoV-DLL>] <Suchordner...>
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.RegularExpressions;
using BepInEx.Configuration;
using HarmonyLib;
using Mono.Cecil;
using Ci = Mono.Cecil.Cil;

public static class VolleyTest
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    const string Plugin = "Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin";
    static int bad, cases;
    static Type p;

    static int Main(string[] args)
    {
        var povs = new List<string>();
        int i = 1;
        for (; i < args.Length && args[i].EndsWith(".dll", StringComparison.OrdinalIgnoreCase); i++) povs.Add(args[i]);
        for (; i < args.Length; i++) dirs.Add(args[i]);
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

    static object Call(string m, params object[] a) { return p.GetMethod(m, S).Invoke(null, a); }

    // Methoden des Plugins nur ueber den Namen (VolleyUseStamina hat Character im Parameter: offline nicht ladbar)
    static bool Calls(CodeInstruction ci, string type, string name, int args)
    {
        var m = ci.operand as MethodInfo;
        if (m == null || (ci.opcode != OpCodes.Call && ci.opcode != OpCodes.Callvirt) || m.Name != name || m.DeclaringType == null ||
            m.DeclaringType.Name != type) return false;
        if (type == "PoVGemLevelsPlugin") return true;
        return m.GetParameters().Length == args;
    }

    static bool Field(CodeInstruction ci, string type, string name)
    {
        var f = ci.operand as FieldInfo;
        return f != null && f.Name == name && f.DeclaringType != null && f.DeclaringType.Name == type;
    }

    static int Count(List<CodeInstruction> l, Func<CodeInstruction, bool> f) { int n = 0; foreach (var c in l) if (f(c)) n++; return n; }

    static int Loc(CodeInstruction ci, bool store)
    {
        OpCode o = ci.opcode;
        if (store)
        {
            if (o == OpCodes.Stloc_0) return 0; if (o == OpCodes.Stloc_1) return 1; if (o == OpCodes.Stloc_2) return 2; if (o == OpCodes.Stloc_3) return 3;
            if (o != OpCodes.Stloc_S && o != OpCodes.Stloc) return -1;
        }
        else
        {
            if (o == OpCodes.Ldloc_0) return 0; if (o == OpCodes.Ldloc_1) return 1; if (o == OpCodes.Ldloc_2) return 2; if (o == OpCodes.Ldloc_3) return 3;
            if (o != OpCodes.Ldloc_S && o != OpCodes.Ldloc) return -1;
        }
        return ci.operand is int ? (int)ci.operand : -1;
    }

    static bool BleUn(CodeInstruction ci) { return ci.opcode == OpCodes.Ble_Un_S || ci.opcode == OpCodes.Ble_Un; }

    // PoV prueft vor dem Aufruf die Kosten-Variable auf "> 0": ldloc L; ldc.r4 0; ble.un
    static bool Guarded(List<CodeInstruction> l, int call, int loc)
    {
        for (int k = Math.Max(0, call - 12); k + 2 < call; k++)
            if (Loc(l[k], false) == loc && l[k + 1].opcode == OpCodes.Ldc_R4 && (float)l[k + 1].operand == 0f && BleUn(l[k + 2])) return true;
        return false;
    }

    // ---------------------------------------------------------------- PoV-IL per Cecil, Operanden als Stubs

    static readonly Dictionary<short, OpCode> ops = new Dictionary<short, OpCode>();
    static ModuleBuilder stubMod;
    static readonly Dictionary<string, Type> stubTypes = new Dictionary<string, Type>();
    static int stubN;

    static Type Prim(TypeReference t)
    {
        switch (t.FullName)
        {
            case "System.Single": return typeof(float);
            case "System.Int32": return typeof(int);
            case "System.Boolean": return typeof(bool);
            case "System.String": return typeof(string);
            default: return typeof(object);
        }
    }

    // je Operand eine eigene Stub-Klasse mit dem Namen des Valheim/PoV-Typs (Typ-Name, Member-Name und Parameter wie im Original)
    static object Stub(object operand)
    {
        var mr = operand as MethodReference;
        var fr = operand as FieldReference;
        if (mr == null && fr == null) return null;
        string owner = (mr != null ? mr.DeclaringType : fr.DeclaringType).Name;
        string key = owner + "::" + (mr != null ? mr.Name + "(" + string.Join(",", Array.ConvertAll(mr.Parameters.ToArray(), x => Prim(x.ParameterType).Name)) + ")" : fr.Name);
        Type t;
        if (!stubTypes.TryGetValue(key, out t))
        {
            if (stubMod == null)
                stubMod = AppDomain.CurrentDomain.DefineDynamicAssembly(new AssemblyName("VolleyStubs"), AssemblyBuilderAccess.Run).DefineDynamicModule("VolleyStubs");
            TypeBuilder tb = stubMod.DefineType("s" + (stubN++) + "." + owner, System.Reflection.TypeAttributes.Public | System.Reflection.TypeAttributes.Class);
            if (mr != null)
            {
                MethodBuilder m = tb.DefineMethod(mr.Name, System.Reflection.MethodAttributes.Public | System.Reflection.MethodAttributes.Static, typeof(void),
                    Array.ConvertAll(mr.Parameters.ToArray(), x => Prim(x.ParameterType)));
                m.GetILGenerator().Emit(OpCodes.Ret);
            }
            else tb.DefineField(fr.Name, Prim(fr.FieldType), System.Reflection.FieldAttributes.Public | System.Reflection.FieldAttributes.Static);
            t = tb.CreateType();
            stubTypes[key] = t;
        }
        if (mr != null) return t.GetMethod(mr.Name, S);
        return t.GetField(fr.Name, S);
    }

    static List<CodeInstruction> PovIl(ModuleDefinition mod, string type, string method)
    {
        if (ops.Count == 0)
            foreach (FieldInfo f in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                var o = (OpCode)f.GetValue(null);
                ops[o.Value] = o;
            }
        TypeDefinition t = mod.GetType(type);
        if (t == null) return null;
        foreach (MethodDefinition m in t.Methods)
            if (m.Name == method && m.HasBody)
            {
                var l = new List<CodeInstruction>();
                foreach (Ci.Instruction ins in m.Body.Instructions)
                {
                    object o = ins.Operand;
                    if (o is MethodReference || o is FieldReference) o = Stub(o);
                    else if (o is Ci.VariableDefinition) o = ((Ci.VariableDefinition)o).Index;
                    else if (o is ParameterDefinition) o = ((ParameterDefinition)o).Index;
                    else if (o is Ci.Instruction || o is Ci.Instruction[] || o is TypeReference) o = null;
                    l.Add(new CodeInstruction(ops[ins.OpCode.Value], o));
                }
                return l;
            }
        return null;
    }

    static string PovVersion(string dll)
    {
        string d = Path.GetDirectoryName(dll);
        for (int k = 0; k < 4 && d != null; k++, d = Path.GetDirectoryName(d))
        {
            string f = Path.Combine(d, "manifest.json");
            if (!File.Exists(f)) continue;
            Match m = Regex.Match(File.ReadAllText(f), "\"version_number\"\\s*:\\s*\"([^\"]+)\"");
            if (m.Success) return m.Groups[1].Value;
        }
        return "?";
    }

    // ----------------------------------------------------------------

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string dll, List<string> povs)
    {
        Assembly pl = Assembly.LoadFrom(dll);
        p = pl.GetType(Plugin, true);
        Console.WriteLine("Plugin " + p.GetField("PluginVersion", S).GetValue(null) + ", " + dll);
        p.GetField("log", S).SetValue(null, new BepInEx.Logging.ManualLogSource("test"));
        Ok(new Version((string)p.GetField("PluginVersion", S).GetValue(null)) >= new Version(2, 0, 12), "Version ab 2.0.12");

        // 1) Config und reine Funktionen
        string path = Path.Combine(Path.GetTempPath(), "povgemlevels-volleytest.cfg");
        if (File.Exists(path)) File.Delete(path);
        var cfg = new ConfigFile(path, false);
        Call("BindConfig", cfg);
        var def = new ConfigDefinition("11 - Projectiles", "Extra projectiles cost resources");
        Ok(cfg.ContainsKey(def) && !(bool)cfg[def].BoxedValue, "Config '11 - Projectiles / Extra projectiles cost resources' = aus (Standard)");
        Ok((float)Call("VolleyCost", 12.5f) == 0f && !(bool)p.GetProperty("ExtraShotsPay", S).GetValue(null, null),
           "aus: VolleyCost(12,5) = 0 (Zusatz-Projektil kostet nichts)");
        cfg[def].BoxedValue = true;
        Ok((float)Call("VolleyCost", 12.5f) == 12.5f && (bool)p.GetProperty("ExtraShotsPay", S).GetValue(null, null), "an: VolleyCost(12,5) = 12,5 (wie PoV)");
        cfg[def].BoxedValue = false;
        List<string> use = Body(dll, "VolleyUseStamina");
        int iPay = use.IndexOf("call get_ExtraShotsPay"), iUse = use.FindIndex(x => x.EndsWith("UseStamina"));
        Ok(iPay >= 0 && iUse > iPay && use.GetRange(iPay, iUse - iPay).Exists(x => x.StartsWith("brfalse")),
           "VolleyUseStamina zieht nur bei ExtraShotsPay ab (" + string.Join(" | ", use.ToArray()) + ")");

        foreach (string pov in povs)
        {
            string ver = PovVersion(pov);
            ModuleDefinition mod = ModuleDefinition.ReadModule(pov);
            Console.WriteLine("PoV " + ver + " (" + pov + ")");

            // 2) VolleyResources.Postfix
            List<CodeInstruction> orig = PovIl(mod, "PassiveTree.ProjectileMods/VolleyResources", "Postfix");
            Ok(orig != null, ver + ": PassiveTree.ProjectileMods/VolleyResources.Postfix vorhanden");
            if (orig == null) continue;
            int nOrig = orig.Count;
            int useSt0 = Count(orig, c => Calls(c, "Character", "UseStamina", 1)), useEi0 = Count(orig, c => Calls(c, "Character", "UseEitr", 1));
            int charge0 = Count(orig, c => Calls(c, "Attack_FireProjectileBurst", "Charge", 3));
            int proj0 = Count(orig, c => c.opcode == OpCodes.Stfld && Field(c, "Attack", "m_projectiles"));
            Ok(useSt0 == 1 && useEi0 == 1, ver + ": Ursache: PoV zieht je Zusatz-Projektil ab (UseStamina " + useSt0 + ", UseEitr " + useEi0 + ")");
            object[] a = { new List<CodeInstruction>(orig), null };
            var res = (List<CodeInstruction>)p.GetMethod("VolleyRewrite", S).Invoke(null, a);
            string state = (string)a[1];
            Ok(state.StartsWith("an") && res.Count == nOrig + 2, ver + ": VolleyRewrite '" + state + "', " + nOrig + " -> " + res.Count + " IL");
            int nCost = 0;
            for (int i = 0; i < res.Count; i++)
            {
                if (!Calls(res[i], "PoVGemLevelsPlugin", "VolleyCost", 1)) continue;
                nCost++;
                bool afterSt = i > 0 && Calls(res[i - 1], "Attack", "GetAttackStamina", 0);
                bool afterEi = i > 0 && Calls(res[i - 1], "Attack", "GetAttackEitr", 2);
                bool max = i + 2 < res.Count && Calls(res[i + 1], "Mathf", "Max", 2);
                int loc = max ? Loc(res[i + 2], true) : -1;
                string u = afterSt ? "UseStamina" : "UseEitr";
                int at = -1;
                for (int k = i; k < res.Count; k++) if (Calls(res[k], "Character", u, 1)) { at = k; break; }
                Ok((afterSt || afterEi) && max && loc >= 0, ver + ": VolleyCost direkt hinter " +
                   (afterSt ? "GetAttackStamina()" : afterEi ? "GetAttackEitr(Character, ItemData)" : "?") + " -> Mathf.Max(0, .) -> Variable " + loc);
                Ok(at > 0 && Guarded(res, at, loc), ver + ": PoV prueft genau diese Variable auf > 0 vor " + u + " (Kosten 0 -> kein Abzug)");
                // Kosten x Rate: "ldloc loc; ldc.r4 0; ldsfld Game.m_*Rate; call Max; mul; stloc rate"
                int rate = -1;
                for (int k = i + 3; k + 5 < res.Count && k < i + 40 && rate < 0; k++)
                    if (Loc(res[k], false) == loc && res[k + 4].opcode == OpCodes.Mul &&
                        Field(res[k + 2], "Game", afterSt ? "m_staminaRate" : "m_eitrRate")) rate = Loc(res[k + 5], true);
                bool cap = false;
                for (int k = 0; k + 6 < res.Count; k++)
                    if (Loc(res[k], false) == rate && res[k + 1].opcode == OpCodes.Ldc_R4 && BleUn(res[k + 2]))
                        for (int j = k + 3; j < Math.Min(res.Count, k + 8); j++)
                            if (Calls(res[j], "Player", afterSt ? "GetStamina" : "GetEitr", 0)) cap = true;
                Ok(rate >= 0 && cap, ver + ": Deckel 'Vorrat / Kosten' nur bei Kosten x Rate (Variable " + rate + ") > 0 - Kosten 0 -> kein Deckel");
            }
            Ok(nCost == 2, ver + ": genau 2 VolleyCost-Stellen (" + nCost + ")");
            Ok(proj0 == 1 && Count(res, c => c.opcode == OpCodes.Stfld && Field(c, "Attack", "m_projectiles")) == proj0 &&
               charge0 == 1 && Count(res, c => Calls(c, "Attack_FireProjectileBurst", "Charge", 3)) == charge0,
               ver + ": Projektilzahl (stfld m_projectiles) und Munition (Charge) unveraendert");
            Ok(Count(res, c => Calls(c, "Character", "UseStamina", 1)) == 1 && Count(res, c => Calls(c, "Character", "UseEitr", 1)) == 1,
               ver + ": UseStamina/UseEitr bleiben stehen (Config an = wie PoV)");

            // 3) MeadJarl.Release
            List<CodeInstruction> jo = PovIl(mod, "PassiveTree.MeadJarl", "Release");
            Ok(jo != null, ver + ": PassiveTree.MeadJarl.Release vorhanden");
            if (jo == null) continue;
            int useJ0 = Count(jo, c => Calls(c, "Character", "UseStamina", 1));
            object[] b = { new List<CodeInstruction>(jo), null };
            var jr = (List<CodeInstruction>)p.GetMethod("JarRewrite", S).Invoke(null, b);
            string js = (string)b[1];
            Ok(js.StartsWith("an") && jr.Count == jo.Count + 1, ver + ": JarRewrite '" + js + "', " + jo.Count + " -> " + jr.Count + " IL");
            int shots = -1, jc = -1, ju = -1;
            for (int i = 0; i < jr.Count; i++)
            {
                if (Calls(jr[i], "ProjectileMods", "ThrownShots", 1)) shots = i;
                if (Calls(jr[i], "PoVGemLevelsPlugin", "VolleyCost", 1)) jc = i;
                if (Calls(jr[i], "PoVGemLevelsPlugin", "VolleyUseStamina", 2)) ju = i;
            }
            int costLoc = jc > 0 ? Loc(jr[jc - 1], false) : -1;
            Ok(shots >= 0 && jc == shots + 3 && costLoc >= 0 && jr[jc + 1].opcode == OpCodes.Ldc_R4 && Field(jr[jc + 2], "Game", "m_staminaRate"),
               ver + ": VolleyCost am Deckel-Wert (Variable " + costLoc + ") hinter ThrownShots, vor Game.m_staminaRate");
            Ok(ju > shots && jr[ju].opcode == OpCodes.Call && jr[ju - 1].opcode == OpCodes.Mul && jr[ju - 2].opcode == OpCodes.Conv_R4 &&
               Loc(jr[ju - 4], false) == costLoc, ver + ": VolleyUseStamina ersetzt 'UseStamina(Kosten x Zusatzwuerfe)' (gleiche Kosten-Variable)");
            int firstUse = jr.FindIndex(c => Calls(c, "Character", "UseStamina", 1));
            Ok(useJ0 == 2 && Count(jr, c => Calls(c, "Character", "UseStamina", 1)) == 1 && firstUse >= 0 && firstUse < shots,
               ver + ": Grundpreis des Wurfs (erstes UseStamina) bleibt");

            // 4) fremdes IL bleibt unveraendert
            object[] c1 = { new List<CodeInstruction>(jo), null };
            var r1 = (List<CodeInstruction>)p.GetMethod("VolleyRewrite", S).Invoke(null, c1);
            object[] c2 = { new List<CodeInstruction>(orig), null };
            var r2 = (List<CodeInstruction>)p.GetMethod("JarRewrite", S).Invoke(null, c2);
            Ok(r1.Count == jo.Count && ((string)c1[1]).Contains("nicht gefunden") && r2.Count == nOrig && ((string)c2[1]).Contains("nicht gefunden"),
               ver + ": falsches IL bleibt unveraendert ('" + c1[1] + "')");
        }

        // 5) Einbau
        HashSet<string> init = Strings(dll, "InitVolley");
        Ok(init.Contains("PassiveTree.ProjectileMods+VolleyResources") && init.Contains("Postfix") && init.Contains("PassiveTree.MeadJarl") &&
           init.Contains("Release") && init.Contains("VolleyTranspiler") && init.Contains("JarTranspiler"),
           "InitVolley haengt die Transpiler an VolleyResources.Postfix und MeadJarl.Release");
        Ok(CallerOf(dll, "InitVolley").Count > 0, "InitVolley wird beim Start aufgerufen (" + string.Join(",", CallerOf(dll, "InitVolley").ToArray()) + ")");
        Ok(CallerOf(dll, "BindVolleyConfig").Contains("BindConfig"), "BindVolleyConfig in BindConfig");

        Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle)" : bad + " von " + cases + " FALSCH");
        return bad == 0 ? 0 : 1;
    }

    static List<string> Body(string dll, string method)
    {
        var s = new List<string>();
        foreach (TypeDefinition t in ModuleDefinition.ReadModule(dll).GetTypes())
            foreach (MethodDefinition m in t.Methods)
                if (m.Name == method && m.HasBody)
                    foreach (Ci.Instruction ins in m.Body.Instructions)
                    {
                        var mr = ins.Operand as MethodReference;
                        s.Add(ins.OpCode.Name + (mr != null ? " " + mr.Name : ""));
                    }
        return s;
    }

    static HashSet<string> Strings(string dll, string method)
    {
        var s = new HashSet<string>();
        foreach (TypeDefinition t in ModuleDefinition.ReadModule(dll).GetTypes())
            foreach (MethodDefinition m in t.Methods)
                if ((m.Name == method || m.Name.StartsWith("<" + method + ">")) && m.HasBody)
                    foreach (Ci.Instruction ins in m.Body.Instructions)
                    {
                        if (ins.Operand is string) s.Add((string)ins.Operand);
                        var mr = ins.Operand as MethodReference;
                        if (mr != null) s.Add(mr.Name);
                    }
        return s;
    }

    static List<string> CallerOf(string dll, string method)
    {
        var s = new List<string>();
        foreach (TypeDefinition t in ModuleDefinition.ReadModule(dll).GetTypes())
            foreach (MethodDefinition m in t.Methods)
                if (m.HasBody)
                    foreach (Ci.Instruction ins in m.Body.Instructions)
                    {
                        var mr = ins.Operand as MethodReference;
                        if (mr != null && mr.Name == method && !s.Contains(m.Name)) s.Add(m.Name);
                    }
        return s;
    }
}

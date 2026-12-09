// Offline-Pruefung GE 2.4.4 (Auftrag Manager 7, 08.12.2026: Version 3.0.0 mit PoV 7.5.0). Vier Stellen aus dem Vorabbefund
// (Docs\PoV-7.5.0-Vorabbefund.md, _vorabpruefung\pov750-ergebnisse\A-gems.md):
// (1) GemRuntime.Shoot hat ab PoV 7.5.0 einen neunten Parameter (ItemDrop.ItemData source). Typliste in PoV gegen die Typliste,
//     die GE bindet (ShootHead + Node + GameObject + ItemData); alle fuenf Aufrufe laufen ueber den einen Helfer; Pflichtziel.
// (2) Aura-Luft-Bit: GE liest AuraLooks.AloftBit aus PoV (512 bis 7.4.0, 1024 ab 7.5.0), kein festes 512 mehr.
// (3) Erstkill-Tabellen (TableDef.FirstKill): PoV gibt jede Zeile mit Gewicht > 0 einmal; GE laesst solche Tabellen unberuehrt,
//     die Zahl der Rohsteine je Erstkill bleibt gleich. Ausgefuehrt mit einem Ersatz-Katalog (wie PackTest), Gegenprobe ohne Erkennung.
// (4) Salven-Regel: Shoot ruft Volleys.JoinBoard(p, e) ohne Bedingung; je Gem (Node) und Bild eine Salve; GE nimmt sich nicht aus.
// Teile, die PoV-Code ausfuehren (Reflexion), stehen als "ausgefuehrt" da; alles andere liest nur IL (Mono.Cecil).
// Unter PoV bis 7.4.0 prueft der Test die alte Form (acht Parameter, 512, keine Erstkill-Tabellen, keine Salven).
// Bauen: csc /target:exe /platform:x64 /r:<BepInEx.dll> /r:<Mono.Cecil.dll> Pov750Test.cs
// Aufruf: Pov750Test.exe <Plugin-DLL> <PoV-DLL> <Suchordner...>
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx.Configuration;
using Mono.Cecil;
using Mono.Cecil.Cil;

public sealed class FkCur { public string Id, Family; public float Weight; public int Tier; }
public sealed class FkEnt { public string Id; public float Weight; public int StackMin = 1, StackMax = 1; }
public sealed class FkTab { public string Id; public bool FirstKill; public List<FkEnt> Entries = new List<FkEnt>(); }
public static class FkLoot
{
    public static List<FkCur> Currency = new List<FkCur>();
    public static List<FkTab> Tables = new List<FkTab>();
}
public static class FakeLooksNone { }
public static class FakeLooksCount { const int KindCount = 11; }
public static class FakeLooksBit { const int AloftBit = 4096; const int KindCount = 3; }
public static class FakeLooksBad { const int AloftBit = 1000; }

public static class Pov750Test
{
    const string Plugin = "Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin";
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    const BindingFlags I = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly List<string> dirs = new List<string>();
    static int bad, cases;
    static Type p;

    static readonly string[] Head =
    {
        "UnityEngine.GameObject", "Player", "UnityEngine.Vector3", "UnityEngine.Vector3", "System.Single", "HitData"
    };
    const string NodeT = "PassiveTree.Gems.Node", ItemT = "ItemDrop/ItemData", GoT = "UnityEngine.GameObject";

    static int Main(string[] args)
    {
        if (args.Length < 2) { Console.WriteLine("Aufruf: Pov750Test.exe <Plugin-DLL> <PoV-DLL> <Suchordner...>"); return 2; }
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

    static IEnumerable<TypeDefinition> All(IEnumerable<TypeDefinition> ts)
    {
        foreach (TypeDefinition t in ts) { yield return t; foreach (TypeDefinition n in All(t.NestedTypes)) yield return n; }
    }

    static string Sig(MethodDefinition m)
    {
        return string.Join(", ", m.Parameters.Select(x => x.ParameterType.FullName + " " + x.Name).ToArray());
    }

    static bool Calls(Instruction i, string type, string name)
    {
        if (i.OpCode != OpCodes.Call && i.OpCode != OpCodes.Callvirt) return false;
        var m = i.Operand as MethodReference;
        return m != null && m.Name == name && (type == null || m.DeclaringType.FullName == type);
    }

    static List<string> Tokens(MethodDefinition m)
    {
        var l = new List<string>();
        if (m == null || !m.HasBody) return l;
        foreach (Instruction i in m.Body.Instructions)
            if (i.OpCode == OpCodes.Ldtoken && i.Operand is TypeReference) l.Add(((TypeReference)i.Operand).FullName);
        return l;
    }

    static object SF(string name) { FieldInfo f = p.GetField(name, S); if (f == null) throw new MissingFieldException(Plugin, name); return f.GetValue(null); }
    static void SetSF(string name, object v) { FieldInfo f = p.GetField(name, S); if (f == null) throw new MissingFieldException(Plugin, name); f.SetValue(null, v); }
    static MethodInfo GM(string name) { MethodInfo m = p.GetMethod(name, S); if (m == null) throw new MissingMethodException(Plugin, name); return m; }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string[] args)
    {
        string geVer = "?", povVer = "?";
        ModuleDefinition ge = ModuleDefinition.ReadModule(args[0]);
        ModuleDefinition pov = ModuleDefinition.ReadModule(args[1]);
        TypeDefinition gp = ge.GetType(Plugin);
        if (gp == null) { Console.WriteLine("  FEHLER Plugin-Typ fehlt"); return 2; }
        FieldDefinition fv = gp.Fields.FirstOrDefault(f => f.Name == "PluginVersion");
        if (fv != null && fv.HasConstant) geVer = (string)fv.Constant;
        TypeDefinition pp = pov.GetType("PassiveTree.Plugin");
        FieldDefinition pvf = pp != null ? pp.Fields.FirstOrDefault(f => f.Name == "VERSION") : null;
        if (pvf != null && pvf.HasConstant) povVer = (string)pvf.Constant;
        TypeDefinition tVolleys = pov.GetType("PassiveTree.Volleys");
        TypeDefinition tFirst = pov.GetType("PassiveTree.Loot.FirstKillGifts");
        bool pov75 = tVolleys != null; // Salven und der neunte Parameter kamen zusammen
        Console.WriteLine("Pov750Test: GE " + geVer + " gegen PoV " + povVer + " (Assembly " + pov.Assembly.Name.Version + ", MVID " + pov.Mvid + "), Form " +
                          (pov75 ? "ab 7.5.0" : "bis 7.4.0"));
        var geMethods = new List<MethodDefinition>();
        foreach (TypeDefinition t in All(ge.Types)) foreach (MethodDefinition m in t.Methods) if (m.HasBody) geMethods.Add(m);
        Func<string, MethodDefinition> G = name => gp.Methods.FirstOrDefault(m => m.Name == name);

        // ---------------------------------------------------------------- (1) Shoot
        Console.WriteLine("(1) GemRuntime.Shoot: Typliste und Bindung");
        TypeDefinition tRt = pov.GetType("PassiveTree.Gems.GemRuntime");
        List<MethodDefinition> shoots = tRt != null ? tRt.Methods.Where(m => m.Name == "Shoot").ToList() : new List<MethodDefinition>();
        var want8 = new List<string>(Head) { NodeT, GoT };
        var want9 = new List<string>(want8) { ItemT };
        List<string> want = pov75 ? want9 : want8;
        Ok(shoots.Count == 1, "PoV: genau eine Form von GemRuntime.Shoot (" + shoots.Count + ")" + (shoots.Count > 0 ? ": (" + Sig(shoots[0]) + ")" : ""));
        MethodDefinition shoot = shoots.FirstOrDefault(m => m.Parameters.Select(x => x.ParameterType.FullName).SequenceEqual(want));
        Ok(shoot != null && shoot.IsStatic && shoot.ReturnType.FullName == "Projectile",
           "PoV: Shoot(" + string.Join(", ", want.ToArray()) + ") -> Projectile, statisch (" + want.Count + " Parameter)");
        Ok(shoot != null && shoot.Parameters[5].Name == "h" && shoot.Parameters[6].Name == "e", "PoV: Parameter 6 und 7 heissen h und e (ShootPrefix bindet ueber den Namen)");
        if (pov75) Ok(shoot != null && shoot.Parameters[8].Name == "source", "PoV 7.5.0: neunter Parameter heisst source (ItemDrop.ItemData)");
        if (pov75 && shoot != null)
        {
            // source geht nur an StarterStaves.FitBlast; null aendert dort nichts
            IList<Instruction> il = shoot.Body.Instructions;
            int uses = 0, toFit = 0;
            for (int i = 0; i < il.Count; i++)
            {
                var pd = il[i].Operand as ParameterDefinition;
                if (pd == null || pd.Name != "source") continue;
                uses++;
                if (i + 1 < il.Count && Calls(il[i + 1], "PassiveTree.StarterStaves", "FitBlast")) toFit++;
            }
            Ok(uses == 1 && toFit == 1, "PoV 7.5.0: source wird genau einmal gelesen und geht an StarterStaves.FitBlast (" + uses + "/" + toFit + ")");
            TypeDefinition tSs = pov.GetType("PassiveTree.StarterStaves");
            MethodDefinition fit = tSs != null ? tSs.Methods.FirstOrDefault(m => m.Name == "FitBlast") : null;
            bool nullSafe = false;
            if (fit != null && fit.HasBody && fit.Body.Instructions.Count > 2)
            {
                IList<Instruction> f = fit.Body.Instructions;
                nullSafe = f[0].OpCode == OpCodes.Ldarg_1 && (f[1].OpCode == OpCodes.Brtrue_S || f[1].OpCode == OpCodes.Brtrue) && f[2].OpCode == OpCodes.Ldnull;
            }
            Ok(nullSafe, "PoV 7.5.0: FitBlast(p, null) nimmt keinen Prefab-Namen und passt nichts an (GE gibt source = null)");
        }
        // GE: die Typliste, die ShootOf baut
        MethodDefinition cctor = gp.Methods.FirstOrDefault(m => m.Name == ".cctor"), shootOf = G("ShootOf"), helper = G("Shoot");
        // die Liste in der Reihenfolge des IL: typeof(...) als Typname, der Parameter node als Knoten-Typ; Projectile = Pruefung der Rueckgabe
        var geNine = new List<string>();
        bool retCheck = false;
        if (shootOf != null)
            foreach (Instruction i in shootOf.Body.Instructions)
            {
                var pd = i.Operand as ParameterDefinition;
                string tok = i.OpCode == OpCodes.Ldtoken && i.Operand is TypeReference ? ((TypeReference)i.Operand).FullName : null;
                if (tok == "Projectile") { retCheck = true; continue; }
                if (geNine.Count >= 9) continue;
                if (tok != null) geNine.Add(tok);
                else if (geNine.Count == 6 && ((pd != null && pd.Name == "node") || i.OpCode == OpCodes.Ldarg_1)) geNine.Add(NodeT);
            }
        Ok(geNine.SequenceEqual(want9), "GE: ShootOf bindet die neun Typen (" + string.Join(", ", geNine.ToArray()) + ") = PoVs Liste ab 7.5.0; die ersten acht = PoVs Liste bis 7.4.0");
        Ok(retCheck, "GE: ShootOf verlangt Projectile als Rueckgabe");
        Ok(cctor == null || !Tokens(cctor).Contains("Player"), "GE: kein typeof(Player) im Typ-Initialisierer (das Plugin bliebe sonst in der Offline-Suite unladbar)");
        int getMethods = shootOf != null ? shootOf.Body.Instructions.Count(i => Calls(i, "System.Type", "GetMethod")) : 0;
        Ok(getMethods == 2, "GE: ShootOf sucht zwei Formen (neun Typen, Rueckfall acht): " + getMethods);
        // alle Aufrufe ueber den Helfer
        var callers = new SortedSet<string>();
        var direct = new SortedSet<string>();
        foreach (MethodDefinition m in geMethods)
        {
            IList<Instruction> il = m.Body.Instructions;
            bool loads = false, invokes = false;
            foreach (Instruction i in il)
            {
                var mr = i.Operand as MethodReference;
                if (mr != null && (i.OpCode == OpCodes.Call || i.OpCode == OpCodes.Callvirt))
                {
                    if (mr.Name == "Shoot" && mr.DeclaringType.FullName == Plugin) callers.Add(m.Name);
                    if (mr.Name == "Invoke" && mr.DeclaringType.FullName == "System.Reflection.MethodBase") invokes = true;
                }
                var fr = i.Operand as FieldReference;
                if (fr != null && fr.Name == "mShootFx" && i.OpCode == OpCodes.Ldsfld) loads = true;
            }
            if (loads && invokes) direct.Add(m.Name);
        }
        string[] five = { "BowTick", "HraesvelgBurst", "RavenHitPostfix", "ShaftTick", "ThrowStars" };
        Ok(callers.SetEquals(five), "GE: fuenf Aufrufer des Helfers Shoot (" + string.Join(", ", callers.ToArray()) + ") = Phantom Bows, Hraesvelg's Arrow, Twin Ravens, Hail of Shafts, Wraith Stars");
        // BowTick, ThrowStars ... pruefen mShootFx auf null und rufen danach den Helfer; nur der Helfer ruft Invoke an mShootFx
        Ok(helper != null && helper.Body.Instructions.Any(i => Calls(i, Plugin, "PadArgs")) && helper.Body.Instructions.Any(i => Calls(i, "System.Reflection.MethodBase", "Invoke")),
           "GE: der Helfer fuellt fehlende Parameter ueber PadArgs (source = null) und ruft mShootFx.Invoke");
        int directInvoke = 0; // Invoke direkt hinter einem Lade-Befehl von mShootFx gibt es nur im Helfer
        foreach (MethodDefinition m in geMethods)
        {
            if (m.Name == "Shoot" && m.DeclaringType.FullName == Plugin) continue;
            IList<Instruction> il = m.Body.Instructions;
            for (int i = 0; i + 1 < il.Count; i++)
            {
                var fr = il[i].Operand as FieldReference;
                if (fr == null || fr.Name != "mShootFx" || il[i].OpCode != OpCodes.Ldsfld) continue;
                if (il[i + 1].OpCode == OpCodes.Ldnull && i + 2 < il.Count && il[i + 2].OpCode != OpCodes.Call) directInvoke++; // mShootFx.Invoke(null, ...)
            }
        }
        Ok(directInvoke == 0 && direct.Contains("Shoot"), "GE: kein Aufruf von mShootFx.Invoke ausserhalb des Helfers (" + directInvoke + ")");
        // der Helfer reicht node an Stelle 7 weiter
        bool nodeAt6 = false;
        if (helper != null)
        {
            IList<Instruction> il = helper.Body.Instructions;
            for (int i = 0; i + 2 < il.Count; i++)
            {
                if (il[i].OpCode != OpCodes.Ldc_I4_6) continue;
                var pd = il[i + 1].Operand as ParameterDefinition;
                if (pd != null && pd.Name == "node" && il[i + 2].OpCode == OpCodes.Stelem_Ref) nodeAt6 = true;
            }
        }
        Ok(nodeAt6, "GE: der Helfer gibt den Knoten des Gems unveraendert als siebten Wert weiter (PoVs Parameter e)");
        MethodDefinition prefix = G("ShootPrefix");
        Ok(prefix != null && prefix.Parameters.Count == 2 && prefix.Parameters[0].Name == "h" && prefix.Parameters[0].ParameterType.FullName == "HitData" &&
           prefix.Parameters[1].Name == "e", "GE: ShootPrefix(HitData h, object e)");
        MethodDefinition must = G("MustCheck");
        Ok(must != null && must.Body.Instructions.Any(i => i.OpCode == OpCodes.Ldstr && ((string)i.Operand).StartsWith("GemRuntime.Shoot nicht gebunden")) &&
           must.Body.Instructions.Any(i => i.OpCode == OpCodes.Ldstr && ((string)i.Operand).StartsWith("GemRuntime.Shoot nicht gepatcht")),
           "GE: Shoot ist Pflichtziel (fehlt die Bindung oder der Patch, schreibt MustCheck die Fehlerzeile PFLICHTZIEL FEHLT)");
        int setShoot = geMethods.Sum(m => m.Body.Instructions.Count(i => i.OpCode == OpCodes.Stsfld && ((FieldReference)i.Operand).Name == "mustShootPatch"));
        Ok(setShoot == 1, "GE: der Merker mustShootPatch wird an genau einer Stelle gesetzt (nach harmony.Patch): " + setShoot);

        // ---------------------------------------------------------------- (2) Aura-Luft-Bit
        Console.WriteLine("(2) Aura-Luft-Bit (AuraLooks.AloftBit)");
        TypeDefinition tLooks = pov.GetType("PassiveTree.AuraLooks");
        FieldDefinition fBit = tLooks != null ? tLooks.Fields.FirstOrDefault(f => f.Name == "AloftBit") : null;
        FieldDefinition fCount = tLooks != null ? tLooks.Fields.FirstOrDefault(f => f.Name == "KindCount") : null;
        int povBit = fBit != null && fBit.HasConstant ? Convert.ToInt32(fBit.Constant) : -1, povCount = fCount != null && fCount.HasConstant ? Convert.ToInt32(fCount.Constant) : -1;
        TypeDefinition tKind = tLooks != null ? tLooks.NestedTypes.FirstOrDefault(t => t.Name == "Kind") : null;
        bool bulwark = tKind != null && tKind.Fields.Any(f => f.Name == "Bulwark");
        Ok(povBit > 0 && povBit == (1 << povCount), "PoV: AloftBit " + povBit + " = 1 << KindCount (" + povCount + ")");
        Ok(povBit == (bulwark ? 1024 : 512), "PoV: " + (bulwark ? "mit der Art Bulwark (Hird's Bulwark) ist das Bit 1024" : "ohne die Art Bulwark ist das Bit 512"));
        int fixed512 = 0, readBit = 0;
        foreach (MethodDefinition m in geMethods)
        {
            IList<Instruction> il = m.Body.Instructions;
            bool mask = il.Any(i => i.OpCode == OpCodes.Ldsfld && ((FieldReference)i.Operand).Name == "povMaskKey");
            if (!mask) continue;
            for (int i = 0; i + 1 < il.Count; i++)
            {
                if (il[i + 1].OpCode != OpCodes.And) continue;
                if (il[i].OpCode == OpCodes.Ldc_I4 && (int)il[i].Operand == 512) fixed512++;
                if (il[i].OpCode == OpCodes.Ldsfld && ((FieldReference)il[i].Operand).Name == "povAloftBit") readBit++;
            }
        }
        Ok(fixed512 == 0 && readBit == 1, "GE: die Maske aus PoVs MaskKey wird mit povAloftBit verglichen (" + readBit + "), nicht mehr mit festem 512 (" + fixed512 + ")");

        // ---------------------------------------------------------------- (3) Erstkill-Tabellen (PoV)
        Console.WriteLine("(3) Erstkill-Tabellen");
        TypeDefinition tCat = pov.GetType("PassiveTree.Loot.LootCatalog");
        TypeDefinition tTab = tCat != null ? tCat.NestedTypes.FirstOrDefault(t => t.Name == "TableDef") : null;
        FieldDefinition fFk = tTab != null ? tTab.Fields.FirstOrDefault(f => f.Name == "FirstKill") : null;
        Ok((tFirst != null) == (fFk != null && fFk.FieldType.FullName == "System.Boolean"),
           "PoV: TableDef.FirstKill (bool) " + (fFk != null ? "da" : "fehlt") + ", FirstKillGifts " + (tFirst != null ? "da" : "fehlt"));
        int fkTables = 0, fkStones = 0, fkOther = 0;
        var fkPer = new SortedDictionary<int, int>();
        EmbeddedResource cat = pov.Resources.OfType<EmbeddedResource>().FirstOrDefault(r => r.Name.EndsWith("loot.catalog.json"));
        if (cat != null)
        {
            string json = Encoding.UTF8.GetString(cat.GetResourceData());
            foreach (Match mm in Regex.Matches(json, "\"firstKill\"\\s*:\\s*true"))
            {
                fkTables++;
                int a = json.IndexOf("\"entries\"", mm.Index, StringComparison.Ordinal), b = a >= 0 ? json.IndexOf(']', a) : -1;
                if (b < 0) continue;
                string part = json.Substring(a, b - a);
                int n = Regex.Matches(part, "\"id\"\\s*:\\s*\"PT_GemUncut").Count, all = Regex.Matches(part, "\"id\"\\s*:").Count;
                int w1 = Regex.Matches(part, "\"weight\"\\s*:\\s*1\\s*,").Count;
                fkStones += n;
                if (all != n || w1 != all) fkOther++;
                int c; fkPer.TryGetValue(n, out c); fkPer[n] = c + 1;
            }
        }
        if (tFirst != null)
        {
            MethodDefinition give = tFirst.Methods.FirstOrDefault(m => m.Name == "Give");
            bool each = false, stack = false, add = false, pick = false;
            if (give != null)
            {
                IList<Instruction> il = give.Body.Instructions;
                for (int i = 0; i + 2 < il.Count; i++)
                {
                    var fr = il[i].Operand as FieldReference;
                    if (fr != null && fr.Name == "Weight" && fr.DeclaringType.Name == "EntryDef" && il[i + 1].OpCode == OpCodes.Ldc_R4 && (float)il[i + 1].Operand == 0f &&
                        (il[i + 2].OpCode == OpCodes.Ble || il[i + 2].OpCode == OpCodes.Ble_S || il[i + 2].OpCode == OpCodes.Ble_Un || il[i + 2].OpCode == OpCodes.Ble_Un_S)) each = true;
                    if (fr != null && fr.Name == "StackMin" && fr.DeclaringType.Name == "EntryDef") stack = true;
                    var mr = il[i].Operand as MethodReference;
                    if (mr != null && mr.Name == "Add" && mr.DeclaringType.FullName.Contains("LootDrops/Reward")) add = true;
                    if (mr != null && (mr.Name.StartsWith("Pick") || mr.Name.StartsWith("Roll") || mr.Name.StartsWith("Weighted")) && mr.DeclaringType.FullName.StartsWith("PassiveTree.Loot")) pick = true;
                }
            }
            Ok(give != null && each && stack && add && !pick, "PoV: FirstKillGifts.Give legt fuer JEDE Zeile mit Gewicht > 0 eine Belohnung an (kein Wuerfeln nach Gewicht)");
            Ok(fkTables > 0 && fkOther == 0, "PoV-Katalog: " + fkTables + " Erstkill-Tabellen, " + fkStones + " Rohsteine, nur alte Rohstein-Sorten mit Gewicht 1 (" +
                                             string.Join(", ", fkPer.Select(kv => kv.Value + " x " + kv.Key + " Steine").ToArray()) + ")");
        }
        else Console.WriteLine("         PoV-Katalog: " + fkTables + " Erstkill-Tabellen (diese Fassung kennt keine)");

        // ---------------------------------------------------------------- (4) Salven-Regel (PoV)
        Console.WriteLine("(4) Salven-Regel");
        var strikeCallers = new SortedSet<string>();
        var joinCallers = new SortedSet<string>();
        if (pov75 && shoot != null)
        {
            IList<Instruction> il = shoot.Body.Instructions;
            int at = -1;
            for (int i = 1; i < il.Count; i++)
                if (Calls(il[i], "PassiveTree.Volleys", "JoinBoard")) { at = i; break; }
            var pe = at > 0 ? il[at - 1].Operand as ParameterDefinition : null;
            Ok(at > 0 && pe != null && pe.Name == "e", "PoV: Shoot ruft Volleys.JoinBoard(p, e) mit dem Knoten des Gems");
            bool skip = false; // ein Sprung von vor dem Aufruf hinter den Aufruf wuerde ihn bedingt machen
            for (int i = 0; i < at; i++)
            {
                var tgt = il[i].Operand as Instruction;
                if (tgt != null && tgt.Offset > il[at].Offset) skip = true;
            }
            int firstRet = -1;
            for (int i = 0; i < il.Count; i++) if (il[i].OpCode == OpCodes.Ret) { firstRet = i; break; }
            Ok(at > 0 && !skip && firstRet >= 0 && firstRet < at, "PoV: der Aufruf ist unbedingt (einziger frueher Ausgang: Prefab ohne Projectile)");
            MethodDefinition jb = tVolleys.Methods.FirstOrDefault(m => m.Name == "JoinBoard");
            bool gem = false, frame = false, next = false, join = false;
            if (jb != null)
                foreach (Instruction i in jb.Body.Instructions)
                {
                    var fr = i.Operand as FieldReference;
                    if (fr != null && fr.Name == "boardGem") gem = true;
                    if (Calls(i, "UnityEngine.Time", "get_frameCount")) frame = true;
                    if (Calls(i, "PassiveTree.Volleys", "Next")) next = true;
                    if (Calls(i, "PassiveTree.Volleys", "Join")) join = true;
                }
            Ok(gem && frame && next && join, "PoV: JoinBoard = eine Salve je Knoten (boardGem) und Bild (Time.frameCount); sonst Volleys.Next");
            MethodDefinition free = tVolleys.Methods.FirstOrDefault(m => m.Name == "get_Free");
            Ok(free != null && free.Body.Instructions.Any(i => i.OpCode == OpCodes.Ldc_I4 && (int)i.Operand == 546), "PoV: einzige Ausnahme ist der Wert 546 des Spielers (Volleys.Free), nichts je Gem");
            foreach (TypeDefinition t in All(pov.Types))
                foreach (MethodDefinition m in t.Methods)
                {
                    if (!m.HasBody || t.FullName == "PassiveTree.Volleys") continue;
                    foreach (Instruction i in m.Body.Instructions)
                    {
                        if (Calls(i, "PassiveTree.Volleys", "Strike") || Calls(i, "PassiveTree.Volleys", "Blocked")) strikeCallers.Add(t.FullName + "." + m.Name);
                        if (Calls(i, "PassiveTree.Volleys", "Join") || Calls(i, "PassiveTree.Volleys", "JoinBoard")) joinCallers.Add(t.FullName + "." + m.Name);
                    }
                }
            Ok(strikeCallers.Count > 0, "PoV: Treffer fragen die Salve ab (Volleys.Strike/Blocked) in " + string.Join(", ", strikeCallers.ToArray()));
            Console.WriteLine("         Volleys.Join/JoinBoard gerufen aus: " + string.Join(", ", joinCallers.ToArray()));
        }
        else Console.WriteLine("         diese PoV-Fassung hat keine Salven (Volleys fehlt); Shoot mit acht Parametern");
        var geStrings = new HashSet<string>();
        var geRefs = new HashSet<string>();
        foreach (MethodDefinition m in geMethods)
            foreach (Instruction i in m.Body.Instructions)
            {
                if (i.OpCode == OpCodes.Ldstr) geStrings.Add((string)i.Operand);
                var mr = i.Operand as MemberReference;
                if (mr != null && mr.DeclaringType != null) geRefs.Add(mr.DeclaringType.FullName);
            }
        var volleyNames = geStrings.Where(s => s.Contains("PassiveTree.Volleys") || s.Contains("VolleyShot") || s.Contains("JoinBoard") || s == "Volleys").ToList();
        Ok(volleyNames.Count == 0 && !geRefs.Any(r => r.Contains("VolleyShot")), "GE: nennt weder PassiveTree.Volleys noch VolleyShot noch JoinBoard: keine Ausnahme fuer eigene Gems (" + volleyNames.Count + ")");

        // ---------------------------------------------------------------- (5) Namen, Stufen, neue Aura (nur lesen)
        Console.WriteLine("(5) Umbenennung, Stufen, Hird's Bulwark");
        TypeDefinition tItems = pov.GetType("PassiveTree.Gems.GemItems");
        bool uncutEffect = false;
        foreach (TypeDefinition t in All(pov.Types))
        {
            if (uncutEffect) break;
            foreach (MethodDefinition m in t.Methods)
                if (m.HasBody && m.Body.Instructions.Any(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == "PT_GemUncutEffect")) { uncutEffect = true; break; }
        }
        Ok(tItems != null && uncutEffect, "PoV: das Prefab PT_GemUncutEffect gibt es weiter (nur der Anzeigename wechselt)");
        TypeDefinition tRole = pov.GetType("PassiveTree.Gems.Role");
        string roles = tRole != null ? string.Join(", ", tRole.Fields.Where(f => f.HasConstant).Select(f => f.Name + " " + f.Constant).ToArray()) : "";
        Ok(roles == "Trigger 0, Effect 1, Support 2, Aura 3, Technique 4, Gift 5", "PoV: Rollen unveraendert (" + roles + ")");
        var tierWords = geStrings.Where(s => s.IndexOf("tiers9", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("Sigil", StringComparison.Ordinal) >= 0 ||
                                             s.IndexOf("Essence", StringComparison.Ordinal) >= 0 || s.IndexOf("Chisel", StringComparison.Ordinal) >= 0).ToList();
        Ok(tierWords.Count == 0, "GE: nennt weder Sigils noch Essenzen noch Chisels noch die Marke tiers9 (umgedrehte Stufen treffen GE nicht): " + tierWords.Count);
        var cardWords = geStrings.Where(s => s == "ClassicCrest" || s == "GemCrest" || s == "ClassicSurface" || s == "PanelWidth").ToList();
        Ok(cardWords.Count == 0, "GE: bindet keinen der entfallenen Zeichenwege der klassischen Karte (ClassicCrest, GemCrest, ClassicSurface, PanelWidth)");
        bool povBlock = false;
        foreach (TypeDefinition t in All(pov.Types))
        {
            if (povBlock) break;
            foreach (MethodDefinition m in t.Methods)
                if (m.HasBody && m.Body.Instructions.Any(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == "block-aura")) { povBlock = true; break; }
        }
        Ok(!geStrings.Contains("block-aura") && !geStrings.Contains("Hird's Bulwark"),
           "GE: eigene Ids und Namen treffen PoVs neue Aura nicht (PoV block-aura " + (povBlock ? "da" : "fehlt") + ", GE hat senf-block-aura und senf-armour-aura 'Iron Bulwark')");
        if (povBlock) Console.WriteLine("         Hinweis: PoVs Hird's Bulwark (block-aura) steht nicht in GEs Tabelle der festen Eitr-Reserve; sie behaelt PoVs eigene Reserve. Wirkung neben Skjaldborg (senf-block-aura): nur im Spiel.");
        ge.Dispose();
        pov.Dispose();

        // ---------------------------------------------------------------- (6) ausgefuehrt: GE-Code mit PoVs Typen
        Console.WriteLine("(6) Ausgefuehrt (Reflexion)");
        Assembly pl = Assembly.LoadFrom(args[0]);
        p = pl.GetType(Plugin, true);
        Assembly pa = null;
        try { pa = Assembly.LoadFrom(args[1]); }
        catch (Exception e) { Ok(false, "PoV-DLL laden: " + e.GetType().Name + ": " + e.Message); }
        if (pa != null)
        {
            // Aura-Luft-Bit an PoVs echtem Typ
            Type rLooks = pa.GetType("PassiveTree.AuraLooks", true);
            object[] a1 = { rLooks, null };
            int bit = (int)GM("AloftBitOf").Invoke(null, a1);
            Ok(bit == povBit && (string)a1[1] == "AuraLooks.AloftBit", "ausgefuehrt: AloftBitOf(PoVs AuraLooks) = " + bit + " (" + a1[1] + ")");
            // Shoot-Bindung an PoVs echten Typen: unter .NET Framework laedt Valheims Player nicht (Schnittstelle mit Methodenrumpf),
            // ShootOf laesst sich deshalb hier nicht ausfuehren. Kein Fehler des Tests; die Bindung selbst zeigt erst das Spiel
            // (Startzeile "Pflichtziele gebunden: ..., GemRuntime.Shoot/9").
            try
            {
                Type rRt = pa.GetType("PassiveTree.Gems.GemRuntime", true), rNode = pa.GetType("PassiveTree.Gems.Node", true);
                var mi = (MethodInfo)GM("ShootOf").Invoke(null, new object[] { rRt, rNode });
                int n = mi != null ? mi.GetParameters().Length : 0;
                Ok(mi != null && n == want.Count, "ausgefuehrt: ShootOf(PoVs GemRuntime, Node) bindet Shoot/" + n);
            }
            catch (Exception e)
            {
                Exception x = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
                Console.WriteLine("         Hinweis: ShootOf an PoVs echten Typen hier nicht ausfuehrbar (" + x.GetType().Name + "); die Typliste ist oben am IL geprueft");
            }
            // PadArgs an einer Methode mit neun Parametern wie PoVs Shoot (letzter: Verweis-Typ ohne Vorgabewert)
            MethodInfo nineM = typeof(Pov750Test).GetMethod("Nine", S), eightM = typeof(Pov750Test).GetMethod("Eight", S);
            var given = new object[] { 1, 2, 3, 4, 5f, 6, 7, 8 };
            var padded = (object[])GM("PadArgs").Invoke(null, new object[] { nineM, given });
            var same = (object[])GM("PadArgs").Invoke(null, new object[] { eightM, given });
            Ok(padded.Length == 9 && padded[8] == null && padded[6].Equals(7) && ReferenceEquals(same, given),
               "ausgefuehrt: PadArgs fuellt acht Werte fuer neun Parameter mit null auf (source), der Knoten bleibt an Stelle 7; bei acht Parametern unveraendert");
            // TableDef.FirstKill ueber GEs PovField
            Type rCat = pa.GetType("PassiveTree.Loot.LootCatalog", true), rTab = rCat.GetNestedType("TableDef", BindingFlags.Public | BindingFlags.NonPublic);
            var rf = (FieldInfo)GM("PovField").Invoke(null, new object[] { rTab, "FirstKill" });
            Ok((rf != null && rf.FieldType == typeof(bool)) == (tFirst != null), "ausgefuehrt: PovField(TableDef, FirstKill) " + (rf != null ? "bindet ein bool-Feld" : "gibt null (PoV kennt keine Erstkill-Tabellen)"));
            if (rf != null)
            {
                try
                {
                    object tab = Activator.CreateInstance(rTab, true);
                    SetSF("fTabFirstKill", rf);
                    bool before = (bool)GM("IsFirstKillTable").Invoke(null, new[] { tab });
                    rf.SetValue(tab, true);
                    bool after = (bool)GM("IsFirstKillTable").Invoke(null, new[] { tab });
                    Ok(!before && after, "ausgefuehrt: IsFirstKillTable an PoVs echter TableDef (false, nach FirstKill = true: true)");
                }
                catch (Exception e) { Ok(false, "ausgefuehrt: PoVs TableDef nicht anlegbar (" + e.GetType().Name + ": " + e.Message + ")"); }
            }
        }
        string f0, f1, f2, f3, f4;
        int b0 = Aloft(typeof(FakeLooksNone), out f0), b1 = Aloft(typeof(FakeLooksCount), out f1), b2 = Aloft(typeof(FakeLooksBit), out f2),
            b3 = Aloft(typeof(FakeLooksBad), out f3), b4 = Aloft(null, out f4);
        Ok(b0 == 512 && b1 == 2048 && b2 == 4096 && b3 == 512 && b4 == 512,
           "ausgefuehrt: AloftBitOf ohne Konstante 512 (" + f0 + "), nur KindCount 11 -> 2048 (" + f1 + "), Konstante 4096 (" + f2 + "), keine Zweierpotenz -> 512, ohne Typ 512");

        // Erstkill mit Ersatz-Katalog
        SetSF("log", new BepInEx.Logging.ManualLogSource("test"));
        string path = Path.Combine(Path.GetTempPath(), "povgemlevels-pov750test.cfg");
        if (File.Exists(path)) File.Delete(path);
        var cfg = new ConfigFile(path, false);
        GM("BindConfig").Invoke(null, new object[] { cfg });
        SetSF("fLootCurrency", typeof(FkLoot).GetField("Currency"));
        SetSF("fLootTables", typeof(FkLoot).GetField("Tables"));
        SetSF("fCurId", typeof(FkCur).GetField("Id"));
        SetSF("fCurWeight", typeof(FkCur).GetField("Weight"));
        SetSF("fCurFamily", typeof(FkCur).GetField("Family"));
        SetSF("fTabId", typeof(FkTab).GetField("Id"));
        SetSF("fTabEntries", typeof(FkTab).GetField("Entries"));
        SetSF("fEntId", typeof(FkEnt).GetField("Id"));
        SetSF("fEntWeight", typeof(FkEnt).GetField("Weight"));
        SetSF("allMade", true);
        float factor = Convert.ToSingle(GM("UncutFactorNow").Invoke(null, null));
        float auraW = ((ConfigEntry<float>)SF("cfgAuraUncutWeight")).Value;
        Ok(((ConfigEntry<bool>)SF("cfgUnified")).Value, "Ersatz-Katalog: 'One Uncut Gem' ist an (Vorgabe), Faktor " + factor + ", Gewicht Uncut Aura Gem " + auraW);

        // A) mit Erkennung (2.4.4 unter PoV 7.5.0)
        SetSF("fTabFirstKill", typeof(FkTab).GetField("FirstKill"));
        FkTab fk1, fk2, boss, jewels;
        Fill(out fk1, out fk2, out boss, out jewels);
        Run();
        Ok(Stones(fk1) == 2 && Stones(fk2) == 2 && Ids(fk1) == "PT_GemUncutSupport,PT_GemUncutTrigger" && Ids(fk2) == "PT_GemUncutEffect,PT_GemUncutSupport",
           "Erstkill: Tabellen unberuehrt, PoVs Regel gibt 2 und 2 Rohsteine wie ohne GE (" + Ids(fk1) + " | " + Ids(fk2) + ")");
        Ok(fk1.Entries.All(e => e.Weight == 1f) && fk2.Entries.All(e => e.Weight == 1f), "Erstkill: jede Zeile behaelt Gewicht 1, keine Zeile Uncut Gem oder Uncut Aura Gem dazu");
        Ok((int)SF("firstKillTables") == 2, "Erstkill: GE zaehlt 2 Erstkill-Tabellen (fuer die Startzeile)");
        FkEnt own = boss.Entries.Find(e => e.Id == "PT_GemUncutAll");
        float wantSum = (110f + 130f + 130f + Math.Max(0f, auraW)) * factor;
        Ok(own != null && Stones(boss) == 1 && Math.Abs(own.Weight - wantSum) < 0.01f,
           "gewuerfelte Tabelle boss-gems: wie bisher eine Zeile Uncut Gem mit der Summe der alten Gewichte x Faktor (" + (own != null ? own.Weight.ToString() : "-") + " = " + wantSum + "), alte Sorten 0");
        Ok(jewels.Entries.Count == 1, "Tabelle ohne Rohsteine bleibt");

        // B) Gegenprobe ohne Erkennung (so verhielt sich 2.4.3; so bleibt es unter PoV bis 7.4.0, wo es keine Erstkill-Tabellen gibt)
        SetSF("fTabFirstKill", null);
        Fill(out fk1, out fk2, out boss, out jewels);
        Run();
        Ok(Stones(fk1) == 1 && Stones(fk2) == 1, "Gegenprobe ohne Erkennung: aus 2 Rohsteinen je Erstkill wird 1 (" + Stones(fk1) + ", " + Stones(fk2) + "): der Fehler, den 2.4.4 behebt");

        Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle, GE " + geVer + ", PoV " + povVer + ")" : bad + " von " + cases + " Faellen FALSCH");
        return bad == 0 ? 0 : 1;
    }

    static object Nine(object a, object b, object c, object d, float e, object f, object g, object h, string source) { return null; }
    static object Eight(object a, object b, object c, object d, float e, object f, object g, object h) { return null; }

    static int Aloft(Type t, out string from)
    {
        object[] a = { t, null };
        int v = (int)GM("AloftBitOf").Invoke(null, a);
        from = (string)a[1];
        return v;
    }

    // PoVs Regel in FirstKillGifts.Give: jede Zeile mit Gewicht > 0 gibt einen Stapel (hier je 1)
    static int Stones(FkTab t) { int n = 0; foreach (FkEnt e in t.Entries) if (e.Weight > 0f) n += e.StackMin; return n; }
    static string Ids(FkTab t) { return string.Join(",", t.Entries.Where(e => e.Weight > 0f).Select(e => e.Id).ToArray()); }

    static void Fill(out FkTab fk1, out FkTab fk2, out FkTab boss, out FkTab jewels)
    {
        foreach (string n in new[] { "allLootRows", "oldLootWeights", "auraTableRows", "auraTableIds" })
        {
            object o = SF(n);
            o.GetType().GetMethod("Clear").Invoke(o, null);
        }
        FkLoot.Currency.Clear();
        FkLoot.Tables.Clear();
        FkLoot.Currency.Add(new FkCur { Id = "PT_GemUncutTrigger", Family = "skill-gems", Weight = 110 });
        FkLoot.Currency.Add(new FkCur { Id = "PT_GemUncutEffect", Family = "skill-gems", Weight = 130, Tier = 1 });
        FkLoot.Currency.Add(new FkCur { Id = "PT_GemUncutSupport", Family = "skill-gems", Weight = 130 });
        fk1 = new FkTab { Id = "eikthyr-first-gems", FirstKill = true };
        fk1.Entries.Add(new FkEnt { Id = "PT_GemUncutSupport", Weight = 1 });
        fk1.Entries.Add(new FkEnt { Id = "PT_GemUncutTrigger", Weight = 1 });
        fk2 = new FkTab { Id = "elder-first-gems", FirstKill = true };
        fk2.Entries.Add(new FkEnt { Id = "PT_GemUncutEffect", Weight = 1 });
        fk2.Entries.Add(new FkEnt { Id = "PT_GemUncutSupport", Weight = 1 });
        boss = new FkTab { Id = "boss-gems" };
        boss.Entries.Add(new FkEnt { Id = "PT_GemUncutTrigger", Weight = 110 });
        boss.Entries.Add(new FkEnt { Id = "PT_GemUncutEffect", Weight = 130 });
        boss.Entries.Add(new FkEnt { Id = "PT_GemUncutSupport", Weight = 130 });
        jewels = new FkTab { Id = "treasure-jewels" };
        jewels.Entries.Add(new FkEnt { Id = "PT_Jewel", Weight = 5 });
        FkLoot.Tables.Add(fk1); FkLoot.Tables.Add(fk2); FkLoot.Tables.Add(boss); FkLoot.Tables.Add(jewels);
    }

    // wie LootLoadPostfix: erst die Zeile Uncut Aura Gem, dann das Zusammenlegen (ohne den Waehrungs-Pool, der ein Unity-Objekt braucht)
    static void Run()
    {
        GM("AddAuraLoot").Invoke(null, null);
        GM("MergeUncutTables").Invoke(null, new object[] { FkLoot.Tables });
        GM("ApplyUncutLoot").Invoke(null, null);
    }
}

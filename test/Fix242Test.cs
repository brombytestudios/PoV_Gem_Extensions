// Offline-Pruefung 2.4.2: Korrekturen aus dem Gegenlesen C2 (Docs\SkillGems-2.4.0-Gegenlesen.md), am IL der fertigen DLL.
// Mono.Cecil liest nur IL und Metadaten; nichts wird geladen oder ausgefuehrt. Das VERHALTEN des Kerns prueft MsMigrateTest
// (A15 bis A20), die Zahlen der Klemmen LevelTest; hier steht, dass der Aufruf-Teil im Plugin so gebaut ist, wie er soll.
// (1) W1: der Kern liest die Kennung ueber UidOf (pt.uid, sonst Huelle), nie mehr nur pt.uid; das Plugin liest PoVs Huelle
//         ueber GearEnvelope.Of und Guid, schreibt dabei nichts und sucht PoVs schreibendes UidOf nirgends,
// (2) W2: MsRunFor ruft den Kern mit vier Argumenten (Katalog-Abfrage MsKnownGem); neue Zustaende und Zaehler; die Nachschau
//         leert Merker ohne Gem, gilt je Charakter (GetPlayerID) und wartet auf PoVs Abgleich (ItemGrants.Synced),
// (3) H1: bei unbekanntem Schema kehrt MsRunFor nach der Warnzeile zurueck, bevor eine Nachschau angesetzt wird,
// (4) Klemmen: CostCutClamp, CostMoreSafe, ValueClampPostfix an GemCatalog.Value, Wert 0,975, Schluessel "cheaper",
// (5) Pflichtziele: MustCheck aus Awake, Fehlerzeile, drei Merker werden gesetzt; DealInnerOf und DealPeriodicInnerOf laufen
//         nur noch ueber MustFind (H9),
// (6) sonst wie 2.4.1: MonoBehaviour-Typen, Ressourcen, Black Hole sendet weiter.
// Bauen: csc /target:exe /r:Mono.Cecil.dll Fix242Test.cs      Aufruf: Fix242Test.exe <GE-DLL> <Vergleichs-DLL 2.4.1> <Suchordner mit Mono.Cecil.dll ...>
using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

static class Fix242Test
{
    static int bad, cases;
    static void Ok(bool c, string what) { cases++; if (!c) bad++; Console.WriteLine((c ? "  ok   " : "  FALSCH ") + what); }

    static IEnumerable<TypeDefinition> Types(ModuleDefinition m)
    {
        var todo = new Stack<TypeDefinition>(m.Types);
        while (todo.Count > 0) { TypeDefinition t = todo.Pop(); yield return t; foreach (TypeDefinition n in t.NestedTypes) todo.Push(n); }
    }

    static MethodDefinition M(TypeDefinition t, string name) { return t != null ? t.Methods.FirstOrDefault(x => x.Name == name) : null; }

    // alle Anweisungen einer Methode samt ihrer Lambdas (verschachtelte Typen und <...>-Methoden, die sie anlegt oder ruft)
    static List<Instruction> Body(MethodDefinition m)
    {
        var all = new List<Instruction>();
        var seen = new HashSet<MethodDefinition>();
        var todo = new Stack<MethodDefinition>();
        if (m != null) todo.Push(m);
        while (todo.Count > 0)
        {
            MethodDefinition x = todo.Pop();
            if (!seen.Add(x) || !x.HasBody) continue;
            foreach (Instruction i in x.Body.Instructions)
            {
                all.Add(i);
                var md = i.Operand as MethodDefinition;
                if (md != null && md.DeclaringType.IsNested && md.DeclaringType.Name.StartsWith("<", StringComparison.Ordinal)) todo.Push(md);
                if (md != null && md.DeclaringType == m.DeclaringType && md.Name.StartsWith("<", StringComparison.Ordinal)) todo.Push(md);
            }
        }
        return all;
    }

    static bool Calls(List<Instruction> b, string name) { return b.Any(i => { var r = i.Operand as MethodReference; return r != null && r.Name == name; }); }
    static int CallCount(List<Instruction> b, string name) { return b.Count(i => { var r = i.Operand as MethodReference; return r != null && r.Name == name && (i.OpCode.Code == Code.Call || i.OpCode.Code == Code.Callvirt); }); }
    static bool Field(List<Instruction> b, string name) { return b.Any(i => { var f = i.Operand as FieldReference; return f != null && f.Name == name; }); }
    static bool Str(List<Instruction> b, string s) { return b.Any(i => i.OpCode.Code == Code.Ldstr && (string)i.Operand == s); }
    static bool StrPart(List<Instruction> b, string s) { return b.Any(i => i.OpCode.Code == Code.Ldstr && ((string)i.Operand).IndexOf(s, StringComparison.Ordinal) >= 0); }
    static bool Ftn(List<Instruction> b, string name) { return b.Any(i => i.OpCode.Code == Code.Ldftn && ((MethodReference)i.Operand).Name == name); }
    static bool HasCatch(MethodDefinition m) { return m != null && m.HasBody && m.Body.ExceptionHandlers.Any(h => h.HandlerType == ExceptionHandlerType.Catch); }

    static List<string> MonoTypes(ModuleDefinition m)
    {
        var set = new HashSet<string>();
        bool grew = true;
        while (grew)
        {
            grew = false;
            foreach (TypeDefinition t in Types(m))
            {
                if (t.BaseType == null || set.Contains(t.FullName)) continue;
                string b = t.BaseType.FullName;
                if (b == "UnityEngine.MonoBehaviour" || b == "BepInEx.BaseUnityPlugin" || set.Contains(b)) { set.Add(t.FullName); grew = true; }
            }
        }
        return set.OrderBy(x => x, StringComparer.Ordinal).ToList();
    }

    static int ConstInt(TypeDefinition t, string name) { FieldDefinition f = t != null ? t.Fields.FirstOrDefault(x => x.Name == name) : null; return f != null && f.HasConstant ? (int)f.Constant : -1; }

    static int Main(string[] a)
    {
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object s, ResolveEventArgs e)
        {
            string name = new System.Reflection.AssemblyName(e.Name).Name + ".dll";
            foreach (string d in a)
            {
                if (!System.IO.Directory.Exists(d)) continue;
                string f = System.IO.Path.Combine(d, name);
                if (System.IO.File.Exists(f)) return System.Reflection.Assembly.LoadFrom(f);
            }
            return null;
        };
        return Run(a);
    }

    static int Run(string[] a)
    {
        try
        {
            ModuleDefinition ge = ModuleDefinition.ReadModule(a[0]);
            ModuleDefinition old = ModuleDefinition.ReadModule(a[1]);
            TypeDefinition p = Types(ge).First(t => t.FullName == "Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin");
            TypeDefinition po = Types(old).First(t => t.FullName == "Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin");
            TypeDefinition mig = Types(ge).First(t => t.FullName == "Senfdeckel.PoVGemLevels.MsMigrate");
            TypeDefinition migOld = Types(old).First(t => t.FullName == "Senfdeckel.PoVGemLevels.MsMigrate");
            TypeDefinition item = Types(ge).First(t => t.FullName == "Senfdeckel.PoVGemLevels.MsItem");
            TypeDefinition place = Types(ge).First(t => t.FullName == "Senfdeckel.PoVGemLevels.MsPlace");
            TypeDefinition res = Types(ge).First(t => t.FullName == "Senfdeckel.PoVGemLevels.MsMigrateResult");
            FieldDefinition pv = p.Fields.FirstOrDefault(f => f.Name == "PluginVersion");
            string ver = pv != null ? (string)pv.Constant : "?";
            Ok(new Version(ver) >= new Version(2, 4, 2), "Fassung " + ver + " (ab 2.4.2)");

            // (1) W1
            MethodDefinition plan = M(mig, "Plan"), planOld = M(migOld, "Plan"), uidOf = M(mig, "UidOf"), gear = M(mig, "GearGuid");
            List<Instruction> bPlan = Body(plan), bPlanOld = Body(planOld), bUid = Body(uidOf), bGear = Body(gear);
            Ok(uidOf != null && gear != null && item.Fields.Any(f => f.Name == "Uid" && f.FieldType.FullName == "System.String"), "Kern: UidOf, GearGuid und das Feld MsItem.Uid vorhanden");
            Ok(CallCount(bPlan, "UidOf") >= 2 && !Str(bPlan, "pt.uid"), "Kern: Plan liest die Kennung nur ueber UidOf (Hotbar und Platz), nie mehr direkt pt.uid");
            Ok(Str(bPlanOld, "pt.uid") && !Calls(bPlanOld, "UidOf"), "Gegenprobe: in der Vergleichs-DLL liest Plan direkt pt.uid");
            Ok(Str(bUid, "pt.uid") && Str(bUid, "pt.gear") && Field(bUid, "Uid") && Calls(bUid, "GearGuid"), "Kern: UidOf = pt.uid, sonst MsItem.Uid, sonst Huelle pt.gear");
            Ok(Calls(bGear, "FromBase64String") && Calls(bGear, "ReadInt32") && Calls(bGear, "ReadString") && HasCatch(gear) &&
               bGear.Any(i => i.OpCode.Code == Code.Ldc_I4 && (int)i.Operand == 32768), "Kern: GearGuid liest Base64, Format, Text wie PoVs GearEnvelope.Decode, mit catch und Laengengrenze 32768");
            Ok(!bUid.Concat(bGear).Any(i => { var r = i.Operand as MethodReference; return r != null && (r.Name == "set_Item" || r.Name == "Add"); }), "Kern: UidOf und GearGuid schreiben nichts");
            MethodDefinition msUid = M(p, "MsUidOf"), init = M(p, "InitMsCompat"), run = M(p, "MsRunFor");
            List<Instruction> bMsUid = Body(msUid), bInit = Body(init), bRun = Body(run);
            Ok(msUid != null && Str(bMsUid, "pt.uid") && Field(bMsUid, "mMsGearOf") && Field(bMsUid, "fMsGearGuid") && Calls(bMsUid, "Invoke") && HasCatch(msUid),
               "Plugin: MsUidOf liest pt.uid, sonst PoVs Huelle ueber GearEnvelope.Of und Guid, mit catch");
            Ok(!bMsUid.Any(i => { var r = i.Operand as MethodReference; return r != null && (r.Name == "set_Item" || r.Name == "Add"); }), "Plugin: MsUidOf schreibt nichts (legt kein pt.uid an)");
            bool anyUidOfName = Types(ge).SelectMany(t => t.Methods).Where(x => x.HasBody).SelectMany(x => x.Body.Instructions).Any(i => i.OpCode.Code == Code.Ldstr && (string)i.Operand == "UidOf");
            Ok(!anyUidOfName, "Plugin: sucht PoVs schreibendes ItemGrants.UidOf nirgends per Namen");
            Ok(Str(bInit, "PassiveTree.Loot.GearEnvelope") && Str(bInit, "Of") && Str(bInit, "Guid") && Str(bInit, "PassiveTree.Gems.ItemGrants") && Str(bInit, "Synced"),
               "Plugin: InitMsCompat bindet GearEnvelope.Of, GearEnvelope.Guid und ItemGrants.Synced");
            Ok(Calls(bRun, "MsUidOf") && Field(bRun, "Uid"), "Plugin: MsRunFor fuellt MsItem.Uid ueber MsUidOf");

            // (2) W2
            var runCall = bRun.Select(i => i.Operand as MethodReference).FirstOrDefault(r => r != null && r.Name == "Run" && r.DeclaringType.Name == "MsMigrate");
            Ok(runCall != null && runCall.Parameters.Count == 4 && Ftn(bRun, "MsKnownGem") && Ftn(bRun, "MsRoleOfGem"), "Plugin: MsRunFor ruft MsMigrate.Run mit Rollen- und Katalog-Abfrage (4 Argumente)");
            List<Instruction> bKnown = Body(M(p, "MsKnownGem"));
            Ok(Field(bKnown, "msPov74") && Calls(bKnown, "MsRoleOfGem"), "Plugin: MsKnownGem = PoV 7.4.0 und der Katalog kennt den Gem");
            Ok(ConstInt(place, "OtherInRow") == 5 && ConstInt(place, "NoNewGem") == 6 && ConstInt(place, "NotTopRow") == 7 && ConstInt(place, "Handed") == 1 && ConstInt(place, "TriggerRow") == 2,
               "Kern: Zustaende OtherInRow 5, NoNewGem 6, NotTopRow 7 (Handed 1 und TriggerRow 2 unveraendert)");
            Ok(new[] { "KeysCleared", "BlockedRows", "Orphans", "Notes" }.All(n => res.Fields.Any(f => f.Name == n)), "Kern: Ergebnis traegt KeysCleared, BlockedRows, Orphans und Notes");
            Ok(Field(bPlan, "KeysCleared") && Field(bPlan, "BlockedRows") && Field(bPlan, "Orphans") && Field(bPlan, "TopRow") && StrPart(bPlan, "geleert"),
               "Kern: Plan sperrt nicht weitergegebene Plaetze (Merker leeren), zaehlt getrennt und prueft die oberste Reihe");
            Ok(Body(M(res, "get_Changed")).Any(i => { var f = i.Operand as FieldReference; return f != null && f.Name == "KeysCleared"; }), "Kern: ein geleerter Merker zaehlt als Aenderung (Changed)");
            MethodDefinition tick = M(p, "MsCompatTick");
            List<Instruction> bTick = Body(tick);
            Ok(Calls(bTick, "GetPlayerID") && Field(bTick, "msPlacesFor") && Calls(bRun, "GetPlayerID") && Field(bRun, "msPlacesFor"), "Plugin: Nachschau gilt je Charakter (GetPlayerID, H2)");
            Ok(Calls(bTick, "MsSyncedNow") && Field(bTick, "msSyncedAt") && Field(bRun, "msSyncedAt") && Field(Body(M(p, "MsSyncedNow")), "fMsSynced"), "Plugin: Nachschau wartet auf PoVs Abgleich (ItemGrants.Synced, H3)");
            Ok(Calls(bTick, "set_Item") && Str(bTick, "") && StrPart(bTick, "Merker geleert") && HasCatch(tick), "Plugin: Nachschau leert einen Merker, den PoV nicht einloesen kann (W2), mit catch");
            Ok(bRun.Any(i => i.OpCode.Code == Code.Ldstr && ((string)i.Operand).IndexOf("MS-Umstellung ", StringComparison.Ordinal) == 0) && Field(bRun, "Notes"), "Plugin: MsRunFor schreibt je Notiz des Kerns eine Zeile (geleerte Merker, Zellen ohne Waffe)");

            // (3) H1
            IList<Instruction> ri = run.Body.Instructions;
            int warn = -1, look = -1, retAfter = -1;
            for (int i = 0; i < ri.Count; i++)
            {
                if (warn < 0 && ri[i].OpCode.Code == Code.Ldstr && ((string)ri[i].Operand).IndexOf("unbekanntes Schema", StringComparison.Ordinal) >= 0) warn = i;
                if (warn >= 0 && retAfter < 0 && i > warn && ri[i].OpCode.Code == Code.Ret) retAfter = i;
                var f = ri[i].Operand as FieldReference;
                if (look < 0 && ri[i].OpCode.Code == Code.Stsfld && f != null && f.Name == "msLookAt") look = i;
            }
            Ok(warn >= 0 && retAfter > warn && look > retAfter && Field(bRun, "msSchemaWarnedFor"), "Plugin: unbekanntes Schema gibt nur die Warnzeile (einmal je Charakter) und kehrt vor der Nachschau zurueck (H1)");

            // (4) Klemmen
            MethodDefinition cut = M(p, "CostCutClamp"), safe = M(p, "CostMoreSafe"), post = M(p, "ValueClampPostfix"), rv = M(p, "RankValue");
            Ok(cut != null && safe != null && post != null && rv != null && M(po, "ValueClampPostfix") == null, "Klemmen: CostCutClamp, CostMoreSafe, ValueClampPostfix, RankValue vorhanden (in der Vergleichs-DLL nicht)");
            FieldDefinition cmax = p.Fields.FirstOrDefault(f => f.Name == "CostCutMax");
            Ok(cmax != null && cmax.HasConstant && Math.Abs((float)cmax.Constant - 0.975f) < 1e-6f, "Klemme Kostensenkung: Grenze 0,975 (Wert von Level 30)");
            Ok(post != null && post.Parameters.Count == 2 && post.Parameters[0].Name == "__1" && post.Parameters[0].ParameterType.FullName == "System.String" &&
               post.Parameters[1].Name == "__result" && post.Parameters[1].ParameterType.IsByReference && Str(Body(post), "cheaper") && Calls(Body(post), "CostCutClamp"),
               "Klemme Kostensenkung: Postfix (string __1, ref float __result) klemmt nur den Schluessel 'cheaper'");
            List<Instruction> bAwake = Body(M(p, "Awake"));
            Ok(Str(bAwake, "ValueClampPostfix") && Field(bAwake, "mCatValue") && Field(bAwake, "costCutClampOn"),
               "Klemme Kostensenkung: Awake haengt den Postfix an GemCatalog.Value und merkt es (costCutClampOn)");
            int safeUsers = p.Methods.Count(x => x.HasBody && x != safe && x.Body.Instructions.Any(i => { var r = i.Operand as MethodReference; return r != null && r.Name == "CostMoreSafe"; }));
            Ok(Calls(Body(M(p, "ReservePostfix")), "CostMoreSafe") && safeUsers >= 2, "Klemme Kosten-Faktor: ReservePostfix und die Gem-Karte lesen CostMore ueber CostMoreSafe (" + safeUsers + " Stellen)");
            Ok(Calls(Body(M(p, "RankPrefix")), "RankValue"), "RankPrefix rechnet ueber RankValue (dieselbe Formel wie der Test der Klemme)");

            // (5) Pflichtziele
            MethodDefinition must = M(p, "MustCheck"), find = M(p, "MustFind");
            List<Instruction> bMust = Body(must);
            Ok(must != null && find != null && HasCatch(find) && Calls(bAwake, "MustCheck") && Calls(bAwake, "LogError") && Field(bAwake, "mustMissing"),
               "Pflichtziele: Awake ruft MustCheck und schreibt bei einem fehlenden Ziel eine Fehlerzeile (LogError)");
            Ok(StrPart(bMust, "PFLICHTZIEL FEHLT: ") && StrPart(bMust, "Pflichtziele gebunden: AltAttacks.Add") && Field(bMust, "mustDeal") && Field(bMust, "mustPeriodic") && Field(bMust, "mustAltAdd") &&
               Field(bMust, "mustMissing") && Str(bMust, "DealScaled"), "Pflichtziele: MustCheck prueft AltAttacks.Add, DealScaled/10 und DealPeriodic/7 und nennt, was fehlt");
            var allIns = Types(ge).SelectMany(t => t.Methods).Where(x => x.HasBody).SelectMany(x => x.Body.Instructions.Select(i => new KeyValuePair<MethodDefinition, Instruction>(x, i))).ToList();
            Func<string, int> setters = n => allIns.Count(kv => { var f = kv.Value.Operand as FieldReference; return kv.Value.OpCode.Code == Code.Stsfld && f != null && f.Name == n; });
            Ok(setters("mustDeal") == 1 && setters("mustPeriodic") == 1 && setters("mustAltAdd") == 1, "Pflichtziele: jeder der drei Merker wird an genau einer Stelle gesetzt (nach dem Patch bzw. nach AltAttacks.Add)");
            var innerCallers = allIns.Where(kv => { var r = kv.Value.Operand as MethodReference; return r != null && (r.Name == "DealInnerOf" || r.Name == "DealPeriodicInnerOf") && r.DeclaringType.Name == "PoVGemLevelsPlugin"; })
                                     .Select(kv => kv.Key.Name).Distinct().ToList();
            Ok(innerCallers.Count >= 2 && innerCallers.All(n => n.StartsWith("<", StringComparison.Ordinal)) && CallCount(Body(M(p, "InitPack")), "MustFind") >= 1,
               "H9: DealInnerOf und DealPeriodicInnerOf laufen nur noch in Lambdas unter MustFind (Aufrufer: " + string.Join(", ", innerCallers.ToArray()) + ")");

            // (6) sonst wie 2.4.1
            List<string> monoNew = MonoTypes(ge), monoOld = MonoTypes(old);
            Ok(monoNew.SequenceEqual(monoOld), "MonoBehaviour-Typen unveraendert (" + monoNew.Count + " wie in der Vergleichs-DLL)");
            int bundleNew = ge.Resources.Count(r => r.Name.EndsWith("senf_hole_look", StringComparison.Ordinal)), bundleOld = old.Resources.Count(r => r.Name.EndsWith("senf_hole_look", StringComparison.Ordinal));
            Ok(ge.Resources.Count - bundleNew == old.Resources.Count - bundleOld, "Ressourcen (Icons) unveraendert: " + (ge.Resources.Count - bundleNew) + " wie in der Vergleichs-DLL");
            Console.WriteLine("  Hinweis: Shader-Buendel von Black Hole " + (bundleNew == 1 ? "eingebettet" : "nicht eingebettet (Variante B)"));
            Ok(Calls(Body(M(p, "BlackHole")), "HoleFxSend") && M(p, "InitHoleFx") != null, "Black Hole sendet weiter das neue Bild (Einbau 2.4.1 unveraendert)");
            var refs = ge.AssemblyReferences.Select(r => r.Name).OrderBy(x => x, StringComparer.Ordinal).ToList();
            var refsOld = old.AssemblyReferences.Select(r => r.Name).OrderBy(x => x, StringComparer.Ordinal).ToList();
            Ok(refs.SequenceEqual(refsOld), "Referenzen wie in der Vergleichs-DLL (" + refs.Count + ")");
        }
        catch (Exception e) { Console.WriteLine("  FEHLER " + e); return 2; }
        Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle)" : bad + " von " + cases + " Faellen FALSCH");
        return bad == 0 ? 0 : 1;
    }
}

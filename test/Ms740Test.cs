// PoV Gem Extensions 2.4.0: Offline-Test "Stab-Zauber entfallen, PoV 7.4.0 neu angebunden". Liest die DLLs mit Mono.Cecil und
// laedt Plugin und PoV nur fuer die reinen Bindungs-Helfer (kein statischer Konstruktor von PoV laeuft, nichts vom Spiel startet).
// (1) Plugin: kein Stab-Code mehr (InitMs, MsGems, MsJoins, MsTick, StaffSpells.byStaff, ItemGrants.Register, senf-granted-Gems
//     ausserhalb der Umstellung, Stab-Icons); MsCompat und MsMigrate sind drin.
// (2) Aufruf der Umstellung: Player.Load-Postfix und GemPlayer.Load-Prefix fangen jede Ausnahme (W1), der Postfix laeuft nur
//     fuer Player.m_localPlayer (W4), HarmonyBefore nennt die Id von Gem Rows, die Nachschau (W3) steht in Update.
// (3) Der Kern: erst planen, dann schreiben (kein Schreiben in das Profil-Woerterbuch aus Plan heraus); nur Schema v1 (W2).
// (4) PoV: Patch-Ziele je Fassung genau eines je Familie (DealScaled bzw. Deal; innerste DealPeriodic-Form), AltAttacks.Add in
//     beiden Formen, Blasts.Grow, GemPlayer.Load(Player), ImportedWeaponSkills.Id (IDs der 16 Waffen wie in der Umstellung).
// Aufruf: Ms740Test.exe <PoVGemLevels.dll> <PoV-DLL> [<weitere PoV-DLL>...] <PoVGemRows.dll> <Suchordner...>
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;

public static class Ms740Test
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    const string Plugin = "Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin";
    static int bad, cases;

    static void Ok(bool ok, string what) { cases++; if (!ok) bad++; System.Console.WriteLine((ok ? "  ok   " : "  FALSCH ") + what); }

    static int Main(string[] args)
    {
        var povs = new List<string>();
        string rows = null;
        for (int i = 1; i < args.Length; i++)
        {
            if (args[i].EndsWith("PathOfValheiman.dll", StringComparison.OrdinalIgnoreCase)) povs.Add(args[i]);
            else if (args[i].EndsWith("PoVGemRows.dll", StringComparison.OrdinalIgnoreCase)) rows = args[i];
            else dirs.Add(args[i]);
        }
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        try { return Body(args[0], povs, rows); }
        catch (Exception e) { System.Console.WriteLine("  FEHLER " + e); return 2; }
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

    static string Txt(Instruction i) { return i.OpCode + " " + (i.Operand is Instruction ? "" : "" + i.Operand); }
    static bool Has(MethodDefinition m, string s) { return m != null && m.HasBody && m.Body.Instructions.Any(i => Txt(i).Contains(s)); }
    static IEnumerable<MethodDefinition> AllMethods(TypeDefinition t)
    {
        foreach (var m in t.Methods) yield return m;
        foreach (var n in t.NestedTypes) foreach (var m in AllMethods(n)) yield return m;
    }

    // Liegt der Aufruf von "call" in einem try, zu dem ein catch(System.Exception) gehoert?
    static bool Guarded(MethodDefinition m, string call)
    {
        if (m == null || !m.HasBody) return false;
        var ins = m.Body.Instructions.FirstOrDefault(i => Txt(i).Contains(call));
        if (ins == null) return false;
        foreach (var h in m.Body.ExceptionHandlers)
            if (h.HandlerType == ExceptionHandlerType.Catch && h.CatchType != null && h.CatchType.FullName == "System.Exception" &&
                h.TryStart.Offset <= ins.Offset && ins.Offset < h.TryEnd.Offset) return true;
        return false;
    }

    static string PovTag(ModuleDefinition m, string path)
    {
        var pl = m.GetType("PassiveTree.Plugin");
        var v = pl != null ? pl.Fields.FirstOrDefault(f => f.Name == "VERSION" && f.HasConstant) : null;
        return v != null ? (string)v.Constant : Path.GetFileName(Path.GetDirectoryName(path));
    }

    static int Body(string dll, List<string> povs, string rowsDll)
    {
        var mod = ModuleDefinition.ReadModule(dll);
        var pt = mod.GetType(Plugin);
        var mig = mod.GetType("Senfdeckel.PoVGemLevels.MsMigrate");
        Func<string, MethodDefinition> M = n => pt.Methods.FirstOrDefault(x => x.Name == n);
        string ver = (string)pt.Fields.First(f => f.Name == "PluginVersion").Constant;
        System.Console.WriteLine("Plugin " + ver + ", " + dll);
        Ok(new System.Version(ver) >= new System.Version(2, 4, 0), "Version ab 2.4.0");

        // ---------------------------------------------------------------- (1) kein Stab-Code mehr
        System.Console.WriteLine("(1) Stab-Zauber entfallen");
        var gone = new[] { "InitMs", "MsTick", "MsMakePrefix", "MsHandNodeTranspiler", "MsSetupPostfix", "MsTriggerPostfix", "MsDamagePrefix", "MsTakenPrefix", "MsGemById" };
        Ok(gone.All(n => M(n) == null) && !pt.Fields.Any(f => f.Name == "MsGems" || f.Name == "MsJoins" || f.Name == "msBySpell") && !pt.NestedTypes.Any(t => t.Name == "MsGem" || t.Name == "MsJotunn"),
           "InitMs, MsTick, die Tabellen MsGems/MsJoins und die Patches der Stab-Zauber gibt es nicht mehr");
        var all = AllMethods(pt).ToList();
        var oldStrings = all.Where(m => m.HasBody).SelectMany(m => m.Body.Instructions.Where(i => i.OpCode.Code == Code.Ldstr && System.Text.RegularExpressions.Regex.IsMatch((string)i.Operand, "senf-granted-[a-z]"))
                                                                       .Select(i => m.Name + ": " + i.Operand)).ToList();
        Ok(oldStrings.Count == 0, "kein senf-granted-Gem mehr im Plugin-Code (nur noch in der Umstellung)" + (oldStrings.Count > 0 ? ": " + string.Join(" | ", oldStrings.Take(4).ToArray()) : ""));
        // 2.4.2: InitMsCompat nennt ItemGrants, aber nur, um den Zaehler Synced zu LESEN (Nachschau, H3); eingetragen wird weiter nichts
        var grantUsers = all.Where(m => Has(m, "ldstr PassiveTree.Gems.ItemGrants")).ToList();
        Ok(!all.Any(m => Has(m, "ldstr byStaff") || Has(m, "ldstr byProvider")) &&
           grantUsers.All(m => m.Name == "InitMsCompat" && Has(m, "ldstr Synced") && !Has(m, "ldstr Register") && !Has(m, "ldstr Unregister") && !Has(m, "ldstr UidOf")),
           "GE traegt nichts mehr in StaffSpells.byStaff/byProvider und ItemGrants ein (PoV ueberspringt die 16 Waffen nicht); ItemGrants nur lesend (Synced)");
        var res = mod.Resources.Select(r => r.Name).ToList();
        Ok(res.Count >= 153 && !res.Any(n => n.Contains("senf-granted")), "Icons im Paket: " + res.Count + ", keines der Stab-Gems");
        Ok(mig != null && mig.IsPublic && mod.GetType("Senfdeckel.PoVGemLevels.MsItem") != null && mod.GetType("Senfdeckel.PoVGemLevels.MsMigrateResult") != null,
           "Kern der Umstellung in der DLL (MsMigrate, MsItem, MsMigrateResult)");
        var initAll = new[] { M("InitMsCompat") }.Concat(pt.NestedTypes.SelectMany(t => t.Methods).Where(x => x.Name.Contains("InitMsCompat"))).ToList();
        Ok(M("InitMsCompat") != null && M("MsGrowPrefix") != null && Has(M("InitMsCompat"), "ldstr PassiveTree.Blasts") && initAll.Any(m => Has(m, "ldstr MsGrowPrefix")),
           "Vertraeglichkeits-Patch auf Blasts.Grow bleibt (MsGrowPrefix)");
        Ok(Has(M("Awake"), Plugin + "::InitMsCompat") && Has(M("Update"), Plugin + "::MsCompatTick"), "Awake ruft InitMsCompat, Update ruft MsCompatTick");
        Ok(Has(M("InitMsCompat"), "ldstr PassiveTree.Gems.ImportedWeaponSkills") && Has(M("InitMsCompat"), "LogWarning"),
           "laute Warnung statt Abmelden, wenn PoV den Waffen keine Gems gibt (aeltere PoV-Fassung)");

        // ---------------------------------------------------------------- (2) Aufruf der Umstellung
        System.Console.WriteLine("(2) Aufruf der Umstellung");
        var post = M("MsPlayerLoadPostfix"); var pre = M("MsGemLoadPrefix"); var run = M("MsRunFor"); var tick = M("MsCompatTick"); var failedM = M("MsFailed");
        Ok(post != null && pre != null && run != null && Has(run, "MsMigrate::Run("), "MsPlayerLoadPostfix, MsGemLoadPrefix, MsRunFor -> MsMigrate.Run");
        Ok(Guarded(post, Plugin + "::MsRunFor") && Guarded(pre, Plugin + "::MsRunFor") && Has(post, Plugin + "::MsFailed") && Has(pre, Plugin + "::MsFailed"),
           "W1: beide Aufrufe liegen in try/catch(Exception) und melden ueber MsFailed");
        Ok(failedM != null && Has(failedM, "LogError") && failedM.Body.ExceptionHandlers.Count > 0, "W1: MsFailed schreibt eine Fehlerzeile und wirft selbst nie");
        Ok(post.ReturnType.FullName == "System.Void" && pre.ReturnType.FullName == "System.Void", "beide Patches geben void zurueck (PoVs GemPlayer.Load laeuft immer weiter)");
        Ok(Has(post, "Player::m_localPlayer") && Has(post, "ReferenceEquals") && post.Body.Instructions.TakeWhile(i => !Txt(i).Contains(Plugin + "::MsRunFor")).Any(i => Txt(i).Contains("Player::m_localPlayer")),
           "W4: der Postfix an Player.Load prueft Player.m_localPlayer, bevor er die Umstellung ruft (Vorschau-Charaktere bleiben unberuehrt)");
        Ok(Has(run, "Player::m_localPlayer") && Has(run, "GetInstanceID"), "W4: Zeile und Meldung nur fuer den lokalen Spieler, Zeile mit Nullen einmal je Charakter");
        var init = M("InitMsCompat");
        Ok(initAll.Any(m => Has(m, "ldstr MsPlayerLoadPostfix")) && initAll.Any(m => Has(m, "ldstr MsGemLoadPrefix")) && initAll.Any(m => Has(m, "HarmonyMethod::before")) &&
           initAll.Any(m => Has(m, "HarmonyMethod::priority")),
           "InitMsCompat patcht beide Stellen mit Prioritaet und HarmonyBefore");
        string rowsId = (string)pt.Fields.First(f => f.Name == "GemRowsHarmonyId").Constant;
        if (rowsDll != null)
        {
            var rm = ModuleDefinition.ReadModule(rowsDll);
            var rp = rm.Types.FirstOrDefault(t => t.Name == "PoVGemRowsPlugin");
            string guid = rp != null ? (string)rp.Fields.First(f => f.Name == "PluginGuid").Constant : null;
            Ok(guid == rowsId, "HarmonyBefore nennt die Harmony-Id von Gem Rows (" + rowsId + " = " + guid + ")");
            var rpatch = rm.Types.FirstOrDefault(t => t.Name == "Migration");
            Ok(rpatch != null && rpatch.Methods.Any(x => x.Name == "LoadPrefix" && x.Parameters.Count == 1 && x.Parameters[0].ParameterType.Name == "Player"),
               "Gem Rows haengt mit LoadPrefix(Player) an derselben Methode GemPlayer.Load");
        }
        Ok(Has(init, "IsDedicatedServer"), "auf dem dedizierten Server wird die Umstellung nicht eingebaut");
        Ok(tick != null && tick.Body.ExceptionHandlers.Any(h => h.HandlerType == ExceptionHandlerType.Catch) && Has(tick, "ldstr MS-Umstellung Nachschau") && Has(tick, "Player::Message") || Has(tick, "Character::Message"),
           "W3: Nachschau in MsCompatTick schreibt das Ergebnis je Platz und meldet es dem Spieler, mit catch");
        Ok(Has(M("MsRoleOfGem"), "mCatFind") && Has(M("MsRoleOfGem"), "fDefRole"), "B1: die Rolle der Sockel-Gems kommt aus PoVs Katalog (GemCatalog.Find, GemDef.Role)");

        // ---------------------------------------------------------------- (3) der Kern
        System.Console.WriteLine("(3) Kern: erst planen, dann schreiben");
        var plan = mig.Methods.First(x => x.Name == "Plan"); var runM = mig.Methods.First(x => x.Name == "Run"); var clean = mig.Methods.First(x => x.Name == "CleanBoard");
        // Plan bekommt das Profil als Parameter 0 und darf es nur lesen: kein set_Item/Remove/Add auf ein Woerterbuch, das von ldarg.0 kommt
        bool planWrites = false;
        var pi = plan.Body.Instructions.ToList();
        for (int i = 1; i < pi.Count; i++)
        {
            string t = Txt(pi[i]);
            if (!(t.Contains("Dictionary`2<System.String,System.String>::set_Item") || t.Contains("Dictionary`2<System.String,System.String>::Remove") || t.Contains("Dictionary`2<System.String,System.String>::Add"))) continue;
            // der Empfaenger wurde drei bzw. zwei Anweisungen vorher geladen
            for (int j = Math.Max(0, i - 4); j < i; j++) if (pi[j].OpCode.Code == Code.Ldarg_0) planWrites = true;
        }
        Ok(!planWrites, "Plan schreibt nicht in das Profil-Woerterbuch (Parameter 0), nur in den Plan");
        Ok(!plan.Body.ExceptionHandlers.Any(h => h.HandlerType == ExceptionHandlerType.Catch) && !runM.Body.ExceptionHandlers.Any(h => h.HandlerType == ExceptionHandlerType.Catch),
           "der Kern faengt nichts: eine Ausnahme aus der Planung erreicht den Aufrufer, bevor etwas geschrieben ist");
        var ri = runM.Body.Instructions.ToList();
        int planAt = ri.FindIndex(i => Txt(i).Contains("MsMigrate::Plan(")), firstWrite = ri.FindIndex(i => Txt(i).Contains("::set_Item") || Txt(i).Contains("::Remove("));
        Ok(planAt >= 0 && firstWrite > planAt, "Run: der erste Schreibzugriff kommt nach dem Aufruf von Plan");
        Ok(Has(clean, "ldstr v1") || Has(clean, "MsMigrate::Schema") || clean.Body.Instructions.Any(i => i.OpCode.Code == Code.Ldstr && (string)i.Operand == "v1"),
           "W2: CleanBoard arbeitet nur bei Schema v1");
        Ok((string)mig.Fields.First(f => f.Name == "OldPrefix").Constant == "senf-granted-" && (string)mig.Fields.First(f => f.Name == "SafeKey").Constant == "senfdeckel.gemlevels.ms740",
           "Praefix senf-granted- (fuer immer vergeben) und Sicherungs-Schluessel senfdeckel.gemlevels.ms740");

        // ---------------------------------------------------------------- (4) PoV je Fassung
        // GemHits wird nur mit Cecil gelesen (siehe unten); AltAddOf und PadArgs laufen aus der DLL gegen einen Nachbau von AltAttacks.Add.
        System.Console.WriteLine("(4) Bindungs-Helfer im Plugin");
        Func<MethodDefinition, string, bool> HasField = (md, name) => md != null && md.HasBody && md.Body.Instructions.Any(i => i.Operand is FieldReference && ((FieldReference)i.Operand).Name == name);
        var dio = M("DealInnerOf"); var dpi = M("DealPeriodicInnerOf"); var aao = M("AltAddOf");
        Ok(dio != null && Has(dio, "ldstr DealScaled") && dio.Body.Instructions.Any(i => i.OpCode.Code == Code.Ldstr && (string)i.Operand == "Deal") && Has(dio, Plugin + "::HasParams"),
           "DealInnerOf: DealScaled, wenn es die Parameter des Prefix traegt, sonst Deal");
        Ok(dpi != null && Has(dpi, "ldstr DealPeriodic") && Has(dpi, "GetDeclaredMethods"), "DealPeriodicInnerOf: Form mit den meisten Parametern");
        Ok(aao != null && aao.Body.Instructions.Any(i => i.OpCode.Code == Code.Ldstr && (string)i.Operand == "Add") && Has(aao, "get_IsOptional"), "AltAddOf: Add(Provider) oder Add(Provider, optional...)");
        var dealPatchers = all.Where(x => Has(x, "ldstr DealPrefix")).ToList();
        Ok(dealPatchers.Count == 1 && HasField(dealPatchers[0], "mDealPatch") && !HasField(dealPatchers[0], "mDeal"),
           "genau eine Stelle patcht DealPrefix, und zwar an mDealPatch (nie zusaetzlich an der Huelle mDeal)");
        // 2.4.2 (H9): DealInnerOf laeuft in einem Lambda unter MustFind (eine Ausnahme beim Aufzaehlen bricht die Anmeldung nicht ab)
        var packInit = all.Where(x => Has(x, Plugin + "::DealInnerOf(")).ToList();
        var packFn = M("InitPack");
        bool viaMust = packInit.Count == 1 && packInit[0].Name.StartsWith("<InitPack>", StringComparison.Ordinal) && packFn != null && Has(packFn, Plugin + "::MustFind(");
        bool innerDirect = packInit.Count == 1 && packInit[0].Name == "InitPack";
        Ok((viaMust || innerDirect) && packFn != null && HasField(packFn, "mDealPeriodicPatch") && Has(packFn, Plugin + "::HasParams"),
           "InitPack waehlt beide Patch-Ziele ueber DealInnerOf und mDealPeriodicPatch" + (viaMust ? " (DealInnerOf unter MustFind)" : ""));
        var otherPatchers = all.Where(x => Has(x, "ldstr DealOtherPrefix")).ToList();
        Ok(otherPatchers.Count == 2 && otherPatchers.All(x => !HasField(x, "mDealPeriodic")),
           "DealOtherPrefix haengt an DealPeriodic (gewaehltes Ziel) und DealCopy, nie direkt an der Aufruf-Form mDealPeriodic (" + otherPatchers.Count + " Stellen)");
        var rune = all.Where(x => Has(x, "ldstr GemHits.DealPeriodic (Runestone)")).ToList();
        Ok(rune.Count == 1 && HasField(rune[0], "mDealPeriodicPatch"), "Runestone patcht DealPeriodic an der innersten Form (mDealPeriodicPatch)");
        Ok(all.Count(x => HasField(x, "mDealPeriodic") && Has(x, "MethodBase::Invoke(")) >= 2 && !all.Any(x => HasField(x, "mDealPeriodicPatch") && Has(x, "MethodBase::Invoke(") && !Has(x, "Harmony")),
           "eigene Aufrufe von DealPeriodic gehen weiter ueber die Aufruf-Form (mDealPeriodic, PadArgs), nie ueber das Patch-Ziel");
        Ok(all.Any(x => Has(x, Plugin + "::AltAddOf(")) && all.Any(x => HasField(x, "mAdd") && Has(x, Plugin + "::PadArgs(")), "Mjoelnir, Ironfist und Stufe C melden ihre Provider ueber AltAddOf und PadArgs an");
        Ok(Has(M("InitMsCompat"), "dealTargets"), "die Startzeile nennt die gewaehlten Patch-Ziele (Pruefpunkt fuer den Sammellauf)");

        Assembly pl = Assembly.LoadFrom(dll);
        Type p = pl.GetType(Plugin, true);
        foreach (string pov in povs)
        {
            var m = ModuleDefinition.ReadModule(pov);
            string tag = PovTag(m, pov);
            bool v74 = new System.Version(tag) >= new System.Version(7, 4, 0);
            System.Console.WriteLine("(4) PoV " + tag);
            Type tAlt = v74 ? typeof(FakeAlt74) : typeof(FakeAlt73), tProv = typeof(FakeProv);
            var hitsC = m.GetType("PassiveTree.Gems.GemHits");
            var altC = m.GetType("PassiveTree.AltAttacks");
            string why;
            Ok(SameShape(tAlt, altC, new[] { "Add" }, out why), tag + ": PoVs AltAttacks.Add hat genau die Signatur des Nachbaus" + (why != null ? " - ABWEICHUNG: " + why : ""));
            // GemHits: dieselben Regeln wie DealInnerOf, DealPeriodicInnerOf und DealPeriodicOf, auf PoVs Methoden (Cecil) angewandt.
            // Die Helfer selbst laufen offline nicht (Valheims Character/Player laden unter .NET Framework nicht per Reflexion);
            // im Spiel nennt die Startzeile "MS-Vertraeglichkeit: ... Effekt-Supports an GemHits.<Ziel>/<n>, DealPeriodic/<n>" das Ergebnis.
            Func<MethodDefinition, string[], bool> NP = (md, names) => md != null && names.All(n => md.Parameters.Any(q => q.Name == n));
            Func<MethodDefinition, string, bool> head = (x, fourth) => x.Parameters.Count >= 4 && x.Parameters[0].ParameterType.FullName == "Character" &&
                x.Parameters[1].ParameterType.FullName == "Player" && x.Parameters[2].ParameterType.FullName == "HitData/DamageTypes" && x.Parameters[3].ParameterType.FullName == fourth;
            var inner = hitsC.Methods.FirstOrDefault(x => x.Name == "DealScaled" && x.Parameters.Count >= 7 && head(x, "UnityEngine.Vector3") && NP(x, new[] { "c", "d", "origin", "e", "area" }))
                        ?? hitsC.Methods.FirstOrDefault(x => x.Name == "Deal");
            var perAll = hitsC.Methods.Where(x => x.Name == "DealPeriodic" && head(x, "HitData/HitType")).ToList();
            var perInner = perAll.OrderByDescending(x => x.Parameters.Count).FirstOrDefault();
            var perCall = perAll.FirstOrDefault(x => x.Parameters.Count == 4) ??
                          perAll.FirstOrDefault(x => x.Parameters.Count >= 5 && x.Parameters.Skip(4).All(q => q.IsOptional || !q.ParameterType.IsValueType));
            var add = (MethodInfo)p.GetMethod("AltAddOf", S).Invoke(null, new object[] { tAlt, tProv });
            Ok(inner != null && inner.Name == (v74 ? "DealScaled" : "Deal") && NP(inner, new[] { "c", "d", "origin", "e", "area" }),
               tag + ": Patch-Ziel der Effekt-Supports ist GemHits." + (inner != null ? inner.Name + "/" + inner.Parameters.Count : "?") + " mit den Parametern des Prefix (c, d, origin, e, area)");
            Ok(perCall != null && perCall.Parameters.Count == 5 && perInner != null && perInner.Parameters.Count == (v74 ? 7 : 5) && NP(perInner, new[] { "c", "d", "e" }),
               tag + ": DealPeriodic - Aufruf-Form 5 Parameter, Patch-Ziel " + (perInner != null ? perInner.Parameters.Count.ToString() : "?") + " Parameter (innerste Form) mit c, d, e");
            // genau ein Patch-Ziel je Familie: die Huelle ruft das Ziel, das Ziel ruft die Huelle nicht
            var dealC = hitsC.Methods.First(x => x.Name == "Deal" && x.Parameters.Count == 7);
            var scaledC = hitsC.Methods.FirstOrDefault(x => x.Name == "DealScaled");
            var per5 = hitsC.Methods.First(x => x.Name == "DealPeriodic" && x.Parameters.Count == 5);
            var per7 = hitsC.Methods.FirstOrDefault(x => x.Name == "DealPeriodic" && x.Parameters.Count == 7);
            Ok(v74 ? scaledC != null && Has(dealC, "GemHits::DealScaled(") && !Has(scaledC, "GemHits::Deal(") && per7 != null && Has(per5, "GemHits::DealPeriodic(") && !Has(per7, "GemHits::DealPeriodic(")
                   : scaledC == null && per7 == null,
               tag + ": " + (v74 ? "Deal ruft DealScaled, DealPeriodic(5) ruft DealPeriodic(7), nie umgekehrt: ein Patch an der innersten Form wirkt genau einmal" : "keine innere Form, Patch-Ziel ist die einzige Fassung"));
            if (v74)
            {
                var direct = m.Types.SelectMany(AllMethods).Where(x => x.HasBody && x != dealC && Has(x, "GemHits::DealScaled(")).Select(x => x.DeclaringType.Name + "." + x.Name).Distinct().OrderBy(x => x).ToList();
                var direct7 = m.Types.SelectMany(AllMethods).Where(x => x.HasBody && x != per5 && x.Body.Instructions.Any(i => (i.OpCode.Code == Code.Call) && i.Operand is MethodReference &&
                                  ((MethodReference)i.Operand).Name == "DealPeriodic" && ((MethodReference)i.Operand).Parameters.Count == 7)).Select(x => x.DeclaringType.Name + "." + x.Name).Distinct().OrderBy(x => x).ToList();
                Ok(direct.Count > 0 && direct7.Count > 0, tag + ": PoV ruft die inneren Formen auch direkt (DealScaled: " + string.Join(", ", direct.ToArray()) + "; DealPeriodic/7: " + string.Join(", ", direct7.ToArray()) + ") - ein Patch nur an der Huelle saehe sie nicht");
            }
            Ok(add != null && add.GetParameters().Length == (v74 ? 2 : 1) && add.GetParameters()[0].ParameterType == tProv,
               tag + ": AltAttacks.Add gefunden mit " + (add != null ? add.GetParameters().Length.ToString() : "?") + " Parameter(n)");
            object[] padded = (object[])p.GetMethod("PadArgs", S).Invoke(null, new object[] { add, new object[] { null } });
            Ok(padded.Length == add.GetParameters().Length && (!v74 || (padded[1] is bool && (bool)padded[1])), tag + ": PadArgs fuellt den Aufruf" + (v74 ? " mit refresh = true" : ""));
            var blasts = m.GetType("PassiveTree.Blasts");
            Ok(blasts != null && blasts.Methods.Any(x => x.Name == "Grow" && x.IsStatic && x.Parameters.Count == 2 && x.Parameters[0].ParameterType.Name == "Aoe" && x.Parameters[1].ParameterType.FullName == "System.Single"),
               tag + ": Blasts.Grow(Aoe, float)");
            var gp = m.GetType("PassiveTree.Gems.GemPlayer");
            var gload = gp != null ? gp.Methods.FirstOrDefault(x => x.Name == "Load" && x.IsStatic && x.Parameters.Count == 1 && x.Parameters[0].ParameterType.Name == "Player") : null;
            var ensure = gp != null ? gp.Methods.FirstOrDefault(x => x.Name == "Ensure") : null;
            Ok(gload != null && Has(gload, "ldstr pt.gb") && Has(gload, "BoardState::Parse") && ensure != null && Has(ensure, "GemPlayer::Load(") && Has(ensure, "Player::m_localPlayer"),
               tag + ": GemPlayer.Load(Player) liest pt.gb und ruft BoardState.Parse; gerufen aus Ensure fuer Player.m_localPlayer");
            var callers = m.Types.SelectMany(AllMethods).Where(x => x.HasBody && Has(x, "GemPlayer::Load(")).Select(x => x.DeclaringType.Name + "." + x.Name).Distinct().ToList();
            Ok(callers.Count == 1 && callers[0] == "GemPlayer.Ensure", tag + ": einziger Aufrufer von GemPlayer.Load ist " + string.Join(", ", callers.ToArray()));
            var bs = m.GetType("PassiveTree.Gems.BoardState");
            var parse = bs != null ? bs.Methods.FirstOrDefault(x => x.Name == "Parse") : null;
            Ok(parse != null && Has(parse, "ldstr v") && parse.Body.Instructions.Any(i => i.OpCode.Code == Code.Ldc_I4_6) && Has(parse, "GemInstance::Parse"),
               tag + ": BoardState.Parse verlangt 6 Teile und den Kopf v<Schema> (Format der Umstellung)");
            var ig = m.GetType("PassiveTree.Gems.ItemGrants");
            var sync = ig != null ? ig.Methods.FirstOrDefault(x => x.Name == "Sync") : null;
            Ok(sync != null && Has(sync, "ldstr pt.gcell:") && Has(sync, "BoardState::IsOpen") && Has(sync, "GemBoard::IsHome"),
               tag + ": ItemGrants.Sync legt neu verliehene Gems an den Platz aus pt.gcell:<Gem>, wenn die Zelle offen ist (Weg der Platz-Weitergabe)");
            var iws = m.GetType("PassiveTree.Gems.ImportedWeaponSkills");
            if (v74)
            {
                var idM = iws != null ? iws.Methods.FirstOrDefault(x => x.Name == "Id") : null;
                Ok(idM != null && Has(idM, "ldstr addon-weapon-") && Has(idM, "ldstr -attack") && Has(idM, "ldstr -alternate") && Has(idM, "SHA256") && idM.Body.Instructions.Any(i => i.OpCode.Code == Code.Ldc_I4_S && Convert.ToInt32(i.Operand) == 12),
                   tag + ": ImportedWeaponSkills.Id = addon-weapon-<12 Byte SHA256>-attack/-alternate (wie MsMigrate.NewId)");
            }
            else Ok(iws == null, tag + ": ohne ImportedWeaponSkills (GE 2.4.0 warnt dort laut; freigegeben ist nur PoV 7.4.0)");
        }
        System.Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle)" : "FEHLER: " + bad + " von " + cases);
        return bad == 0 ? 0 : 1;
    }

    // Namen der Parametertypen vergleichen (Nachbau-Typen stehen fuer PoVs Typen)
    static string TypeKey(string n)
    {
        if (n == "FakeNode") return "Node";
        if (n == "FakeTag") return "HitTag";
        if (n == "FakeProv") return "Provider";
        return n;
    }

    // Hat PoVs Typ fuer jeden der Namen genau die Methoden des Nachbaus (Zahl der Ueberladungen, Parameternamen, -typen, optional)?
    static bool SameShape(Type fake, TypeDefinition real, string[] names, out string why)
    {
        why = null;
        if (real == null) { why = "Typ fehlt"; return false; }
        foreach (string n in names)
        {
            var fm = fake.GetMethods(S).Where(x => x.Name == n).ToList();
            var rm = real.Methods.Where(x => x.Name == n).ToList();
            if (fm.Count != rm.Count) { why = n + ": " + rm.Count + " Ueberladung(en) bei PoV, " + fm.Count + " im Nachbau"; return false; }
            foreach (MethodInfo f in fm)
            {
                ParameterInfo[] fp = f.GetParameters();
                bool hit = false;
                foreach (MethodDefinition r in rm)
                {
                    if (r.Parameters.Count != fp.Length || r.IsStatic != f.IsStatic) continue;
                    bool same = true;
                    for (int i = 0; i < fp.Length && same; i++)
                        same = r.Parameters[i].Name == fp[i].Name && r.Parameters[i].ParameterType.Name == TypeKey(fp[i].ParameterType.Name) && r.Parameters[i].IsOptional == fp[i].IsOptional;
                    if (same) { hit = true; break; }
                }
                if (!hit) { why = n + "/" + fp.Length + " passt zu keiner Ueberladung von PoV"; return false; }
            }
        }
        return true;
    }
}

// Nachbau von AltAttacks.Add (PoV 7.4.0 bzw. bis 7.3.0) fuer AltAddOf und PadArgs; SameShape belegt die Gleichheit mit PoV
public sealed class FakeProv { }

public static class FakeAlt74
{
    static void Add(FakeProv p, bool refresh = true) { }
}

public static class FakeAlt73
{
    static void Add(FakeProv p) { }
}

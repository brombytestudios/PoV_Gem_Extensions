// Offline-Pruefung Schleiffenster gegen die SeneaL PoV Bridge (Auftrag Hauptchat 06.12.2026: Bau T nimmt Bridge 4.8.2, nur Client).
// (1) Je Bridge-Stand: unsere Haken (GemCutDialog.Filled static Action, Opened(bool) als Override von Window.Opened, Window.Want bool),
//     Filled nur im Typ-Initialisierer gesetzt und in FillPostfix bei jedem Aufruf frisch gelesen (Umleiten wirkt), Want = true nur in
//     der Filled-Lambda (ohne Filled kein Bridge-Fenster), Opened(true) setzt nur Want = false.
// (2) Tastensperre der Bridge: WindowGroup.TypingPostfix (Postfix auf SeneaL UIs TypingPatches.Any) zaehlt nur Fenster mit Want, nicht
//     Broken, mit CanType und Typing; GemCutDialog.Typing = eigene SearchBox hat den Fokus. SeneaL UIs TypingPatches.Any liest weder
//     TextInput noch PoVs GemCutWindow.Typing -> unser Suchfeld loest die SeneaL-Sperre nicht aus, ihr Suchfeld nicht unsere.
// (3) Plugin: Bindung per Name, Logzeile "SeneaL-Bridge-Liste umgeleitet", Opened-Prefix setzt Want = false, Tasten-Postfixe nur bei
//     gemeldeter Taste und eigenem Fokus (mit SeneaLs Prefix zusammen hoechstens doppelt false, nie wieder true).
// Bauen: csc /target:exe /platform:x64 /r:<Mono.Cecil.dll> BridgeCutTest.cs
// Aufruf: BridgeCutTest.exe <Plugin-DLL> <SeneaL-UI.dll> <SeneaLUI.PovSkills.dll ...>
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Ci = Mono.Cecil.Cil;

public static class BridgeCutTest
{
    const string Plugin = "Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin";
    static int bad, cases;

    static void Ok(bool ok, string what)
    {
        cases++;
        if (!ok) bad++;
        Console.WriteLine((ok ? "  ok   " : "  FALSCH ") + what);
    }

    static string Txt(Ci.Instruction i) { return i.OpCode + " " + (i.Operand ?? ""); }
    static bool Has(MethodDefinition m, string s) { return m != null && m.HasBody && m.Body.Instructions.Any(i => Txt(i).Contains(s)); }
    static IEnumerable<MethodDefinition> All(ModuleDefinition m) { return m.GetTypes().SelectMany(t => t.Methods).Where(x => x.HasBody); }

    static readonly List<string> dirs = new List<string>();

    static int Main(string[] args)
    {
        if (args.Length < 3) { Console.WriteLine("Aufruf: BridgeCutTest <Plugin> <SeneaL-UI.dll> <Bridge...> <Suchordner...>"); return 2; }
        var bridges = new List<string>();
        foreach (string a in args.Skip(2)) if (a.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) bridges.Add(a); else dirs.Add(a);
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
        {
            string n = new System.Reflection.AssemblyName(e.Name).Name + ".dll";
            foreach (string d in dirs) { string f = Path.Combine(d, n); if (File.Exists(f)) return System.Reflection.Assembly.LoadFrom(f); }
            return null;
        };
        return Run(args[0], args[1], bridges);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Run(string plugin, string ui, List<string> bridges)
    {
        try
        {
            foreach (string b in bridges) Bridge(b);
            SeneaLUi(ui);
            PluginSide(plugin);
        }
        catch (Exception e) { Console.WriteLine("  FEHLER " + e); return 2; }
        Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle)" : "FEHLER: " + bad + " von " + cases);
        return bad == 0 ? 0 : 1;
    }

    static void Bridge(string path)
    {
        var m = ModuleDefinition.ReadModule(path);
        string tag = "Bridge " + m.Assembly.Name.Version + " (" + Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(path))) + ")";
        var dlg = m.GetType("SeneaLUI.PovSkills.GemCutDialog");
        var win = m.GetType("SeneaLUI.PovSkills.Window");
        Ok(dlg != null && win != null, tag + ": GemCutDialog und Window vorhanden");
        if (dlg == null || win == null) return;

        // (1) Haken
        var filled = dlg.Fields.FirstOrDefault(f => f.Name == "Filled");
        Ok(filled != null && filled.IsStatic && filled.FieldType.FullName == "System.Action", tag + ": GemCutDialog.Filled ist static Action");
        var opened = dlg.Methods.FirstOrDefault(x => x.Name == "Opened" && x.Parameters.Count == 1 && x.Parameters[0].ParameterType.FullName == "System.Boolean");
        var baseOpened = win.Methods.FirstOrDefault(x => x.Name == "Opened" && x.Parameters.Count == 1);
        Ok(opened != null && !opened.IsStatic && opened.IsVirtual && baseOpened != null && baseOpened.IsVirtual,
           tag + ": GemCutDialog.Opened(bool) ueberschreibt Window.Opened (unser Prefix sitzt am Override)");
        var want = win.Fields.FirstOrDefault(f => f.Name == "Want");
        Ok(want != null && !want.IsStatic && want.FieldType.FullName == "System.Boolean", tag + ": Window.Want ist bool (Instanz)");

        var setsFilled = All(m).Where(x => x.Body.Instructions.Any(i => i.OpCode == Ci.OpCodes.Stsfld && Txt(i).Contains("GemCutDialog::Filled"))).ToList();
        Ok(setsFilled.Count == 1 && setsFilled[0].Name == ".cctor" && setsFilled[0].DeclaringType == dlg,
           tag + ": Filled wird nur im Typ-Initialisierer gesetzt (" + string.Join(",", setsFilled.Select(x => x.DeclaringType.Name + "." + x.Name)) + ") - unser Umleiten bleibt");
        var fill = dlg.Methods.FirstOrDefault(x => x.Name == "FillPostfix");
        Ok(fill != null && fill.Body.Instructions.Any(i => i.OpCode == Ci.OpCodes.Ldsfld && Txt(i).Contains("GemCutDialog::Filled")),
           tag + ": FillPostfix liest Filled bei jedem Aufruf frisch (ldsfld)");

        // Want = true nur in der Lambda, die der Typ-Initialisierer in Filled speichert
        var trueSites = new List<MethodDefinition>();
        foreach (var md in All(m))
        {
            var ins = md.Body.Instructions.ToList();
            for (int i = 1; i < ins.Count; i++)
                if (ins[i].OpCode == Ci.OpCodes.Stfld && Txt(ins[i]).Contains("Window::Want") && ins[i - 1].OpCode == Ci.OpCodes.Ldc_I4_1) trueSites.Add(md);
        }
        string filledLambda = null;
        var cctor = dlg.Methods.FirstOrDefault(x => x.Name == ".cctor");
        if (cctor != null)
        {
            var ins = cctor.Body.Instructions.ToList();
            int k = ins.FindIndex(i => i.OpCode == Ci.OpCodes.Stsfld && Txt(i).Contains("GemCutDialog::Filled"));
            for (int j = k - 1; j >= 0 && j >= k - 8; j--)
                if (ins[j].OpCode == Ci.OpCodes.Ldftn) { filledLambda = ((MethodReference)ins[j].Operand).Name; break; }
        }
        Ok(trueSites.Count == 1 && filledLambda != null && trueSites[0].Name == filledLambda,
           tag + ": Want = true nur in der Filled-Lambda (" + string.Join(",", trueSites.Select(x => x.Name)) + " / " + filledLambda + ") - ohne Filled kein Bridge-Fenster");
        bool openedTrueOff = opened != null && opened.Body.Instructions.Any(i => i.OpCode == Ci.OpCodes.Stfld && Txt(i).Contains("Window::Want")) &&
                             !trueSites.Contains(opened);
        Ok(openedTrueOff, tag + ": Opened setzt Want nur auf false (unser Prefix tut dasselbe und ueberspringt das Ausblenden von PoVs root)");

        // (2) Tastensperre der Bridge
        var group = m.GetType("SeneaLUI.PovSkills.WindowGroup");
        var tp = group != null ? group.Methods.FirstOrDefault(x => x.Name == "TypingPostfix") : null;
        var add = group != null ? group.Methods.FirstOrDefault(x => x.Name == "Add") : null;
        Ok(add != null && Has(add, "TypingPatches") && Has(add, "ldstr TypingPostfix"), tag + ": Bridge haengt TypingPostfix an SeneaL UIs TypingPatches.Any");
        bool wantFirst = false;
        if (tp != null)
        {
            var ins = tp.Body.Instructions.ToList();
            int w = ins.FindIndex(i => i.OpCode == Ci.OpCodes.Ldfld && Txt(i).Contains("Window::Want"));
            // 4.8.x: Window.get_Typing direkt; 4.7.0: ueber die Lambda WindowGroup.AskTyping (fragt _asked.Typing)
            int t = ins.FindIndex(i => Txt(i).Contains("Window::get_Typing") || Txt(i).Contains("WindowGroup::AskTyping"));
            wantFirst = w >= 0 && t > w && ins[w + 1].OpCode.Code.ToString().StartsWith("Brfalse");
        }
        Ok(wantFirst, tag + ": TypingPostfix zaehlt ein Fenster nur mit Want (vor Typing geprueft) - bei uns bleibt Want false");
        var typing = dlg.Methods.FirstOrDefault(x => x.Name == "get_Typing");
        Ok(typing != null && Has(typing, "_search") && Has(typing, "get_Focused"), tag + ": GemCutDialog.Typing = eigene SearchBox hat den Fokus");
        var canType = dlg.Methods.FirstOrDefault(x => x.Name == "get_CanType");
        if (canType != null) Ok(Has(tp, "get_CanType"), tag + ": neues CanType (GemCutDialog: " + (canType.Body.Instructions.Count <= 2 && canType.Body.Instructions[0].OpCode == Ci.OpCodes.Ldc_I4_1 ? "immer true" : "berechnet") + ") wird in TypingPostfix vor Typing gelesen");
        else Console.WriteLine("  (" + tag + ": ohne CanType, Tippen ueber " + (group.Fields.Any(f => f.Name == "_typing") ? "WindowGroup._typing/AskTyping" : "?") + ")");
        bool readsPov = All(m).Any(x => x.DeclaringType.Name.Contains("GemCut") && Has(x, "GemCutWindow::get_Typing"));
        Ok(!readsPov, tag + ": Bridge liest PoVs GemCutWindow.Typing nicht (unser Typing-Postfix wirkt nicht in die Bridge)");
    }

    static void SeneaLUi(string path)
    {
        var m = ModuleDefinition.ReadModule(path);
        var tpT = m.GetTypes().FirstOrDefault(t => t.Name == "TypingPatches");
        var any = tpT != null ? tpT.Methods.FirstOrDefault(x => x.Name == "get_Any") : null;
        Ok(any != null, "SeneaL UI " + m.Assembly.Name.Version + ": TypingPatches.Any vorhanden");
        Ok(any != null && !Has(any, "TextInput") && !Has(any, "GemCutWindow") && !Has(any, "PassiveTree"),
           "SeneaL UI: TypingPatches.Any liest nur SeneaLs eigene Ansichten (nicht TextInput, nicht PoV) - unser Suchfeld loest SeneaLs Sperre nicht aus");
        var pass = tpT != null ? tpT.Methods.FirstOrDefault(x => x.Name == "Pass") : null;
        Ok(pass != null && pass.ReturnType.FullName == "System.Boolean" && pass.Parameters.Count == 1 && pass.Parameters[0].ParameterType.IsByReference,
           "SeneaL UI: Sperre als Prefix (Pass(ref bool) -> false, Ergebnis false) - unsere Postfixe aendern nur ein gemeldetes true");
    }

    static void PluginSide(string path)
    {
        var m = ModuleDefinition.ReadModule(path);
        var pt = m.GetType(Plugin);
        Func<string, MethodDefinition> M = n => pt.Methods.FirstOrDefault(x => x.Name == n);
        var hook = M("CwHookBridge");
        Ok(new[] { "SeneaLUI.PovSkills.GemCutDialog", "Filled", "Opened", "SeneaLUI.PovSkills.Window", "Want" }.All(s => Has(hook, "ldstr " + s)),
           "Plugin: Bridge-Bindung per Name (GemCutDialog.Filled/Opened, Window.Want)");
        Ok(hook.Body.Instructions.Any(i => i.OpCode == Ci.OpCodes.Ldstr && ((string)i.Operand).Contains("SeneaL-Bridge-Liste umgeleitet")),
           "Plugin: Logzeile 'Schleiffenster: SeneaL-Bridge-Liste umgeleitet' (erscheint beim ersten Oeffnen eines Uncut Gem, nicht beim Start)");
        Ok(Has(M("CwFillPrefix"), "CwHookBridge"), "Plugin: Haken wird beim ersten GemCutWindow.Fill gesetzt (vor der Bridge, Prioritaet First)");
        var op = M("CwBridgeOpenedPrefix");
        Ok(Has(op, "CwTakesOver") && Has(op, "fCwBridgeWant") && op.ReturnType.FullName == "System.Boolean", "Plugin: Opened-Prefix setzt Want = false und ueberspringt, solange unser Fenster uebernimmt");
        Ok(Has(M("CwBridgeFilled"), "CwTakesOver") && Has(M("CwBridgeFilled"), "cwBridgeFilled"), "Plugin: umgeleitetes Filled ruft die Bridge nur, wenn unser Fenster aus ist");
        bool onlyTrue = new[] { "CwKeyButton", "CwKeyCode", "CwKeyFalse" }.All(n => { var x = M(n); return x != null && Has(x, "CwTyping") && x.Body.Instructions.Any(i => i.OpCode == Ci.OpCodes.Brfalse || i.OpCode == Ci.OpCodes.Brfalse_S); });
        Ok(onlyTrue, "Plugin: Tasten-Postfixe greifen nur bei gemeldeter Taste und Fokus in unserem Suchfeld (CwTyping)");
        var typing = pt.Methods.FirstOrDefault(x => x.Name == "get_CwTyping");
        Ok(typing != null && Has(typing, "cwActive") && Has(typing, "get_isFocused") && !Has(typing, "SeneaL"), "Plugin: CwTyping haengt nur an unserem Feld, nicht an der Bridge");
    }
}

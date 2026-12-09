// Offline-Pruefung 2.4.1: Einbau des neuen Aussehens von Black Hole (Tools\BlackHoleVorbau, Docs\BlackHole-Vorbau.md Abschnitt 5).
// Mono.Cecil liest nur IL und Metadaten; nichts wird geladen oder ausgefuehrt.
// (1) BlackHole, HoleTick, CloseHole rufen kein Wave mehr; BlackHole sendet mit HoleState.Radius und der Restdauer,
// (2) vorzeitiges Ende ("ersetzt", "Tod") sendet Schliessen, das regulaere Ende ("Ende") nicht,
// (3) Spielwerte unveraendert: Tabellenzeile des Gems wie in der Vergleichs-DLL (2.4.0), Schaden weiter ueber mDeal und PullFrom,
// (4) Anbindung: RPC Senf_HoleFx an alle, Empfang mit Schalter und catch, Config lokal (nicht synchron), Vorwaermen nicht auf dem Server,
// (5) Modul Senfdeckel.BlackHoleLook ist in der DLL, kein neuer MonoBehaviour-Typ, zwei neue Referenzen, kein UnityEditor,
// (6) Shader-Buendel: eingebettet oder nicht (Hinweis; mit "--buendel" als drittem Argument Pflicht).
// Bauen: csc /target:exe /r:Mono.Cecil.dll Hole241Test.cs      Aufruf: Hole241Test.exe <GE-DLL> <Vergleichs-DLL 2.4.0> [--buendel] <Suchordner mit Mono.Cecil.dll ...>
using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

static class Hole241Test
{
    static int bad, cases;
    static void Ok(bool c, string what) { cases++; if (!c) bad++; Console.WriteLine((c ? "  ok   " : "  FALSCH ") + what); }

    static IEnumerable<TypeDefinition> Types(ModuleDefinition m)
    {
        var todo = new Stack<TypeDefinition>(m.Types);
        while (todo.Count > 0) { TypeDefinition t = todo.Pop(); yield return t; foreach (TypeDefinition n in t.NestedTypes) todo.Push(n); }
    }

    static MethodDefinition M(TypeDefinition t, string name) { return t.Methods.FirstOrDefault(x => x.Name == name); }

    // alle Anweisungen einer Methode samt ihrer Lambdas und Zustandsmaschinen (verschachtelte Typen, die die Methode anlegt oder ruft)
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
    static bool CallsOn(List<Instruction> b, string type, string name) { return b.Any(i => { var r = i.Operand as MethodReference; return r != null && r.Name == name && r.DeclaringType.Name == type; }); }
    static bool Field(List<Instruction> b, string type, string name) { return b.Any(i => { var f = i.Operand as FieldReference; return f != null && f.Name == name && (type == null || f.DeclaringType.Name == type); }); }
    static bool Str(List<Instruction> b, string s) { return b.Any(i => i.OpCode.Code == Code.Ldstr && (string)i.Operand == s); }
    static bool R4(List<Instruction> b, float v) { return b.Any(i => i.OpCode.Code == Code.Ldc_R4 && Math.Abs((float)i.Operand - v) < 0.0001f); }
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

    // Konstanten der Tabellenzeile des Gems: alles zwischen dem Namen "Black Hole" und dem naechsten newobj im Typ-Initialisierer
    static List<string> SpecRow(TypeDefinition plugin)
    {
        var row = new List<string>();
        MethodDefinition cctor = M(plugin, ".cctor");
        if (cctor == null) return row;
        IList<Instruction> ins = cctor.Body.Instructions;
        int at = -1;
        for (int i = 0; i < ins.Count; i++) if (ins[i].OpCode.Code == Code.Ldstr && (string)ins[i].Operand == "Black Hole") { at = i; break; }
        if (at < 0) return row;
        for (int i = at; i < ins.Count && ins[i].OpCode.Code != Code.Newobj; i++)
            if (ins[i].Operand is string || ins[i].Operand is float || ins[i].Operand is int || ins[i].Operand is long || ins[i].Operand is sbyte || ins[i].OpCode.Name.StartsWith("ldc.", StringComparison.Ordinal))
                row.Add(ins[i].OpCode.Name + " " + ins[i].Operand);
        return row;
    }

    // Mono.Cecil liegt nicht neben der Test-Exe: aus den Suchordnern der Kommandozeile laden (wie die anderen Cecil-Tests)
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
            bool needBundle = a.Contains("--buendel");
            TypeDefinition p = Types(ge).First(t => t.FullName == "Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin");
            TypeDefinition po = Types(old).First(t => t.FullName == "Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin");
            FieldDefinition pv = p.Fields.FirstOrDefault(f => f.Name == "PluginVersion");
            string ver = pv != null ? (string)pv.Constant : "?";
            Ok(new Version(ver) >= new Version(2, 4, 1), "Fassung " + ver + " (ab 2.4.1)");

            // (1) und (2)
            MethodDefinition mHole = M(p, "BlackHole"), mTick = M(p, "HoleTick"), mClose = M(p, "CloseHole"), mSend = M(p, "HoleFxSend");
            Ok(mHole != null && mTick != null && mClose != null && mSend != null, "BlackHole, HoleTick, CloseHole, HoleFxSend vorhanden");
            List<Instruction> bHole = Body(mHole), bTick = Body(mTick), bClose = Body(mClose), bSend = Body(mSend);
            Ok(!Calls(bHole, "Wave") && !Calls(bTick, "Wave") && !Calls(bClose, "Wave"), "BlackHole, HoleTick, CloseHole: kein Wave mehr");
            Ok(Calls(M(po, "BlackHole") != null ? Body(M(po, "BlackHole")) : new List<Instruction>(), "Wave"), "Gegenprobe: in der Vergleichs-DLL rief BlackHole noch Wave");
            Ok(Calls(bHole, "HoleFxSend") && Field(bHole, "HoleState", "Radius") && Field(bHole, "HoleState", "Until") && CallsOn(bHole, "Time", "get_time"),
               "BlackHole sendet mit HoleState.Radius und der Restdauer (Until - Time.time)");
            Ok(Str(bTick, "Tod") && Str(bTick, "Ende") && bTick.Count(i => { var r = i.Operand as MethodReference; return r != null && r.Name == "CloseHole"; }) == 2,
               "HoleTick: Tod des Wirkenden und Zeitablauf sind getrennt (CloseHole(\"Tod\") und CloseHole(\"Ende\"))");
            Ok(Str(bClose, "Ende") && Calls(bClose, "op_Inequality") && Calls(bClose, "HoleFxSend") && bClose.Count(i => i.OpCode.Code == Code.Ldc_R4 && (float)i.Operand == 0f) >= 2,
               "CloseHole sendet Schliessen (Sekunden 0) nur, wenn der Grund nicht \"Ende\" ist");
            Ok(Calls(bClose, "GemDiag"), "CloseHole schreibt die Diagnosezeile wie bisher");

            // (3)
            List<string> rowNew = SpecRow(p), rowOld = SpecRow(po);
            Ok(rowNew.Count >= 8 && rowNew.SequenceEqual(rowOld), "Tabellenzeile von Black Hole (Tags, Werte, Texte): " + rowNew.Count + " Konstanten, gleich wie in der Vergleichs-DLL");
            Ok(Str(bHole, "share") && Str(bHole, "duration") && Str(bHole, "radius") && Str(bHole, "push") && R4(bHole, 0.5f) && R4(bHole, 10f),
               "BlackHole liest share, duration, radius, push und klammert die Dauer auf 0,5 bis 10 s wie bisher");
            Ok(Field(bTick, null, "mDeal") && Calls(bTick, "PullFrom") && Field(bTick, null, "mEnemiesNear") && R4(bTick, 0.5f),
               "HoleTick: Puls alle 0,5 s, Schaden ueber mDeal, Sog ueber PullFrom, Ziele ueber mEnemiesNear wie bisher");
            int oldDeal = M(po, "HoleTick") != null ? Body(M(po, "HoleTick")).Count(i => { var r = i.Operand as MethodReference; return r != null && r.Name == "Invoke"; }) : -1;
            Ok(bTick.Count(i => { var r = i.Operand as MethodReference; return r != null && r.Name == "Invoke"; }) == oldDeal, "HoleTick: gleich viele Reflexions-Aufrufe wie in der Vergleichs-DLL (" + oldDeal + ")");

            // (4)
            // ZRoutedRpc.Everybody ist eine Konstante (0L): im IL steht ldc.i4.0 + conv.i8 als erstes Argument, kein Feldzugriff
            bool everybody = Field(bSend, "ZRoutedRpc", "Everybody") || bSend.Any(i => i.OpCode.Code == Code.Conv_I8 && i.Previous != null && i.Previous.OpCode.Code == Code.Ldc_I4_0) ||
                             bSend.Any(i => i.OpCode.Code == Code.Ldc_I8 && (long)i.Operand == 0L);
            Ok(Str(bSend, "Senf_HoleFx") && Calls(bSend, "InvokeRoutedRPC") && everybody && HasCatch(mSend), "HoleFxSend: RPC Senf_HoleFx an alle (Ziel 0 = Everybody), mit catch");
            MethodDefinition mEns = M(p, "EnsureHoleRpc"), mOn = M(p, "OnHoleFx"), mInit = M(p, "InitHoleFx"), mScene = M(p, "HoleScenePostfix"), mTick22 = M(p, "Gems22Tick");
            Ok(mEns != null && mOn != null && mInit != null && mScene != null, "EnsureHoleRpc, OnHoleFx, InitHoleFx, HoleScenePostfix vorhanden");
            List<Instruction> bEns = Body(mEns), bOn = Body(mOn), bInit = Body(mInit), bScene = Body(mScene);
            var reg = bEns.Select(i => i.Operand as GenericInstanceMethod).FirstOrDefault(g => g != null && g.Name == "Register");
            Ok(reg != null && reg.GenericArguments.Count == 3 && reg.GenericArguments[0].Name == "Vector3" && reg.GenericArguments[1].Name == "Single" && reg.GenericArguments[2].Name == "Single" &&
               Str(bEns, "Senf_HoleFx") && HasCatch(mEns), "EnsureHoleRpc meldet Senf_HoleFx mit (Vector3, float, float) an, mit catch");
            Ok(Calls(Body(mTick22), "EnsureHoleRpc") && Calls(bSend, "EnsureHoleRpc"), "EnsureHoleRpc laeuft aus Gems22Tick (jeder Client empfaengt) und vor dem Senden");
            Ok(CallsOn(bOn, "HoleLook", "Open") && CallsOn(bOn, "HoleLook", "Close") && Field(bOn, null, "holeFxOn") && HasCatch(mOn), "OnHoleFx: Schalter holeFxOn, HoleLook.Open / Close, mit catch");
            Ok(CallsOn(bInit, "HoleLookValheim", "Hook") && Field(bInit, "HoleLook", "LensWanted") && Field(bInit, "HoleLook", "LensApis") && HasCatch(mInit),
               "InitHoleFx: HoleLookValheim.Hook, LensWanted und LensApis aus der Config, mit catch");
            Ok(Str(bInit, "Black Hole: Lichtbeugung") && Str(bInit, "13 - Black Hole") && !Calls(bInit, "Synced"), "Config \"Black Hole: Lichtbeugung\" ist lokal (kein Synced)");
            Ok(CallsOn(bScene, "ZNet", "IsDedicated") && CallsOn(bScene, "HoleLook", "Prewarm") && HasCatch(mScene), "HoleScenePostfix: Vorwaermen, nicht auf dem dedizierten Server, mit catch");
            MethodDefinition awake = M(p, "Awake");
            Ok(awake != null && Calls(Body(awake), "InitHoleFx"), "Awake ruft InitHoleFx");

            // (5)
            TypeDefinition look = Types(ge).FirstOrDefault(t => t.FullName == "Senfdeckel.BlackHoleLook.HoleLook");
            Ok(look != null && new[] { "Open", "Close", "CloseAll", "Prewarm" }.All(n => M(look, n) != null), "Modul Senfdeckel.BlackHoleLook.HoleLook mit Open, Close, CloseAll, Prewarm ist in der DLL");
            List<string> monoNew = MonoTypes(ge), monoOld = MonoTypes(old);
            Ok(monoNew.SequenceEqual(monoOld), "MonoBehaviour-Typen unveraendert (" + monoNew.Count + " wie in der Vergleichs-DLL)" +
               (monoNew.SequenceEqual(monoOld) ? "" : " - neu: " + string.Join(", ", monoNew.Except(monoOld).ToArray()) + "; weg: " + string.Join(", ", monoOld.Except(monoNew).ToArray())));
            Ok(!Types(ge).Any(t => t.Namespace == "Senfdeckel.BlackHoleLook" && t.Methods.Any(x => x.Name == "Update" || x.Name == "LateUpdate" || x.Name == "FixedUpdate" || x.Name == "OnGUI")),
               "Sicht-Modul ohne Update-, LateUpdate-, FixedUpdate- oder OnGUI-Methode (kein Code je Bild)");
            var refs = ge.AssemblyReferences.Select(r => r.Name).ToList();
            var refsOld = old.AssemblyReferences.Select(r => r.Name).ToList();
            var added = refs.Except(refsOld).OrderBy(x => x, StringComparer.Ordinal).ToList();
            Ok(refs.Contains("UnityEngine.ParticleSystemModule") && !refs.Any(r => r.StartsWith("UnityEditor", StringComparison.Ordinal)),
               "Referenzen: UnityEngine.ParticleSystemModule dabei, kein UnityEditor; neu gegenueber der Vergleichs-DLL: " + (added.Count == 0 ? "keine" : string.Join(", ", added.ToArray())));

            // (6)
            var res = ge.Resources.Select(r => r.Name).Where(n => n.EndsWith("senf_hole_look", StringComparison.Ordinal)).ToList();
            if (needBundle) Ok(res.Count == 1, "Shader-Buendel eingebettet (" + (res.Count == 1 ? res[0] : res.Count + " Ressourcen") + ")");
            else Console.WriteLine("  Hinweis: Shader-Buendel " + (res.Count == 1 ? "eingebettet (" + res[0] + "): Variante C moeglich" : "nicht eingebettet: das Modul zeichnet Variante B"));
            Ok(ge.Resources.Count - res.Count == old.Resources.Count, "uebrige Ressourcen (Icons) unveraendert: " + (ge.Resources.Count - res.Count) + " wie in der Vergleichs-DLL");
        }
        catch (Exception e) { Console.WriteLine("  FEHLER " + e); return 2; }
        Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle)" : bad + " von " + cases + " Faellen FALSCH");
        return bad == 0 ? 0 : 1;
    }
}

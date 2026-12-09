// Offline-Pruefung GE 2.4.5 (Auftrag Manager 8, 09.12.2026; Entscheidung des Nutzers 14:24 "Jetzt blind reparieren"):
// Thunder Shaft unter PoV 7.5.x. Unter PoV 7.5.0 kam fuer den Thunder-Shaft-Pfeil kein Character.Damage mehr, waehrend
// G23CRt.flying gesetzt war; 2.4.5 loest den Blitz zusaetzlich im Projectile.OnHit-Postfix aus (Umgehung).
// (1) Regel ThunderBypassOk AUSGEFUEHRT: nur Thunder Shaft, nur Gegner, kein Wasser, hoechstens einmal je Schuss und Ziel,
//     nur im Zeitfenster; Hraesvelg, Gungnir, gewoehnliche Boegen (keine Id) nie.
// (2) Aufbau am IL: Postfix ruft die Umgehung vor jedem return; die Umgehung schlaegt den Pfeil selbst in G23CRt.shots nach
//     (nicht G23CRt.flying), prueft die Id, ruft ThunderBypassOk und ThunderLeap(..., true); der alte Weg ruft ThunderLeap(..., false);
//     ThunderLeap prueft ShotInfo.Leaped vor dem Blitz, traegt das Ziel ein und schreibt genau eine Diag-Zeile; nur Fire23CPrefix legt
//     ShotInfo an und setzt At; Startzeile "Thunder Shaft 2.4.5: ...".
// Aufruf: Thunder245Test.exe <Plugin-DLL> <Suchordner...>. Exit 0 = alles ok, 1 = FALSCH, 2 = Fehler.
// Gegenprobe: mit GE 2.4.4 muss der Test FALSCH melden (ThunderBypassOk fehlt).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;

public static class Thunder245Test
{
    const string Plugin = "Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin";
    const string ThunderId = "senf-tech-thunder-shaft", HraesId = "senf-tech-hraesvelg", GungnirId = "senf-tech-gungnir";
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly List<string> dirs = new List<string>();
    static int bad, cases;

    static int Main(string[] args)
    {
        if (args.Length < 1) { Console.WriteLine("Aufruf: Thunder245Test.exe <Plugin-DLL> <Suchordner...>"); return 2; }
        for (int i = 1; i < args.Length; i++) dirs.Add(args[i]);
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        try { Body(args[0]); }
        catch (Exception e) { Console.WriteLine("  FEHLER " + e.GetBaseException().Message); return 2; }
        Console.WriteLine(cases + " Faelle, " + bad + " FALSCH");
        return bad == 0 ? 0 : 1;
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

    static MethodDefinition M(TypeDefinition t, string name) { return t.Methods.FirstOrDefault(m => m.Name == name && m.HasBody); }

    static bool IsCall(Instruction i, string name)
    {
        if (i.OpCode != OpCodes.Call && i.OpCode != OpCodes.Callvirt) return false;
        var m = i.Operand as MethodReference;
        return m != null && m.Name == name;
    }

    static List<Instruction> Calls(MethodDefinition m, string name)
    {
        return m == null ? new List<Instruction>() : m.Body.Instructions.Where(i => IsCall(i, name)).ToList();
    }

    static bool HasStr(MethodDefinition m, string s)
    {
        return m != null && m.Body.Instructions.Any(i => i.OpCode == OpCodes.Ldstr && ((string)i.Operand).Contains(s));
    }

    // Wert des letzten bool-Arguments eines Aufrufs (ldc.i4.0/1 direkt davor)
    static int LastBoolArg(Instruction call)
    {
        Instruction p = call.Previous;
        if (p == null) return -1;
        if (p.OpCode == OpCodes.Ldc_I4_0) return 0;
        if (p.OpCode == OpCodes.Ldc_I4_1) return 1;
        return -1;
    }

    static void Body(string pluginPath)
    {
        ModuleDefinition ge = ModuleDefinition.ReadModule(pluginPath);
        TypeDefinition gp = ge.GetType(Plugin);
        FieldDefinition fv = gp.Fields.FirstOrDefault(f => f.Name == "PluginVersion");
        string ver = fv != null && fv.HasConstant ? (string)fv.Constant : "?";
        Console.WriteLine("Thunder245Test: GE " + ver + " (" + Path.GetFileName(pluginPath) + ")");

        // ---- (1) Regel ausfuehren
        Console.WriteLine("(1) Regel ThunderBypassOk (ausgefuehrt)");
        Type p = Assembly.LoadFrom(pluginPath).GetType(Plugin);
        MethodInfo ok = p != null ? p.GetMethod("ThunderBypassOk", S) : null;
        Ok(ok != null && ok.ReturnType == typeof(bool), "ThunderBypassOk(string id, bool enemy, bool water, bool alreadyLeaped, float age) vorhanden");
        FieldInfo fw = p != null ? p.GetField("ThunderBypassWindow", S) : null;
        float window = fw != null ? Convert.ToSingle(fw.GetValue(null)) : -1f;
        Ok(window > 0f && window <= 10f, "Zeitfenster ThunderBypassWindow " + window + " s (0 < Fenster <= 10 s)");
        if (ok != null)
        {
            Func<string, bool, bool, bool, float, bool> run = (id, enemy, water, leaped, age) =>
                (bool)ok.Invoke(null, new object[] { id, enemy, water, leaped, age });
            Ok(run(ThunderId, true, false, false, 0.3f), "Thunder Shaft, Gegner, trocken, erster Blitz dieses Schusses auf dieses Ziel, 0,3 s: loest aus");
            Ok(!run(HraesId, true, false, false, 0.3f), "Hraesvelg's Arrow (gleiche Lage): loest nie aus");
            Ok(!run(GungnirId, true, false, false, 0.3f), "Gungnir's Flight (gleiche Lage): loest nie aus");
            Ok(!run(null, true, false, false, 0.3f), "gewoehnlicher Bogenschuss (keine Technik-Id): loest nie aus");
            Ok(!run("senf-tech-thunder-shaft-x", true, false, false, 0.3f), "nur genau die Id senf-tech-thunder-shaft");
            Ok(!run(ThunderId, false, false, false, 0.3f), "kein Gegner (Boden, Spieler, Zahmer, Toter): loest nicht aus");
            Ok(!run(ThunderId, true, true, false, 0.3f), "Wasser: loest nicht aus");
            Ok(!run(ThunderId, true, false, true, 0.3f), "dieser Schuss hat dieses Ziel schon (alter Weg oder fruehere Umgehung): kein zweiter Blitz");
            Ok(window > 0f && run(ThunderId, true, false, false, window), "genau am Ende des Fensters (" + window + " s): loest noch aus");
            Ok(window > 0f && !run(ThunderId, true, false, false, window + 0.01f), "nach dem Fenster: loest nicht aus");
            Ok(!run(ThunderId, true, false, false, -0.01f), "negative Zeit (Uhr zurueckgesetzt): loest nicht aus");
        }

        // ---- (2) Aufbau am IL
        Console.WriteLine("(2) Aufbau am IL");
        TypeDefinition rt = All(gp.NestedTypes).FirstOrDefault(t => t.Name == "G23CRt");
        TypeDefinition si = All(gp.NestedTypes).FirstOrDefault(t => t.Name == "ShotInfo");
        Ok(rt != null && si != null, "G23CRt und ShotInfo vorhanden");
        Ok(si != null && si.Fields.Any(f => f.Name == "At" && f.FieldType.FullName == "System.Single")
           && si.Fields.Any(f => f.Name == "Leaped" && f.FieldType.FullName.StartsWith("System.Collections.Generic.HashSet`1<Character>")),
           "ShotInfo hat At (float) und Leaped (HashSet<Character>)");

        MethodDefinition post = M(gp, "Shot23CHitPostfix"), bypass = M(gp, "ThunderBypass"), leap = M(gp, "ThunderLeap"),
                         hit = M(gp, "Hit23CPrefix"), fire = M(gp, "Fire23CPrefix"), info = M(gp, "ThunderBypassInfo");
        Ok(post != null && bypass != null && leap != null && hit != null && fire != null && info != null,
           "Methoden Shot23CHitPostfix, ThunderBypass, ThunderLeap, Hit23CPrefix, Fire23CPrefix, ThunderBypassInfo vorhanden");
        if (post == null || bypass == null || leap == null || hit == null || fire == null) return;

        // Postfix: ThunderBypass vor dem ersten ret, mit (__instance, collider, water)
        var il = post.Body.Instructions;
        int iBy = il.IndexOf(Calls(post, "ThunderBypass").FirstOrDefault());
        int iRet = il.IndexOf(il.FirstOrDefault(i => i.OpCode == OpCodes.Ret));
        Ok(Calls(post, "ThunderBypass").Count == 1 && iBy >= 0 && iBy < iRet, "Shot23CHitPostfix ruft ThunderBypass genau einmal, vor jedem return (unabhaengig von flying und m_didHit)");
        var byParams = bypass.Parameters.Select(x => x.ParameterType.Name).ToArray();
        Ok(byParams.SequenceEqual(new[] { "Projectile", "Collider", "Boolean" }), "ThunderBypass(Projectile, Collider, bool water)");

        // Umgehung: Pfeil selbst in G23CRt.shots, Id-Vergleich, Regel, ThunderLeap(..., true); flying wird nicht gelesen
        bool readsShots = bypass.Body.Instructions.Any(i => i.OpCode == OpCodes.Ldsfld && ((FieldReference)i.Operand).Name == "shots")
                          && Calls(bypass, "TryGetValue").Count >= 1;
        bool readsFlying = bypass.Body.Instructions.Any(i => (i.OpCode == OpCodes.Ldsfld || i.OpCode == OpCodes.Stsfld) && ((FieldReference)i.Operand).Name == "flying");
        Ok(readsShots && !readsFlying, "ThunderBypass schlaegt den Pfeil in G23CRt.shots nach und liest G23CRt.flying nicht");
        Ok(HasStr(bypass, ThunderId), "ThunderBypass vergleicht mit der Id senf-tech-thunder-shaft");
        Ok(Calls(bypass, "ThunderBypassOk").Count == 1, "ThunderBypass fragt die Regel ThunderBypassOk");
        Ok(Calls(bypass, "IsEnemy").Count == 1 && Calls(bypass, "IsDead").Count >= 1, "ThunderBypass: nur lebende Gegner (BaseAI.IsEnemy, IsDead)");
        bool notPlayer = bypass.Body.Instructions.Any(i => i.OpCode == OpCodes.Isinst && ((TypeReference)i.Operand).Name == "Player");
        Ok(notPlayer, "ThunderBypass: nie auf Spieler (isinst Player)");
        var byLeap = Calls(bypass, "ThunderLeap");
        Ok(byLeap.Count == 1 && LastBoolArg(byLeap[0]) == 1, "ThunderBypass ruft ThunderLeap genau einmal mit bypass = true");
        Ok(Calls(bypass, "get_m_damage").Count == 0 && bypass.Body.Instructions.Any(i => i.OpCode == OpCodes.Ldfld && ((FieldReference)i.Operand).Name == "m_damage"
           && ((FieldReference)i.Operand).DeclaringType.Name == "Projectile"), "Umgehung rechnet mit dem Schaden des Geschosses (Projectile.m_damage)");

        // alter Weg
        var hitLeap = Calls(hit, "ThunderLeap");
        Ok(hitLeap.Count == 1 && LastBoolArg(hitLeap[0]) == 0, "Hit23CPrefix (alter Weg ueber Character.Damage) ruft ThunderLeap genau einmal mit bypass = false");

        // ThunderLeap: Leaped.Contains vor Add, Add vor GemDiag, genau eine Diag-Zeile, Marke (Umgehung)
        var lil = leap.Body.Instructions;
        int iContains = lil.IndexOf(Calls(leap, "Contains").FirstOrDefault());
        int iAdd = lil.IndexOf(Calls(leap, "Add").FirstOrDefault(i => ((MethodReference)i.Operand).DeclaringType.Name.StartsWith("HashSet")));
        int iDiag = lil.IndexOf(Calls(leap, "GemDiag").FirstOrDefault());
        Ok(iContains >= 0 && iAdd > iContains && iDiag > iAdd, "ThunderLeap: ShotInfo.Leaped.Contains vor Leaped.Add vor der Diag-Zeile (kein doppelter Blitz je Schuss und Ziel)");
        Ok(Calls(leap, "GemDiag").Count == 1, "ThunderLeap schreibt genau eine Diag-Zeile je Ausloesung");
        Ok(HasStr(leap, " (Umgehung)") && HasStr(leap, "Bogenschuss trifft "), "Diag-Zeile nennt den Weg: 'Bogenschuss trifft <Ziel>' bzw. '... (Umgehung)'");
        Ok(Calls(leap, "CombatTotal").Count == 0, "ThunderLeap bekommt den Schuss-Schaden als Zahl (beide Wege rechnen vorher)");

        // nur Fire23CPrefix legt ShotInfo an und setzt At
        var makers = All(ge.Types).SelectMany(t => t.Methods).Where(m => m.HasBody && m.Body.Instructions.Any(i => i.OpCode == OpCodes.Newobj
                        && ((MethodReference)i.Operand).DeclaringType.Name == "ShotInfo")).Select(m => m.Name).Distinct().ToList();
        Ok(makers.Count == 1 && makers[0] == "Fire23CPrefix", "nur Fire23CPrefix legt ShotInfo an (" + string.Join(", ", makers.ToArray()) + ")");
        Ok(fire.Body.Instructions.Any(i => i.OpCode == OpCodes.Stfld && ((FieldReference)i.Operand).Name == "At"), "Fire23CPrefix setzt ShotInfo.At (Abschusszeit)");

        // Startzeile und Fassung
        Ok(info != null && HasStr(info, "Thunder Shaft 2.4.5: Umgehung fuer PoV 7.5 an (Projectile.OnHit-Postfix)"), "Startzeile 'Thunder Shaft 2.4.5: Umgehung fuer PoV 7.5 an (Projectile.OnHit-Postfix)'");
        bool logged = All(ge.Types).SelectMany(t => t.Methods).Any(m => m.HasBody && m.Name != "ThunderBypassInfo" && Calls(m, "ThunderBypassInfo").Count > 0);
        Ok(logged, "ThunderBypassInfo wird beim Start geloggt");
        Ok(ver == "2.4.5", "PluginVersion 2.4.5 (" + ver + ")");
    }
}

// Offline-Pruefung 2.2.1 (Auftrag Hauptchat 06.12.2026: Bau T von PoV 7.1.2 auf 7.2.1, dieselbe DLL unter 7.0.2, 7.1.2, 7.2.1):
// (1) PoV je Stand: GemHits.DealPeriodic (4 Parameter bis 7.1.x, 5 ab 7.2.0) findet DealPeriodicOf; Projektil-Kosten-Muster in
//     ProjectileMods.VolleyResources.Postfix (je ein GetAttackStamina/GetAttackEitr) und die Aetherisch-Regel 7.2 (ExtrasFree);
//     SpellGems.Base: erster StaffSpells.Keep mit den Arten des Gems, ab 7.2 weitere Keep je geliehener Art; GemCast.Build mit
//     9 Parametern bleibt und GemHits.Deal baut darueber; GemBoard.Resolve genau eine Kapazitaets-Stelle; ab 7.2 skalieren
//     GemCast.Radius/Projectiles nur Gems mit Tag Area bzw. Projectile/Ethereal (SkillReach).
// (2) Plugin: KeepConverts (rein), KeepPrefix schaltet nach dem ersten Keep ab, Living Pyre bindet ueber DealPeriodicOf und
//     ruft ueber PadArgs auf, eigene Gems mit Radius(...) tragen Tag Area, mit ExtraProjectiles Tag Projectile/Ethereal, alle
//     eigenen Auren Tag Area (GemAuras.Radius laeuft ab 7.2 ueber SkillReach.Area).
// Bauen: csc /target:exe /platform:x64 /r:<Mono.Cecil.dll> Pov721Test.cs
// Aufruf: Pov721Test.exe <Plugin-DLL> <PoV-DLL...> <Suchordner...>
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using Ci = Mono.Cecil.Cil;

public static class Pov721Test
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    const string Plugin = "Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin";
    const long Area = 4, Projectile = 8, Ethereal = 67108864;
    static int bad, cases;
    static Type p;

    static int Main(string[] args)
    {
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        var povs = new List<string>();
        for (int i = 1; i < args.Length; i++)
            if (args[i].EndsWith("PathOfValheiman.dll", StringComparison.OrdinalIgnoreCase)) povs.Add(args[i]); else dirs.Add(args[i]);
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

    static object SF(string n) { var f = p.GetField(n, S); return f != null ? (f.IsLiteral ? f.GetRawConstantValue() : f.GetValue(null)) : null; }
    static object F(object o, string f)
    {
        var fi = o.GetType().GetField(f, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        return fi != null ? fi.GetValue(o) : null;
    }
    static object Call(string m, params object[] a) { return p.GetMethod(m, S).Invoke(null, a); }

    static string Txt(Ci.Instruction i) { return i.OpCode + " " + (i.Operand ?? ""); }
    static bool Has(MethodDefinition m, string s) { return m != null && m.HasBody && m.Body.Instructions.Any(i => Txt(i).Contains(s)); }
    static int Count(MethodDefinition m, string s) { return m == null || !m.HasBody ? 0 : m.Body.Instructions.Count(i => Txt(i).Contains(s)); }

    static string PovTag(ModuleDefinition m, string path)
    {
        var pl = m.GetType("PassiveTree.Plugin");
        var v = pl != null ? pl.Fields.FirstOrDefault(f => f.Name == "VERSION" && f.HasConstant) : null;
        return v != null ? (string)v.Constant : Path.GetFileName(Path.GetDirectoryName(path));
    }

    static bool AtLeast72(string tag) { Version v; return Version.TryParse(tag, out v) && v >= new Version(7, 2, 0); }
    static bool AtLeast74(string tag) { Version v; return Version.TryParse(tag, out v) && v >= new Version(7, 4, 0); }

    // Name der Methode, zu der ein Closure gehoert ("<BlackHole>b__12_0" -> "BlackHole")
    static string Owner(MethodDefinition m)
    {
        string n = m.Name;
        if (n.StartsWith("<")) { int e = n.IndexOf('>'); if (e > 1) return n.Substring(1, e - 1); }
        if (m.DeclaringType.Name.StartsWith("<>c")) return n;
        return n;
    }

    static IEnumerable<MethodDefinition> AllMethods(TypeDefinition t)
    {
        foreach (var m in t.Methods) yield return m;
        foreach (var n in t.NestedTypes) foreach (var m in AllMethods(n)) yield return m;
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string dll, List<string> povs)
    {
        Assembly pl = Assembly.LoadFrom(dll);
        p = pl.GetType(Plugin, true);
        string ver = (string)SF("PluginVersion");
        Console.WriteLine("Plugin " + ver + ", " + dll);
        Ok(new Version(ver) >= new Version(2, 2, 1), "Version ab 2.2.1");

        // ------------------------------------------------------------ 1) rein
        Func<bool, int, int, bool> KC = (a, t, g) => (bool)Call("KeepConverts", a, t, g);
        Ok(KC(true, 32, 32), "KeepConverts: erster Keep mit den Arten des Gems (Feuer) wandelt um");
        Ok(!KC(true, 512, 32), "KeepConverts: Keep einer geliehenen Art (Geist bei Feuer-Gem) wandelt nicht um");
        Ok(!KC(false, 32, 32), "KeepConverts: ausserhalb von SpellGems.Base nichts");
        Ok(!KC(true, 999, 999) && !KC(true, 0, 0), "KeepConverts: 'alle Arten' (999) und 0 bleiben wie PoV");

        // ------------------------------------------------------------ 2) PoV je Stand
        Ok(povs.Count >= 3, "mindestens drei PoV-Staende (" + povs.Count + ")");
        bool saw72 = false;
        foreach (string pov in povs)
        {
            var m = ModuleDefinition.ReadModule(pov);
            string tag = PovTag(m, pov);
            bool v72 = AtLeast72(tag);
            if (v72) saw72 = true;
            Func<string, TypeDefinition> T = n => m.GetType(n);

            // DealPeriodic: dieselbe Regel wie DealPeriodicOf
            var hits = T("PassiveTree.Gems.GemHits");
            var dps = hits != null ? hits.Methods.Where(x => x.Name == "DealPeriodic").ToList() : new List<MethodDefinition>();
            Func<MethodDefinition, bool> head = x => x.Parameters.Count >= 4 && x.Parameters[0].ParameterType.FullName == "Character" &&
                x.Parameters[1].ParameterType.FullName == "Player" && x.Parameters[2].ParameterType.FullName == "HitData/DamageTypes" &&
                x.Parameters[3].ParameterType.FullName == "HitData/HitType";
            var four = dps.FirstOrDefault(x => x.Parameters.Count == 4 && head(x));
            var more = dps.FirstOrDefault(x => x.Parameters.Count > 4 && head(x) &&
                x.Parameters.Skip(4).All(q => q.IsOptional || !q.ParameterType.IsValueType));
            Ok(four != null || more != null, tag + ": GemHits.DealPeriodic fuer Living Pyre gefunden (" + (four != null ? "4 Parameter" : more != null ? more.Parameters.Count + " Parameter, Rest null" : "keine") + ")");
            // 2.4.0: ab PoV 7.4.0 ist die Fassung mit fuenf Parametern nur Huelle um die innerste (sieben Parameter); Applying sitzt dort.
            // GE ruft weiter die Fuenfer-Fassung (DealPeriodicOf) und patcht die innerste (DealPeriodicInnerOf).
            var inner = dps.Where(head).OrderByDescending(x => x.Parameters.Count).FirstOrDefault();
            bool wrapped = inner != null && more != null && inner != more;
            if (v72) Ok(four == null && more != null && inner != null && Has(inner, "GemHits::Applying") && (!wrapped || Has(more, "GemHits::DealPeriodic(")),
                        tag + ": 4er-Fassung weg, neue Fassung ruft GemHits.Applying nur mit Knoten (wir geben null wie Valheiman.Api.AuraPulse)" +
                        (wrapped ? "; Aufruf-Form " + more.Parameters.Count + " Parameter ist Huelle um die innerste mit " + inner.Parameters.Count : ""));
            if (AtLeast74(tag))
            {
                Ok(wrapped && inner.Parameters.Count == 7 && inner.Parameters.Any(q => q.Name == "c") && inner.Parameters.Any(q => q.Name == "d") && inner.Parameters.Any(q => q.Name == "e"),
                   tag + ": innerste DealPeriodic-Form traegt die Parameter c, d, e der Prefixe (Patch-Ziel von GE 2.4.0)");
                var scaled = hits.Methods.FirstOrDefault(x => x.Name == "DealScaled");
                var deal7w = hits.Methods.FirstOrDefault(x => x.Name == "Deal" && x.Parameters.Count == 7);
                Ok(scaled != null && deal7w != null && Has(deal7w, "GemHits::DealScaled(") && !Has(deal7w, "GemCast::Build(") &&
                   new[] { "c", "d", "origin", "e", "area" }.All(n => scaled.Parameters.Any(q => q.Name == n)),
                   tag + ": GemHits.Deal ist Huelle um DealScaled, DealScaled traegt die Parameter c, d, origin, e, area (Patch-Ziel von GE 2.4.0)");
            }
            var api = T("Valheiman.Api.AuraPulse");
            var apiDot = api != null ? api.Methods.FirstOrDefault(x => x.Name == "DamageOverTime") : null;
            if (v72) Ok(apiDot != null && Has(apiDot, "ldnull") && Has(apiDot, "GemHits::DealPeriodic"), tag + ": PoVs Schnittstelle fuer fremde Auren gibt DealPeriodic ebenfalls null als Knoten");

            // Projektil-Kosten (2.0.12): Transpiler-Muster
            var vr = T("PassiveTree.ProjectileMods/VolleyResources");
            var post = vr != null ? vr.Methods.FirstOrDefault(x => x.Name == "Postfix" && x.Parameters.Count == 1) : null;
            Ok(post != null && Count(post, "Attack::GetAttackStamina()") == 1 && Count(post, "Attack::GetAttackEitr(") == 1,
               tag + ": VolleyResources.Postfix je ein GetAttackStamina/GetAttackEitr (VolleyTranspiler greift)");
            if (v72)
            {
                Ok(Has(post, "Ethereal::ExtrasFree"), tag + ": PoV 7.2 setzt die Kosten aetherischer/Skill-Salven selbst auf 0 (ExtrasFree)");
                // unser VolleyCost sitzt direkt hinter den beiden Aufrufen, vor ExtrasFree: 0 bleibt 0, nichts doppelt
                var ins = post.Body.Instructions.ToList();
                int st = ins.FindIndex(i => Txt(i).Contains("GetAttackStamina")), ex = ins.FindIndex(i => Txt(i).Contains("ExtrasFree"));
                Ok(st >= 0 && ex > st, tag + ": Kosten werden vor ExtrasFree gelesen (Reihenfolge wie angenommen)");
            }

            // SpellGems.Base: Keep-Aufrufe
            var sg = T("PassiveTree.Gems.SpellGems");
            var bas = sg != null ? sg.Methods.FirstOrDefault(x => x.Name == "Base" && x.Parameters.Count == 3) : null;
            int keeps = Count(bas, "StaffSpells::Keep(");
            bool firstTakes = false;
            if (bas != null)
            {
                var ins = bas.Body.Instructions.ToList();
                int k = ins.FindIndex(i => Txt(i).Contains("StaffSpells::Keep("));
                for (int j = Math.Max(0, k - 3); j < k && k > 0; j++) if (Txt(ins[j]).Contains("GemDef::Takes")) firstTakes = true;
            }
            Ok(firstTakes, tag + ": SpellGems.Base: erster Keep mit den Arten des Gems (GemDef.Takes)");
            // 2.4.0: PoV 7.4.0 hat den Keep je geliehener Art aus Base nach SpellGems.AddBorrowedDamage gezogen; Base ruft Keep einmal.
            // Fuer GE aendert das nichts: KeepPrefix wandelt nur beim ersten Keep in Base um und schaltet danach ab.
            bool v74 = AtLeast74(tag);
            Ok(v74 ? keeps == 1 && Has(bas, "SpellGems::AddBorrowedDamage") : v72 ? keeps == 2 && Has(bas, "BorrowedTypes::All") : keeps == 1,
               tag + ": SpellGems.Base ruft Keep " + keeps + "x" + (v74 ? " (geliehene Arten ueber AddBorrowedDamage)" : v72 ? " (2. je geliehener Art -> KeepPrefix nur beim ersten)" : ""));

            // GemCast.Build
            var cast = T("PassiveTree.Gems.GemCast");
            var b9 = cast != null ? cast.Methods.FirstOrDefault(x => x.Name == "Build" && x.Parameters.Count == 9) : null;
            Ok(b9 != null && b9.IsPublic, tag + ": GemCast.Build mit 9 Parametern (unsere Bindung)");
            // 2.4.0: ab PoV 7.4.0 baut DealScaled den Treffer (Deal ist nur Huelle)
            var deal = hits != null ? (hits.Methods.FirstOrDefault(x => x.Name == "DealScaled" && x.Parameters.Count >= 7) ?? hits.Methods.FirstOrDefault(x => x.Name == "Deal" && x.Parameters.Count == 7)) : null;
            var call = deal != null ? deal.Body.Instructions.FirstOrDefault(i => Txt(i).Contains("GemCast::Build(")) : null;
            int bArgs = call != null ? ((MethodReference)call.Operand).Parameters.Count : 0;
            Ok(bArgs == 9, tag + ": GemHits.Deal baut den Treffer ueber Build mit 9 Parametern (" + bArgs + ")");
            if (v72)
            {
                var b10 = cast.Methods.FirstOrDefault(x => x.Name == "Build" && x.Parameters.Count == 10);
                Ok(b10 != null && Has(b9, "GemCast::Build(") && b9.Body.Instructions.Count < 30,
                   tag + ": Build(9) ist nur noch die Huelle um Build(10, dry = false)");
            }

            // GemBoard.Resolve: eine Kapazitaets-Stelle
            var board = T("PassiveTree.Gems.GemBoard");
            var res = board != null ? board.Methods.FirstOrDefault(x => x.Name == "Resolve") : null;
            int caps = res == null ? 0 : res.Body.Instructions.Count(i => i.OpCode == Ci.OpCodes.Stfld && Txt(i).Contains("PassiveTree.Gems.Node::Capacity"));
            Ok(caps == 1, tag + ": GemBoard.Resolve genau eine Kapazitaets-Stelle (ResolveTranspiler, " + caps + ")");

            // Tag-Regel 7.2: Radius/Projectiles nur mit Tag
            var rad = cast != null ? cast.Methods.FirstOrDefault(x => x.Name == "Radius" && x.Parameters.Count == 2) : null;
            var prj = cast != null ? cast.Methods.FirstOrDefault(x => x.Name == "Projectiles" && x.Parameters.Count == 1) : null;
            if (v72)
            {
                var reach = T("PassiveTree.Gems.SkillReach");
                var spreads = reach != null ? reach.Methods.FirstOrDefault(x => x.Name == "Spreads") : null;
                var shoots = reach != null ? reach.Methods.FirstOrDefault(x => x.Name == "Shoots") : null;
                Ok(Has(rad, "SkillReach::Area") && Has(spreads, "ldc.i4.4"), tag + ": GemCast.Radius skaliert nur Gems mit Tag Area (SkillReach.Area)");
                Ok(Has(prj, "SkillReach::Projectiles") && Has(shoots, "67108872"), tag + ": GemCast.Projectiles nur fuer Gems mit Tag Projectile oder Ethereal");
                var ar = T("PassiveTree.Gems.GemAuras");
                var arad = ar != null ? ar.Methods.FirstOrDefault(x => x.Name == "Radius" && x.Parameters.Count == 1) : null;
                Ok(Has(arad, "GemCast::Radius"), tag + ": GemAuras.Radius laeuft ueber GemCast.Radius (Auren brauchen Tag Area)");
            }
            else Ok(rad != null && !Has(rad, "SkillReach"), tag + ": GemCast.Radius ohne Tag-Regel (wie bisher)");
        }
        Ok(saw72, "PoV 7.2.x unter den Staenden");

        // ------------------------------------------------------------ 3) Plugin
        var pm = ModuleDefinition.ReadModule(dll);
        var pt = pm.GetType(Plugin);
        Func<string, MethodDefinition> M = n => pt.Methods.FirstOrDefault(x => x.Name == n);
        Ok(Has(M("ResolveFireMembers"), "DealPeriodicOf") && !Has(M("ResolveFireMembers"), "ldstr DealPeriodic"),
           "Living Pyre bindet DealPeriodic nur ueber DealPeriodicOf");
        Ok(Has(M("DealPeriodicOf"), "ldstr DealPeriodic") && Has(M("DealPeriodicOf"), "GetDeclaredMethods"), "DealPeriodicOf: erst 4 Parameter, sonst neue Fassung");
        var pulse = M("FirePulse");
        Ok(pulse != null && Has(pulse, "PadArgs") && Has(pulse, "mDealPeriodic"), "FirePulse ruft DealPeriodic ueber PadArgs (Knoten = null)");
        var keep = M("KeepPrefix");
        bool off = false;
        if (keep != null)
        {
            var ins = keep.Body.Instructions.ToList();
            for (int i = 1; i < ins.Count; i++) if (Txt(ins[i]).Contains("stsfld") && Txt(ins[i]).Contains("spellConvert") && ins[i - 1].OpCode == Ci.OpCodes.Ldc_I4_0) off = true;
        }
        Ok(off && Has(keep, "KeepConverts"), "KeepPrefix: nur der erste Keep in Base, danach aus");
        Ok(Has(M("SpellBasePrefix"), "spellTakes") && Has(M("SpellBaseFinalizer"), "spellTakes"), "SpellBasePrefix/Finalizer setzen die Arten des Gems");

        // Tags der eigenen Gems gegen die 7.2-Regel
        var tags = new Dictionary<string, long>();
        foreach (object o in (Array)SF("Effects")) tags[(string)F(o, "Id")] = Convert.ToInt64(F(o, "Tags"));
        foreach (object o in (Array)SF("Techs")) tags[(string)F(o, "Id")] = Convert.ToInt64(F(o, "Tags"));
        var ownerToId = new Dictionary<string, string>
        {
            { "Skyfall", "senf-skyfall" }, { "BogBreath", "senf-bog-breath" }, { "RavensCry", "senf-ravens-cry" }, { "Rift", "senf-ymirs-rift" },
            { "HailOfShafts", "senf-hail-of-shafts" }, { "OdinsWrath", (string)SF("OdinId") }, { "BlackHole", (string)SF("HoleId") },
            { "FreyasTouch", (string)SF("FreyaId") }, { "AstridsLead", (string)SF("AstridId") }, { "SummonBlades", (string)SF("BladesId") },
            { "ThrowStars", (string)SF("StarsId") }, { "SummonBows", (string)SF("BowsId") }, { "TechDamagePrefix", (string)SF("MjolnirId") },
            // 2.3.0 Stufe A
            { "Brand23", (string)SF("ThrudId") }, { "ValkyrieCry", (string)SF("ValkId") }, { "ForefathersCry", (string)SF("ForeId") },
            { "JotunnBellow", (string)SF("JotunnId") }, { "SwordAge", (string)SF("SwordAgeId") },
            // 2.3.0 Stufe C (NewVolley: gemeinsamer Aufbau fuer Rime Edge und Surtr's Strike, beide mit Tag Projectile)
            { "GungnirImpact", (string)SF("GungnirId") }, { "HraesvelgBurst", (string)SF("HraesId") }, { "FylgjaThrow", (string)SF("FylgjaId") },
            { "NewVolley", (string)SF("RimeEdgeId") },
            // 2.3.0 Stufe D
            { "NithingPole", (string)SF("PoleId") }
        };
        // 2.2.1 hatte zwei bewusste Ausnahmen (Einherjar Blades, Mjoelnir). 2.2.2: Entscheidung des Nutzers 06.12.2026, beide mit Area,
        // also keine Ausnahme mehr (jeder Nutzer von Radius(...) traegt Area)
        var except = new HashSet<string>();
        var radiusUsers = new SortedSet<string>(); var projUsers = new SortedSet<string>();
        foreach (var md in AllMethods(pt))
        {
            if (!md.HasBody) continue;
            foreach (var i in md.Body.Instructions)
            {
                var r = i.Operand as MethodReference;
                if (r == null || r.DeclaringType.FullName != Plugin) continue;
                if (r.Name == "Radius" && r.Parameters.Count == 2 && r.Parameters[0].ParameterType.FullName == "System.Object") radiusUsers.Add(Owner(md));
                if (r.Name == "ExtraProjectiles") projUsers.Add(Owner(md));
            }
        }
        var unknown = radiusUsers.Concat(projUsers).Where(n => !ownerToId.ContainsKey(n) && !except.Contains(n)).Distinct().ToList();
        Ok(unknown.Count == 0, "alle Nutzer von Radius/ExtraProjectiles zugeordnet (" + string.Join(",", radiusUsers) + " | " + string.Join(",", projUsers) + ")" +
           (unknown.Count > 0 ? " (neu: " + string.Join(",", unknown) + ")" : ""));
        var noArea = radiusUsers.Where(n => ownerToId.ContainsKey(n) && !except.Contains(n) && (tags[ownerToId[n]] & Area) == 0).ToList();
        Ok(noArea.Count == 0, "Gems mit Radius(...) tragen Tag Area (PoV 7.2 skaliert sonst nicht)" + (noArea.Count > 0 ? " (fehlt: " + string.Join(",", noArea) + ")" : ""));
        var noProj = projUsers.Where(n => ownerToId.ContainsKey(n) && (tags[ownerToId[n]] & (Projectile | Ethereal)) == 0).ToList();
        Ok(noProj.Count == 0, "Gems mit ExtraProjectiles tragen Tag Projectile/Ethereal" + (noProj.Count > 0 ? " (fehlt: " + string.Join(",", noProj) + ")" : ""));
        Ok((tags[(string)SF("AstridId")] & Area) != 0, "Astrid's Lead hat jetzt Tag Area (Verbuendeten-Radius)");
        Ok((tags[(string)SF("BladesId")] & Area) != 0 && (tags[(string)SF("MjolnirId")] & Area) != 0,
           "2.2.2: Einherjar Blades und Mjoelnir tragen Tag Area (Entscheidung des Nutzers; Suchradius/Sprungweite wachsen unter 7.2 mit Flaeche)");
        Ok(tags[(string)SF("BladesId")] == (1 | 2 | 4 | 32 | Ethereal) && tags[(string)SF("MjolnirId")] == (1 | 2 | 4 | 1024 | 1048576 | 134217728),
           "2.2.2: sonst unveraendert (Blades " + tags[(string)SF("BladesId")] + ", Mjoelnir " + tags[(string)SF("MjolnirId")] + ")");
        var auraNoArea = new List<string>();
        // 2.3.0: Rime Mantle wirkt nur beim Traeger und hat keinen Radius, also bewusst ohne Area
        foreach (object a in (Array)SF("Auras")) if ((Convert.ToInt64(F(a, "Tags")) & Area) == 0 && (string)F(a, "Id") != (string)SF("MantleId")) auraNoArea.Add((string)F(a, "Name"));
        Ok(auraNoArea.Count == 0, "alle eigenen Auren tragen Tag Area (GemAuras.Radius ab 7.2; Rime Mantle ausgenommen, nur Traeger)" + (auraNoArea.Count > 0 ? " (fehlt: " + string.Join(",", auraNoArea) + ")" : ""));
        Ok((Convert.ToInt64(SF("FireTags")) & Area) != 0, "Living Pyre traegt Tag Area");

        Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle)" : "FEHLER: " + bad + " von " + cases);
        return bad == 0 ? 0 : 1;
    }
}

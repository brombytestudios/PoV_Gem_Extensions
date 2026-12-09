// Offline-Pruefung 2.2.0 (neun neue Skill-Gems, Docs\SkillGems-2.2-Entwurf.md):
// (1) Daten: Ids, Namen, Texte mit allen Platzhaltern, Tags je Kategorie (Attack/Spell/Movement/Trigger/Curse wie PoVs
//     GemCutWindow.In), keine Aura-Tags, Waffenbindung der Angriffe, Schneidestufen, Icons item_/hex_ im Plugin,
// (2) reine Rechnungen: Zielwahl, Sog-Richtung, Stoss-Weg, Seelenbrand-Deckel, Ironfist-Faktor, Heilung je Sekunde,
// (3) PoV-IL 7.0.2/7.0.3 und Valheim-IL: alle Bausteine, die InitGems22/MakeTechDefs per Reflection nutzen, und die Annahmen
//     (Rolle 4 aus HandSkills.Gem, WeaponDamage in AltAttacks.Get, Stossrichtung in GemHits.Deal, Rueckstoss-Formel),
// (4) Einbau: Aufrufe aus MakePackDefs/InitEffects/Update/RunOwn, Patches, eine "[Gem-Diag]"-Zeile je Ausloesungsweg.
// Bauen: csc /target:exe /platform:x64 /r:<Mono.Cecil.dll> Gems22Test.cs
// Aufruf: Gems22Test.exe <Plugin-DLL> <PoV-7.0.2-DLL> <PoV-7.0.3-DLL> <Suchordner...> (Managed-Ordner mit assembly_valheim zuerst)
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Mono.Cecil;
using Ci = Mono.Cecil.Cil;

public static class Gems22Test
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    const string Plugin = "Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin";
    static int bad, cases;
    static Type p;

    static readonly string[] Ids =
    {
        "senf-tech-mjolnir", "senf-tech-ironfist", "senf-odins-wrath", "senf-black-hole", "senf-freyas-touch", "senf-astrids-lead",
        "senf-ragnars-destiny", "senf-curse-doom", "senf-curse-damnation"
    };
    const long Movement = 8589934592L, BuffAura = 512, AuraTag = 8388608, Attack = 1048576, Heal = 65536, Lightning = 1024,
               Spirit = 524288, Knockback = 256;

    static int Main(string[] args)
    {
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture; // IL-Zahlen mit Punkt
        // 2.2.0: beliebig viele PoV-DLLs (7.0.2 live, 7.0.3, 7.1.2), dann Suchordner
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

    static object SF(string n) { var f = p.GetField(n, S); return f != null ? f.GetValue(null) : null; }
    static object F(object o, string f)
    {
        var fi = o.GetType().GetField(f, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        return fi != null ? fi.GetValue(o) : null;
    }
    static object Call(string m, params object[] a) { return p.GetMethod(m, S).Invoke(null, a); }

    static IEnumerable<string> Holes(string text)
    {
        foreach (Match m in Regex.Matches(text ?? "", @"\{([a-z\-]+)\}")) yield return m.Groups[1].Value;
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string dll, List<string> povs)
    {
        Assembly pl = Assembly.LoadFrom(dll);
        p = pl.GetType(Plugin, true);
        string ver = (string)p.GetField("PluginVersion", S).GetValue(null);
        Console.WriteLine("Plugin " + ver + ", " + dll);
        Ok(new Version(ver) >= new Version(2, 2, 0), "Version ab 2.2.0");

        // ------------------------------------------------------------ 1) Daten
        var byId = new Dictionary<string, object>();
        var kindOf = new Dictionary<string, string>();
        foreach (object o in (Array)SF("Techs")) { byId[(string)F(o, "Id")] = o; kindOf[(string)F(o, "Id")] = "Attack"; }
        foreach (object o in (Array)SF("Effects")) { string id = (string)F(o, "Id"); if (Array.IndexOf(Ids, id) >= 0) { byId[id] = o; kindOf[id] = "Spell"; } }
        foreach (object o in (Array)SF("CurseSpecs")) { string id = (string)F(o, "Id"); if (Array.IndexOf(Ids, id) >= 0) { byId[id] = o; kindOf[id] = "Curse"; } }
        foreach (object o in (Array)SF("Triggers")) { string id = (string)F(o, "Id"); if (Array.IndexOf(Ids, id) >= 0) { byId[id] = o; kindOf[id] = "Trigger"; } }
        Ok(Ids.All(byId.ContainsKey), "alle neun Gems in den Tabellen (" + byId.Count + "/9" + string.Concat(Ids.Where(i => !byId.ContainsKey(i)).Select(i => ", fehlt " + i)) + ")");
        Ok(((Array)SF("Techs")).Length == 10, "zehn Angriffe (Techs: Mjoelnir, Ironfist, 2.3 Stufe C: acht Waffen-Techniken)");

        // Ids nur einmal ueber alle Tabellen
        var all = new List<string>();
        foreach (string t in new[] { "Techs", "Effects", "CurseSpecs", "Triggers" }) foreach (object o in (Array)SF(t)) all.Add((string)F(o, "Id"));
        Ok(all.Count == all.Distinct().Count(), "keine doppelte Id ueber Angriffe, Effekte, Flueche, Trigger (" + all.Count + ")");

        var names = new Dictionary<string, string>
        {
            { "senf-tech-mjolnir", "Mjölnir" }, { "senf-tech-ironfist", "Björn's Ironfist" }, { "senf-odins-wrath", "Odin's Wrath" },
            { "senf-black-hole", "Black Hole" }, { "senf-freyas-touch", "Freya's Touch" }, { "senf-astrids-lead", "Astrid's Lead" },
            { "senf-ragnars-destiny", "Ragnar's Destiny" }, { "senf-curse-doom", "Doom" }, { "senf-curse-damnation", "Damnation" }
        };
        foreach (string id in Ids)
        {
            if (!byId.ContainsKey(id)) continue;
            object o = byId[id];
            string kind = kindOf[id];
            Ok((string)F(o, "Name") == names[id], id + ": Name \"" + F(o, "Name") + "\"");
            // Platzhalter: eigene Parameter, bei Fluechen Param + duration/boss (PoV), bei Triggern gain/energy/cooldown (PoV)
            var have = new HashSet<string>();
            var pars = F(o, "Params") as IList;
            if (pars != null) foreach (object x in pars) have.Add((string)x);
            if (kind == "Curse") { have.Add((string)F(o, "Param")); have.Add("duration"); have.Add("boss"); }
            if (kind == "Trigger") { have.Add("gain"); have.Add("energy"); have.Add("cooldown"); }
            var miss = Holes((string)F(o, "Text")).Where(h => !have.Contains(h)).ToList();
            Ok(miss.Count == 0 && ((string)F(o, "Text")).Length > 40, id + ": Text mit allen Platzhaltern" + (miss.Count > 0 ? " (fehlt " + string.Join(",", miss) + ")" : ""));
            Ok(!string.IsNullOrEmpty((string)F(o, "Flavor")), id + ": Flavor-Text");
            if (kind == "Curse") continue;
            long tags = Convert.ToInt64(F(o, "Tags"));
            Ok((tags & (BuffAura | AuraTag)) == 0, id + ": keine Aura-Tags (Gem Rows 2.0)");
        }

        // Kategorien wie PoVs GemCutWindow.In: Attack = Rolle Technique, Movement = Tag Movement
        Func<string, long> TagsOf = id => byId.ContainsKey(id) ? Convert.ToInt64(F(byId[id], "Tags")) : 0L;
        Ok(kindOf["senf-tech-mjolnir"] == "Attack" && kindOf["senf-tech-ironfist"] == "Attack", "Mjoelnir und Ironfist sind Angriffe (Techniken)");
        Ok((TagsOf("senf-astrids-lead") & Movement) != 0, "Astrid's Lead hat Tag Movement (Kategorie Bewegung)");
        Ok((TagsOf("senf-tech-mjolnir") & (Attack | Lightning)) == (Attack | Lightning) && (TagsOf("senf-tech-ironfist") & (Attack | Knockback)) == (Attack | Knockback),
           "Angriffe tragen Attack (+ Blitz bzw. Rueckstoss) fuer Supports");
        Ok((TagsOf("senf-freyas-touch") & Heal) != 0 && (TagsOf("senf-odins-wrath") & Lightning) != 0 && (TagsOf("senf-black-hole") & Spirit) != 0,
           "Zauber-Tags: Freya Heal, Odin Lightning, Black Hole Spirit");
        Ok(kindOf["senf-curse-doom"] == "Curse" && kindOf["senf-curse-damnation"] == "Curse" && kindOf["senf-ragnars-destiny"] == "Trigger",
           "Doom/Damnation Flueche, Ragnar's Destiny Trigger");
        object mj = byId["senf-tech-mjolnir"], fi = byId["senf-tech-ironfist"];
        Ok((string)F(mj, "Weapons") == "Clubs" && ((int[])F(mj, "Chips")).SequenceEqual(new[] { 26, 12 }) &&
           (string)F(fi, "Weapons") == "Fists" && ((int[])F(fi, "Chips")).SequenceEqual(new[] { 37, 12 }),
           "Waffenbindung: Mjoelnir Keulen (26) + Alternativangriff (12), Ironfist Faeuste (37) + Alternativangriff");
        Ok((float)F(mj, "WeaponDamage") > 1f && (float)F(fi, "WeaponDamage") > (float)F(mj, "WeaponDamage"), "WeaponDamage: Mjoelnir > 1, Ironfist schwerer");
        object ds = byId["senf-ragnars-destiny"];
        Ok((int)F(ds, "Event") == 112 && (int)F(ds, "Provides") == 7, "Ragnar's Destiny: Ereignis 112, liefert Ziel/Position/Waffe (7)");

        var cut = SF("CutLevels") as IDictionary;
        Ok(cut != null && Ids.All(id => cut.Contains(id)), "alle neun mit eigener Schneidestufe");
        if (cut != null) Ok((int)cut["senf-tech-ironfist"] == 14 && (int)cut["senf-black-hole"] == 80 && (int)cut["senf-odins-wrath"] == 60, "Stufen wie Entwurf (Ironfist 14, Odin 60, Black Hole 80)");

        var res = new HashSet<string>(pl.GetManifestResourceNames());
        var noIcon = Ids.Where(id => !res.Contains("icons.item_" + id + ".png") || !res.Contains("icons.hex_" + id + ".png")).ToList();
        Ok(noIcon.Count == 0, "Icons item_/hex_ fuer alle neun eingebettet" + (noIcon.Count > 0 ? " (fehlt " + string.Join(",", noIcon) + ")" : ""));

        // ------------------------------------------------------------ 2) reine Rechnungen (Vector3 aus UnityEngine.CoreModule)
        PureChecks();

        // ------------------------------------------------------------ 3) PoV- und Valheim-IL
        Ok(povs.Count >= 2, "mindestens zwei PoV-Staende geprueft (" + povs.Count + ")");
        foreach (string pov in povs)
        {
            var m = ModuleDefinition.ReadModule(pov);
            string tag = PovTag(pov);
            Func<string, TypeDefinition> T = n => m.GetType(n);
            // 2.2.3 (Afterburn an Mjoelnir/Blades): warum GE die Treffer nicht als Flaeche an PoV gibt, und was die Brandflaeche tut
            {
                var hitsT = T("PassiveTree.Gems.GemHits");
                var deal7 = DealBody(hitsT); // 2.4.0: ab PoV 7.4.0 ist Deal nur Huelle, der Treffer entsteht in DealScaled
                Ok(deal7 != null && deal7.Parameters[6].Name == "area" && Seq(deal7, "ldarg.s area", "GemCast::Build", 2) && Seq(deal7, "ldarg.s area", "GemCast::Tags", 2),
                   tag + ": GemHits.Deal gibt area an GemCast.Build und GemCast.Tags weiter");
                var cast = T("PassiveTree.Gems.GemCast");
                var tags1 = cast != null ? cast.Methods.FirstOrDefault(x => x.Name == "Tags" && x.Parameters.Count == 1) : null;
                Ok(tags1 != null && Has(tags1, "ldc.i4.s 16"), tag + ": GemCast.Tags(area) setzt HitTag Area (16)");
                var ctx = T("PassiveTree.HitContext");
                var of = ctx != null ? ctx.Methods.FirstOrDefault(x => x.Name == "Of" && x.Parameters.Count == 6) : null;
                Ok(of != null && Seq(of, "ldc.i4.s 16", "ldc.i4.s 114", 4), tag + ": HitContext.Of macht aus HitTag Area Subject Area (114) -> Flaechen-Boni (darum area=false)");
                var ail = T("PassiveTree.AilmentOps");
                var pool = ail != null ? ail.Methods.FirstOrDefault(x => x.Name == "Pool" && x.Parameters.Count == 5) : null;
                Ok(pool != null && pool.Parameters[0].ParameterType.Name == "Vector3" && pool.Parameters[4].ParameterType.Name == "GroundSource" &&
                   Has(pool, "PassiveTree.Floor::Under") && Has(pool, "ground.radius"), tag + ": AilmentOps.Pool(at, dps, ., Dauer, Quelle) legt auf den Boden, Groesse fest (ground.radius)");
                var ground = T("PassiveTree.GroundEffects");
                var comp = ground != null ? ground.Methods.FirstOrDefault(x => x.Name == "Compute") : null;
                Ok(comp != null && Seq(comp, "GroundLayer::Dps", "ble.un.s", 1) && !Seq(comp, "GroundLayer::Dps", "add", 2),
                   tag + ": GroundEffects.Compute nimmt je Art die staerkste Flaeche (vergleicht Dps, addiert nicht)");
            }
            var hand = T("PassiveTree.Gems.HandSkills");
            var gem = hand != null ? hand.Methods.FirstOrDefault(x => x.Name == "Gem" && x.Parameters.Count == 10) : null;
            Ok(gem != null && gem.Parameters[2].ParameterType.Name == "ActionSlot" && gem.Parameters[4].ParameterType.Name == "Tag" &&
               gem.Parameters[8].ParameterType.FullName == "System.Single", tag + ": HandSkills.Gem(id, name, slot, weapons, tags, chips, glyph, text, weaponDamage, own)");
            bool role4 = gem != null && Seq(gem, "stfld PassiveTree.Gems.Role PassiveTree.Gems.GemDef::Role", "ldc.i4.4", -1);
            Ok(role4, tag + ": HandSkills.Gem setzt Rolle 4 (Technique = Kategorie Attack)");
            var tech = hand != null ? hand.Methods.FirstOrDefault(x => x.Name == "Technique" && x.Parameters.Count == 4 && x.IsPublic) : null;
            Ok(tech != null && tech.Parameters[1].ParameterType.FullName == "System.Boolean", tag + ": HandSkills.Technique(id, primary, weapon, make) oeffentlich");
            Ok(hand != null && hand.Methods.Any(x => x.Name == "Plain" && x.Parameters.Count == 1) && hand.Methods.Any(x => x.Name == "IsFists"),
               tag + ": HandSkills.Plain und IsFists");
            var alt = T("PassiveTree.AltAttacks");
            // 2.4.0: Add(Provider) bis PoV 7.3.0, Add(Provider, bool refresh = true) ab 7.4.0; GE bindet ueber AltAddOf und PadArgs
            Ok(alt != null && alt.Methods.Any(x => x.Name == "Add" && x.IsStatic && x.Parameters.Count >= 1 && x.Parameters[0].ParameterType.Name == "Provider" &&
                                                   x.Parameters.Skip(1).All(q => q.IsOptional)) && alt.Methods.Any(x => x.Name == "MadeBy"), tag + ": AltAttacks.Add/MadeBy");
            var get = alt != null ? alt.Methods.FirstOrDefault(x => x.Name == "Get") : null;
            Ok(get != null && Has(get, "GemTechniques::WeaponDamage") && Has(get, "Attack::m_damageMultiplier"),
               tag + ": AltAttacks.Get multipliziert den Angriff mit GemTechniques.WeaponDamage");
            var prov = alt != null ? alt.NestedTypes.FirstOrDefault(x => x.Name == "Provider") : null;
            Ok(prov != null && prov.Fields.Any(x => x.Name == "Id") && prov.Fields.Any(x => x.Name == "AnimSpeed"), tag + ": Provider.Id/AnimSpeed");
            var gt = T("PassiveTree.Gems.GemTechniques");
            Ok(gt != null && gt.Methods.Any(x => x.Name == "NodeOfAttack" && x.Parameters.Count == 3) && gt.Methods.Any(x => x.Name == "On"),
               tag + ": GemTechniques.NodeOfAttack(Attack, Provider, ItemData)");
            var gc = T("PassiveTree.Gems.GemCost");
            Ok(gc != null && gc.Methods.Any(x => x.Name == "Of" && x.Parameters.Count == 1) && gc.Methods.Any(x => x.Name == "OfAttack" && x.Parameters.Count == 3),
               tag + ": GemCost.Of(Node) und OfAttack (Diagnose)");
            var deal = DealBody(T("PassiveTree.Gems.GemHits"));
            Ok(deal != null && Seq(deal, "Character::GetCenterPoint", "UnityEngine.Vector3::op_Subtraction", 12) && Has(deal, "ldarg.3"),
               tag + ": GemHits.Deal stoesst in Richtung Mitte(Ziel) - pos (Sog ueber PullFrom)");
            var win = T("PassiveTree.Gems.GemCutWindow");
            var inM = win != null ? win.Methods.FirstOrDefault(x => x.Name == "In") : null;
            Ok(inM != null && Has(inM, "8589934592") && Has(inM, "get_IsCurse") && Has(inM, "get_IsSpell"), tag + ": GemCutWindow.In: Movement-Tag, Spell, Curse wie angenommen");
            var cat = T("PassiveTree.Gems.GemCatalog");
            var rf = cat != null ? cat.Methods.FirstOrDefault(x => x.Name == ".cctor") : null;
            var free = rf != null ? rf.Body.Instructions.Where(i => i.OpCode == Ci.OpCodes.Ldstr).Select(i => (string)i.Operand).ToList() : new List<string>();
            Ok(new[] { "range", "push", "count", "radius", "duration", "cooldown" }.All(free.Contains), tag + ": PoVs rankFree hat range/push/count/radius/duration/cooldown");
            // 2.2.0: dieselbe DLL unter 7.0.2 und 7.1.2 (Docs\PoV-7.1.2-Update.md, Abschnitt 5)
            var statT = T("PassiveTree.Stat");
            var statNames = statT != null ? new HashSet<string>(statT.Fields.Where(f => f.IsStatic).Select(f => f.Name)) : new HashSet<string>();
            Func<string, bool> resolves = n => ((string[])Call("StatNames", n)).Any(statNames.Contains);
            var auraStats = new List<string>();
            foreach (object a in (Array)SF("Auras")) foreach (object s in (IList)F(a, "ModStats")) auraStats.Add((string)s);
            var unres = auraStats.Where(n => !resolves(n)).Distinct().ToList();
            Ok(unres.Count == 0, tag + ": alle Aura-Stats ueber StatNames aufloesbar (" + auraStats.Count + ")" + (unres.Count > 0 ? " (fehlt " + string.Join(",", unres) + ")" : ""));
            Ok(resolves("AttrIntelligence") && resolves("AttrSpirit"), tag + ": Living Pyre findet das Intelligenz-Attribut (AttrIntelligence/AttrSpirit)");
            var looks = T("PassiveTree.AuraLooks");
            var upd = looks != null ? looks.Methods.FirstOrDefault(x => x.Name == "Update" && (x.Parameters.Count == 9 || x.Parameters.Count == 10 && x.Parameters[9].ParameterType.FullName == "System.Boolean")) : null;
            Ok(upd != null && upd.Parameters[8].ParameterType.FullName == "System.Single", tag + ": AuraLooks.Update mit 9 oder 10 Parametern (10. = bool plain)" + (upd != null ? " (" + upd.Parameters.Count + ")" : ""));
            var timed = T("PassiveTree.TimedStatus");
            var show = timed != null ? timed.Methods.FirstOrDefault(x => x.Name == "Show" && x.Parameters.Count >= 10 && x.Parameters[4].ParameterType.FullName == "System.Single") : null;
            Ok(show != null && show.Parameters.Skip(10).All(x => x.IsOptional), tag + ": TimedStatus.Show mit >= 10 Parametern, neue nur optional" + (show != null ? " (" + show.Parameters.Count + ")" : ""));
            var cw = win != null ? win.NestedTypes.FirstOrDefault(x => x.Name == "Cat") : null;
            Ok(cw != null && new[] { "Attack", "Spell", "Movement", "Support", "Trigger", "Aura", "Curse" }.All(n => cw.Fields.Any(f => f.Name == n)),
               tag + ": GemCutWindow.Cat hat alle Kategorien (Zahlen verschieben sich ab 7.0.3, das Fenster sucht nach Namen)");
        }
        string managed = dirs.Select(d => Path.Combine(d, "assembly_valheim.dll")).FirstOrDefault(File.Exists);
        if (managed != null)
        {
            var v = ModuleDefinition.ReadModule(managed);
            var ch = v.GetType("Character");
            var push = ch.Methods.FirstOrDefault(x => x.Name == "ApplyPushback" && x.Parameters.Count == 2);
            Ok(push != null && push.IsPublic && Has(push, "get_mass") && Has(push, "Mathf::Clamp01") && Has(push, "2.5"), "Valheim: ApplyPushback(dir, f) = f x Clamp01(1+Ausruestung) / Masse x 2,5");
            var add = ch.Methods.FirstOrDefault(x => x.Name == "AddPushbackForce");
            Ok(add != null && Has(add, "ldc.r4 20"), "Valheim: AddPushbackForce haelt 20 m/s in Stossrichtung");
            var dis = ch.Fields.FirstOrDefault(x => x.Name == "c_PushForceDissipation");
            Ok(dis != null && dis.HasConstant && Convert.ToSingle(dis.Constant) == 100f, "Valheim: Rueckstoss baut 100 je s ab");
            Ok(v.GetType("Humanoid").Fields.Any(x => x.Name == "m_currentAttack"), "Valheim: Humanoid.m_currentAttack");
            var se = v.GetType("SEMan");
            Ok(new[] { "s_statusEffectBurning", "s_statusEffectPoison", "s_statusEffectFrost" }.All(n => se.Fields.Any(x => x.Name == n && x.IsStatic && x.IsPublic)),
               "Valheim: SEMan.s_statusEffectBurning/Poison/Frost");
            Ok(ch.Methods.Any(x => x.Name == "GetCharactersInRange" && x.IsStatic && x.IsPublic) && ch.Methods.Any(x => x.Name == "Stagger" && x.IsPublic),
               "Valheim: Character.GetCharactersInRange und Stagger oeffentlich");
        }
        else Ok(false, "assembly_valheim.dll in den Suchordnern");

        // ------------------------------------------------------------ 4) Einbau
        var pm = ModuleDefinition.ReadModule(dll);
        var pt = pm.GetType(Plugin);
        Func<string, MethodDefinition> M = n => pt.Methods.FirstOrDefault(x => x.Name == n);
        Ok(Has(M("MakePackDefs"), "MakeTechDefs"), "MakePackDefs legt die Angriffe an (MakeTechDefs)");
        Ok(Has(M("InitEffects"), "InitGems22"), "InitEffects ruft InitGems22");
        Ok(Has(M("Update"), "Gems22Tick"), "Update ruft Gems22Tick");
        var run = M("RunOwn");
        Ok(new[] { "OdinsWrath", "BlackHole", "FreyasTouch", "AstridsLead" }.All(n => Has(run, "::" + n + "(")), "RunOwn fuehrt die vier Zauber aus");
        var init = M("InitGems22");
        Ok(new[] { "TechDamagePrefix", "Gems22RpcPrefix", "Gems22RpcPostfix", "DoomApplyPrefix", "Gems22DeathPrefix" }.All(n => HasIn(pt, "InitGems22", "ldstr " + n)),
           "InitGems22 patcht Damage, RPC_Damage, ApplyDamage, OnDeath");
        Ok(Has(M("RegisterPackDefs"), "TechSpec") && Has(M("UnlockPackDefs"), "techByDef"), "Angriffe werden angemeldet und freigeschaltet");
        // Diagnose je Ausloesungsweg
        var diag = new Dictionary<string, string>
        {
            { "TechDamagePrefix", "GemDiag" }, { "MjolnirStrike", "GemDiag" }, { "OdinsWrath", "GemDiag" }, { "BlackHole", "[Gem-Diag] Black Hole" },
            { "CloseHole", "GemDiag" }, { "FreyasTouch", "[Gem-Diag] Freya" }, { "FreyaDiag", "GemDiag" }, { "AstridsLead", "GemDiag" },
            { "DoomBurst", "[Gem-Diag] Doom" }, { "DamnBurstNow", "[Gem-Diag] Damnation" }, { "OnGemEvent", "[Gem-Diag] Ragnar's Destiny" }
        };
        var noDiag = diag.Where(kv => !Has(M(kv.Key), kv.Value)).Select(kv => kv.Key).ToList();
        Ok(noDiag.Count == 0, "jede Ausloesung schreibt eine [Gem-Diag]-Zeile" + (noDiag.Count > 0 ? " (fehlt in " + string.Join(",", noDiag) + ")" : ""));
        // 2.2.5: Astrid's Lead setzt den Stoss direkt (unabhaengig von PoVs Rueckstoss-Minderung), Doom/Damnation suchen vom Fuss
        if (new Version(ver) >= new Version(2, 2, 5))
        {
            Ok(Math.Abs((float)Call("DashForce", 5f) - 25f) < 0.001f && (float)Call("DashForce", -1f) == 0f && Math.Abs(0.2f * (float)Call("DashForce", 12f) - 12f) < 0.001f,
               "DashForce: 5 m -> Staerke 25 (Weg = 0,2 x Staerke), nie negativ, ohne Masse und Ausruestung");
            var sp = M("SetPush");
            Ok(sp != null && Has(sp, "ldstr m_pushForce") && Has(sp, "FieldInfo::SetValue") && Has(sp, "get_magnitude") && !Has(sp, "ApplyPushback"),
               "SetPush: schreibt Character.m_pushForce direkt, nur wenn staerker als ein laufender Stoss, ohne ApplyPushback");
            var al = M("AstridsLead");
            Ok(Has(al, "DashForce") && Seq(al, "::SetPush(", "ApplyPushback", 24) && !Seq(al, "ApplyPushback", "::SetPush(", 60),
               "AstridsLead: zuerst SetPush, Character.ApplyPushback nur als Rueckfall (dort mindert PoVs KnockbackTaken.Push die Kraft)");
            Ok(Has(al, "ldstr direkt gesetzt, Staerke "), "AstridsLead: [Gem-Diag] nennt den direkten Stoss");
            var db = M("DoomBurst"); var dn = M("DamnBurstNow");
            Ok(db != null && db.Parameters.Count == 5 && db.Parameters[2].Name == "foot" && Seq(db, "ldarg.2", "GetCharactersInRange", 3) && !Seq(db, "ldarg.1", "GetCharactersInRange", 3),
               "DoomBurst: Zielsuche vom Fuss des Verfluchten (foot), nicht von der Mitte (at)");
            Ok(dn != null && dn.Parameters.Count == 6 && dn.Parameters[2].Name == "foot" && Seq(dn, "ldarg.2", "GetCharactersInRange", 3) && !Seq(dn, "ldarg.1", "GetCharactersInRange", 3),
               "DamnBurstNow: Zielsuche vom Fuss des Toten (foot), nicht von der Mitte (at)");
            Ok(Has(db, "ldarg.1") && Has(dn, "ldarg.1"), "DoomBurst/DamnBurstNow: Effekte bleiben an der Mitte (at)");
            var dp = M("Gems22DeathPrefix"); var dtk = M("DoomTick");
            Ok(Has(dp, "Character::GetCenterPoint") && Has(dp, "Component::get_transform") && Has(dp, "Transform::get_position"),
               "Gems22DeathPrefix: merkt Mitte und Fuss des Sterbenden");
            Ok(Has(dtk, "Component::get_transform") && Has(dtk, "Transform::get_position") && Has(dtk, "::DoomBurst("), "DoomTick (Fluchende): Suche ebenfalls vom Fuss");
        }
        // 2.2.3: Afterburn am Einschlag (Mjoelnir, Einherjar Blades)
        if (new Version(ver) >= new Version(2, 2, 3))
        {
            var ib = M("ImpactBurn");
            Ok(ib != null && Has(ib, "ImpactStep") && Has(ib, "MethodBase::Invoke") && Has(ib, "GemDiag") && Has(ib, "ldstr Afterburn am Einschlag") &&
               Has(ib, "Component::get_transform"), "ImpactBurn: Sammelregel, Brandflaeche (AilmentOps.Pool) unter dem Ziel, [Gem-Diag] 'Afterburn am Einschlag'");
            Ok(Has(ib, "System.Tuple::Create") || (Has(ib, "ImpactLedger") && Has(M("ImpactLedger"), "System.Tuple::Create")),
               "ImpactBurn: gesammelt je Knoten und Ziel (sonst bekaeme in einer Gruppe jeder Gegner die Summe aller Ziele)");
            if (new Version(ver) >= new Version(2, 2, 4)) // Variante B: Mjoelnirs Keulenschlag zaehlt mit
            {
                var blowM = M("ImpactBlow");
                Ok(blowM != null && Has(blowM, "ImpactCollect") && Has(blowM, "OwnSupports") && Has(blowM, "ImpactLedger") && !Has(blowM, "MethodBase::Invoke"),
                   "ImpactBlow: sammelt nur (keine Flaeche, kein PoV-Aufruf), nur wenn Afterburn im Sockel steckt");
                var tdp = M("TechDamagePrefix");
                Ok(Has(tdp, "ImpactBlow") && Seq(tdp, "ImpactBlow", "lastStrikeAt", 8), "TechDamagePrefix: Mjoelnirs Schlag geht vor der StrikeGap-Sperre an ImpactBlow (jeder Schlag zaehlt)");
                Ok(!Has(blowM, "HitData::") && !Has(blowM, "set_m_"), "ImpactBlow aendert den Treffer nicht (Schaden ohne Afterburn wie 2.2.3)");
            }
            Ok(Has(M("ImpactGemName"), "techDefById") && Has(M("ImpactGemName"), "ldstr senf-tech-mjolnir") && Has(M("ImpactGemName"), "effectByDef"),
               "ImpactGemName: nur Mjoelnir (Technik) und Einherjar Blades (EffectKind.Blades)");
            var own = M("DealOwnNode");
            Ok(Has(own, "ImpactBurn") && Seq(own, "ldarg.s area", "ImpactBurn", 30), "DealOwnNode: Treffer ohne area (Mjoelnir) -> ImpactBurn");
            Ok(Has(M("DealPrefix"), "ImpactBurn"), "DealPrefix (Run-Weg, BladeStrike mit SetupRun): Treffer ohne area -> ImpactBurn");
            var strike = M("MjolnirStrike");
            Ok(Has(strike, "stsfld System.Boolean Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin::impactSkip"), "MjolnirStrike: Spruenge zaehlen nicht fuer Afterburn (impactSkip)");
            // area bleibt false: die Deal-Aufrufe von Mjoelnir und Blades laden vor dem Invoke kein true als 7. Argument
            Func<MethodDefinition, bool> areaFalse = md =>
            {
                var ins = md != null && md.HasBody ? md.Body.Instructions.ToList() : null;
                if (ins == null) return false;
                bool sawDeal = false;
                for (int k = 0; k < ins.Count; k++)
                {
                    if (!(ins[k].OpCode + " " + (ins[k].Operand ?? "")).Contains("MethodBase::Invoke")) continue;
                    // letztes Box System.Boolean davor: ldc.i4.0 + box
                    for (int j = k - 1; j > Math.Max(0, k - 12); j--)
                        if ((ins[j].OpCode + " " + (ins[j].Operand ?? "")).Contains("box System.Boolean"))
                        {
                            sawDeal = true;
                            if (ins[j - 1].OpCode.Code != Mono.Cecil.Cil.Code.Ldc_I4_0) return false;
                            break;
                        }
                }
                return sawDeal;
            };
            Ok(areaFalse(strike) && areaFalse(M("BladeStrike")), "Mjoelnir und Einherjar Blades treffen PoV weiter mit area=false (kein Flaechen-Mehrschaden)");
        }
        // Valheim-/Unity-Typen nicht als statische Felder der Plugin-Klasse (sonst bricht der Typ-Initialisierer offline ab)
        var cctor = pt.Methods.FirstOrDefault(x => x.Name == ".cctor");
        var unityStatics = cctor == null ? new List<string>() : cctor.Body.Instructions.Where(i => i.Operand != null && (i.Operand.ToString().Contains("<Character,") || i.Operand.ToString().Contains("ZDOID"))).Select(i => i.Operand.ToString()).ToList();
        Ok(unityStatics.Count == 0, "Typ-Initialisierer der Plugin-Klasse ohne Character/ZDOID (G22Rt)" + (unityStatics.Count > 0 ? " (" + string.Join(",", unityStatics) + ")" : ""));

        Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle)" : "FEHLER: " + bad + " von " + cases);
        return bad == 0 ? 0 : 1;
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void PureChecks()
    {
        try
        {
            Type v3 = Type.GetType("UnityEngine.Vector3, UnityEngine.CoreModule", true);
            Func<float, float, float, object> V = (x, y, z) => Activator.CreateInstance(v3, x, y, z);
            Func<object, float> X = o => (float)v3.GetField("x").GetValue(o);
            Func<object, float> Z = o => (float)v3.GetField("z").GetValue(o);
            var listT = typeof(List<>).MakeGenericType(v3);
            var pts = (IList)Activator.CreateInstance(listT);
            pts.Add(V(5, 0, 0)); pts.Add(V(1, 0, 0)); pts.Add(V(3, 0, 0)); pts.Add(V(1, 0, 0));
            var idx = (List<int>)Call("NearestIdx", pts, V(0, 0, 0), 3);
            Ok(idx.SequenceEqual(new[] { 1, 3, 2 }), "NearestIdx: naechste drei, bei Gleichstand nach Index (" + string.Join(",", idx) + ")");
            Ok(((List<int>)Call("NearestIdx", pts, V(0, 0, 0), 0)).Count == 0, "NearestIdx: 0 Ziele -> leer");
            object from = Call("PullFrom", V(0, 0, 0), V(3, 1, 4));
            // Deal stoesst in Richtung Ziel - pos; mit pos = PullFrom muss das zur Mitte zeigen
            float dx = 3 - X(from), dz = 4 - Z(from);
            Ok(dx < 0 && dz < 0 && Math.Abs(dx * 4 - dz * 3) < 0.001f, "PullFrom: Stoss zeigt zur Mitte");
            float f = (float)Call("DashPush", 5f, 1f, 0f);
            float back = (float)Call("DashMetres", f, 1f, 0f);
            Ok(Math.Abs(back - 5f) < 0.01f, "DashPush/DashMetres: 5 m hin und zurueck (Kraft " + f + ")");
            Ok((float)Call("DashPush", 5f, 1f, -0.2f) > f, "DashPush: schwere Ruestung braucht mehr Kraft fuer denselben Weg");
            Ok(Math.Abs((float)Call("DamnBurst", 1000f, 0.1f, 10000f) - 150f) < 0.01f, "DamnBurst: 1,5 x Fluchwert x Leben des Toten");
            Ok(Math.Abs((float)Call("DamnBurst", 1000f, 0.1f, 200f) - 50f) < 0.01f, "DamnBurst: hoechstens 25 % des eigenen Lebens");
            Ok((float)Call("IronfistFactor", true, 0.5f) == 1.5f && (float)Call("IronfistFactor", false, 0.5f) == 1f, "IronfistFactor: nur gegen Taumelnde");
            Ok(Math.Abs((float)Call("HealPerSecond", 200f, 0.12f, 4f) - 6f) < 0.001f && (float)Call("HealPerSecond", 200f, 0.12f, 0f) == 0f,
               "HealPerSecond: 12 % von 200 ueber 4 s = 6 je s");
            var sn = (string[])Call("StatNames", "AttrMight");
            Ok(sn.SequenceEqual(new[] { "AttrMight", "AttrStrength" }) && ((string[])Call("StatNames", "AttrDexterity")).SequenceEqual(new[] { "AttrDexterity", "AttrFinesse" }) &&
               ((string[])Call("StatNames", "MoveSpeedPct")).SequenceEqual(new[] { "MoveSpeedPct" }), "StatNames: alter und neuer Attributname in beide Richtungen, andere unveraendert");
            if (p.GetMethod("ImpactStep", S) != null) // 2.2.3: Afterburn am Einschlag, Sammelregel
            {
                var st = new[] { 0f, -1000f, -1000f, 0f };
                Func<float, float, object[]> Hit = (now, dmg) => { var a = new object[] { st, now, dmg, 0.1f, 0, 0f }; float dps = (float)Call("ImpactStep", a); return new object[] { dps, a[4], a[5] }; };
                var h0 = Hit(0f, 100f);
                Ok(Math.Abs((float)h0[0] - 10f) < 0.001f && (int)h0[1] == 1, "ImpactStep: erster Einschlag legt sofort eine Flaeche, 10 % von 100 je s");
                float inWindow = 0f;
                for (int k = 1; k <= 5; k++) inWindow += (float)Hit(k * 0.5f, 100f)[0];
                Ok(inWindow == 0f, "ImpactStep: weitere Einschlaege innerhalb von 3 s legen keine Flaeche (PoV addiert gleiche Flaechen nicht)");
                var h1 = Hit(3f, 100f);
                Ok(Math.Abs((float)h1[0] - 60f) < 0.001f && (int)h1[1] == 6 && Math.Abs((float)h1[2] - 600f) < 0.01f,
                   "ImpactStep: nach 3 s eine Flaeche aus allem Gesammelten (6 Einschlaege, 600 -> 60 je s)");
                // Brand je Schadenspunkt wie bei einem einzelnen Flaechentreffer: Summe(dps) x 3 s = 10 % x 3 s x Summe(Schaden)
                float dealt = 700f, burned = ((float)h0[0] + (float)h1[0]) * 3f;
                Ok(Math.Abs(burned - 0.3f * dealt) < 0.01f, "ImpactStep: je Schadenspunkt 0,1 x 3 s Brand, wie ein Flaechentreffer (" + burned + " aus " + dealt + ")");
                var late = Hit(10f, 50f);
                Ok(Math.Abs((float)late[0] - 5f) < 0.001f && (int)late[1] == 1, "ImpactStep: nach Pause neue Flaeche nur aus dem neuen Treffer");
                st = new[] { 0f, -1000f, -1000f, 0f };
                Hit(0f, 100f); Hit(1f, 100f);
                var stale = Hit(5f, 100f);
                Ok(Math.Abs((float)stale[0] - 10f) < 0.001f, "ImpactStep: Rest verfaellt nach 3 s ohne Treffer (kein Nachholen alter Treffer)");
                Ok((float)Call("ImpactStep", new object[] { st, 20f, 100f, 0f, 0, 0f }) == 0f && (float)Call("ImpactStep", new object[] { st, 20f, 0f, 0.1f, 0, 0f }) == 0f,
                   "ImpactStep: ohne Afterburn (burn 0) oder ohne Schaden nichts");
                if (p.GetMethod("ImpactCollect", S) != null) // 2.2.4: Mjoelnir Variante B (Schlag sammeln, Blitz legt die Flaeche)
                {
                    st = new[] { 0f, -1000f, -1000f, 0f };
                    Call("ImpactCollect", st, 0f, 100f);
                    Ok(st[0] == 100f && st[3] == 1f && st[1] == -1000f, "ImpactCollect: Schlag nur gesammelt, keine Flaeche");
                    var bolt = Hit(0.02f, 40f);
                    Ok(Math.Abs((float)bolt[0] - 14f) < 0.001f && (int)bolt[1] == 2 && Math.Abs((float)bolt[2] - 140f) < 0.01f,
                       "Schlag 100 + Blitz 40: eine Flaeche aus 140 (14 je s, Treffer 2)");
                    Ok(Math.Abs((float)bolt[0] * 3f - 0.3f * 140f) < 0.01f, "Schlag + Blitz: je Schadenspunkt 0,1 x 3 s Brand (Mjoelnir wie Blades: 0,85 x 1,4 x 1,3 = 1,547)");
                    Call("ImpactCollect", st, 1f, 100f);
                    var second = Hit(1.02f, 40f);
                    Ok((float)second[0] == 0f && st[0] == 140f, "Schlag + Blitz innerhalb von 3 s: gesammelt fuer die naechste Flaeche");
                    var third = Hit(3.1f, 40f);
                    Ok(Math.Abs((float)third[0] - 18f) < 0.001f && (int)third[1] == 3, "naechste Flaeche nach 3 s aus allem Gesammelten (100 + 40 + 40)");
                    st = new[] { 0f, -1000f, -1000f, 0f };
                    Call("ImpactCollect", st, 0f, 100f);
                    Call("ImpactCollect", st, 5f, 50f);
                    Ok(st[0] == 50f && st[3] == 1f, "ImpactCollect: alter Rest verfaellt nach 3 s ohne Treffer");
                }
            }
            var pad = (object[])Call("PadArgs", typeof(Gems22Test).GetMethod("Dummy"), new object[] { "x" });
            Ok(pad.Length == 3 && (string)pad[0] == "x" && (string)pad[1] == "wiki" && (bool)pad[2] == false, "PadArgs: fehlende Parameter am Ende mit Standardwert");
        }
        catch (Exception e)
        {
            Exception inner = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
            Ok(false, "reine Rechnungen: " + inner.GetType().Name + ": " + inner.Message);
        }
    }

    // s in einer Methode, deren Name name enthaelt (auch Lambdas/Closures in geschachtelten Typen)
    static bool HasIn(TypeDefinition t, string name, string s)
    {
        foreach (var m in t.Methods) if (m.Name.Contains(name) && Has(m, s)) return true;
        foreach (var n in t.NestedTypes) if (HasIn(n, name, s)) return true;
        return false;
    }

    static string PovTag(string pov)
    {
        if (pov.Contains("7.5.") || pov.Contains("pov750")) return "7.5.0"; // 2.4.4
        foreach (string v in new[] { "7.4.0", "7.3.0", "7.2.1", "7.2.0", "7.1.2", "7.1.1", "7.1.0", "7.0.3" }) if (pov.Contains(v)) return v; // 2.2.1: 7.2.x
        return "7.0.2 (live)";
    }

    // 2.4.0: der Treffer entsteht ab PoV 7.4.0 in GemHits.DealScaled (Deal ist nur Huelle); davor in Deal mit sieben Parametern
    static MethodDefinition DealBody(TypeDefinition hits)
    {
        if (hits == null) return null;
        return hits.Methods.FirstOrDefault(x => x.Name == "DealScaled" && x.Parameters.Count >= 7) ?? hits.Methods.FirstOrDefault(x => x.Name == "Deal" && x.Parameters.Count == 7);
    }

    public static void Dummy(string a, string b = "wiki", bool c = false) { }

    static bool Has(MethodDefinition m, string s)
    {
        if (m == null || !m.HasBody) return false;
        foreach (var i in m.Body.Instructions) if ((i.OpCode + " " + (i.Operand ?? "")).Contains(s)) return true;
        return false;
    }

    // a und danach (innerhalb von "within" Instruktionen, -1 = davor innerhalb 3) b
    static bool Seq(MethodDefinition m, string a, string b, int within)
    {
        if (m == null || !m.HasBody) return false;
        var ins = m.Body.Instructions.ToList();
        for (int k = 0; k < ins.Count; k++)
        {
            if (!(ins[k].OpCode + " " + (ins[k].Operand ?? "")).Contains(a)) continue;
            int lo = within < 0 ? Math.Max(0, k - 3) : k + 1, hi = within < 0 ? k : Math.Min(ins.Count, k + 1 + within);
            for (int j = lo; j < hi; j++) if ((ins[j].OpCode + " " + (ins[j].Operand ?? "")).Contains(b)) return true;
        }
        return false;
    }
}

// Offline-Pruefung 2.1.0 (Magic_Supremacy-Staebe verleihen Skill-Gems, Entscheidung des Nutzers "Alle wie Entwurf"):
// (1) Daten: 6 Anschluesse (a) an vorhandene PoV-Zauber, 10 eigene Gems (b), 16 verschiedene Waffen, Zeilen 9101-9110 frei in
//     PoVs Stat, keine Aura-Tags (Gem Rows 2.0), Damage-Tag nur mit Schadensarten, Texte mit {eitr} und {share} wie PoVs Cast,
//     Icons hex_/item_ im Plugin,
// (2) reine Funktionen: Zieh-Salve 1..5, Einzelschuss-Vorlagen, Untote, Skalierung, Item-Zeile wie PoVs StatText,
// (3) PoV-IL 7.0.2/7.0.3: alle Bausteine, die InitMs per Reflection nutzt (StaffSpells, Spell, SpellMark, AltAttacks, GemCatalog,
//     StatText, ItemGrants), PoVs Spell-Ids, Make = Klon des eigenen Angriffs, GrantedGems-Aufbau,
// (4) Einbau: InitMs beim Start, Patches (Make, FireProjectileBurst, Projectile.Setup, OnAttackTrigger, Character.Damage,
//     RPC_Damage), MsTick im Update, Jotunn nur in MsJotunn.
// Bauen: csc /target:exe /platform:x64 /r:<BepInEx.dll> /r:<Mono.Cecil.dll> MsTest.cs
// Aufruf: MsTest.exe <Plugin-DLL> <PoV-DLL> [<weitere PoV-DLL>] <Suchordner...>
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Mono.Cecil;
using Ci = Mono.Cecil.Cil;

public static class MsTest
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
    static object F(object o, string f) { return o.GetType().GetField(f, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(o); }

    // Magic_Supremacy-Prefabs laut Waffen-Dump 05.12.2026 (test\StaffDumpProbe.cs)
    static readonly string[] MsPrefabs =
    {
        "StaffMushroomcallerMushroom_DO", "StaffTotemcallerTotem_DO", "StaffTotemcallerBoomerang_DO", "StaffDeathcallerBlaster_DO",
        "StaffFrostcallerShotgun_DO", "BowFrostcallerIce_DO", "StaffFirecallerBlaster_DO", "StaffFirecallerRing_DO",
        "StaffStonecallerBurst_DO", "StaffLightcallerHeal_DO", "StaffLightcallerSphere_DO", "StaffWindcallerBuff_DO",
        "StaffStormcallerShocker_DO", "StaffStormcallerSphere_DO", "StaffBloodcallerHeal_DO", "StaffBloodcallerShotgun_DO"
    };

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string dll, List<string> povs)
    {
        Assembly pl = Assembly.LoadFrom(dll);
        p = pl.GetType(Plugin, true);
        Console.WriteLine("Plugin " + p.GetField("PluginVersion", S).GetValue(null) + ", " + dll);
        Ok(new Version((string)p.GetField("PluginVersion", S).GetValue(null)) >= new Version(2, 1, 0), "Version ab 2.1.0");

        // 1) Daten
        var joins = (string[][])p.GetField("MsJoins", S).GetValue(null);
        var gems = (Array)p.GetField("MsGems", S).GetValue(null);
        var prefabs = new HashSet<string>();
        foreach (string[] j in joins) prefabs.Add(j[0]);
        var rows = new HashSet<int>();
        var ids = new HashSet<string>();
        bool tagsOk = true, textOk = true, kindsOk = true;
        var kinds = new HashSet<int>();
        foreach (object g in gems)
        {
            prefabs.Add((string)F(g, "Prefab"));
            rows.Add((int)F(g, "Row"));
            ids.Add((string)F(g, "Id"));
            kinds.Add((int)F(g, "Kind"));
            long tags = (long)F(g, "Tags");
            int takes = (int)F(g, "Takes");
            string text = (string)F(g, "Text");
            if ((tags & 8388608L) != 0 || (tags & 512L) != 0 || (tags & 16777216L) == 0 || ((tags & 1L) != 0) != (takes != 0)) { tagsOk = false; Console.WriteLine("    Tags: " + F(g, "Id")); }
            if (!text.StartsWith("Your attack ") || !text.EndsWith(" Costs {eitr} of the weapon's eitr.") || (takes != 0) != text.Contains("{share}") && (int)F(g, "Kind") != 2)
            { textOk = false; Console.WriteLine("    Text: " + F(g, "Id")); }
            if (!((string)F(g, "Id")).StartsWith("senf-granted-")) kindsOk = false;
        }
        Ok(joins.Length == 6 && gems.Length == 10, "6 Anschluesse (a) und 10 eigene Gems (b)");
        bool allMs = prefabs.Count == 16;
        foreach (string m in MsPrefabs) if (!prefabs.Contains(m)) allMs = false;
        Ok(allMs, "alle 16 Magic_Supremacy-Waffen genau einmal (" + prefabs.Count + ")");
        bool rowsOk = rows.Count == 10;
        for (int r = 9101; r <= 9110; r++) if (!rows.Contains(r)) rowsOk = false;
        Ok(rowsOk && ids.Count == 10 && kinds.Count == 10 && kindsOk, "Zeilen 9101-9110, Ids senf-granted-*, 10 verschiedene Wirkungen");
        Ok(tagsOk, "Tags: Spell, kein Aura/BuffAura (Gem Rows 2.0), Damage genau dann, wenn der Gem Schadensarten nimmt");
        Ok(textOk, "Texte wie PoVs Cast: 'Your attack ...', {share} bei Schadens-Gems, 'Costs {eitr} of the weapon's eitr.'");
        var res = new HashSet<string>(pl.GetManifestResourceNames());
        bool icons = true;
        foreach (string id in ids) if (!res.Contains("icons.hex_" + id + ".png") || !res.Contains("icons.item_" + id + ".png")) { icons = false; Console.WriteLine("    Icon fehlt: " + id); }
        Ok(icons, "Icons hex_/item_ fuer alle 10 Gems eingebettet");
        string[] spellIds = { "spell-rime-volley", "spell-fracture", "spell-thunder-scatter", "spell-thunderfall", "spell-blood-ward" };
        var joinSpells = new HashSet<string>();
        foreach (string[] j in joins) joinSpells.Add(j[1]);
        Ok(joinSpells.SetEquals(spellIds) && joins[1][0] == "BowFrostcallerIce_DO" && joins[1][1] == "spell-rime-volley",
           "(a): Frostspike/Crystaldraw -> Rime Volley, Prime Monolith -> Fracture, Thundersurge -> Thunder Scatter, Tempest Eye -> Thunderfall, Sanguine Concord -> Blood Ward");

        // 2) reine Funktionen
        // 2.1.1: Einzelschuss liefert nur die Animation; Projektile, Streuung und Eitr bleiben die der Waffe (Spieltest 05.12.)
        Ok((string)Call("MsSingleShot", "StaffStonecallerBurst_DO") == "staff_fireball" && (string)Call("MsSingleShot", "StaffStormcallerShocker_DO") == "staff_lightningshot" &&
           Call("MsSingleShot", "BowFrostcallerIce_DO") == null && Call("MsSingleShot", "StaffFireball") == null && p.GetMethod("MsDrawShards", S) == null,
           "Einzelschuss nur fuer Prime Monolith (staff_fireball) und Thundersurge (staff_lightningshot), nur Animation; keine Zieh-Zahl mehr");
        // 2.1.3: staff_fireball laeuft nur als Kette (Animator staff_fireball0/1); ohne ObjectDB fester Wert 2, Blitz behaelt den eigenen
        bool chainOk;
        try { chainOk = (int)Call("MsChainOf", "staff_fireball", 0) == 2 && (int)Call("MsChainOf", "staff_lightningshot", 0) == 0 && (int)Call("MsChainOf", "staff_lightningshot", 1) == 1; }
        catch (Exception e) { chainOk = false; Console.WriteLine("    MsChainOf: " + (e.InnerException ?? e).Message); }
        Ok(chainOk, "Einzelschuss staff_fireball mit 2 Kettenstufen wie StaffFireball (sonst startet die Animation nicht), Blitz unveraendert");
        // 2.1.1: Treffer um Punkte in der Luft (Glut 1,1 m hoch, Radius 1,2; Rueckflug 1,2 m hoch, Radius 1,5); dy = Punkt ueber den Fuessen
        Func<float, float, float, float, float, float, bool> near = (dx, dz, dy, r, br, bh) => (bool)Call("MsNear", dx, dz, dy, r, br, bh);
        Ok(near(1.5f, 0f, 1.1f, 1.2f, 0.5f, 1.8f) && near(0f, 1.6f, 1.2f, 1.5f, 0.4f, 1.8f) && near(2.5f, 0f, 1.1f, 1.2f, 1.5f, 4f) &&
           !near(2.0f, 0f, 1.1f, 1.2f, 0.5f, 1.8f) && !near(0f, 0f, 4.5f, 1.2f, 0.5f, 1.8f) && !near(0f, 0f, -2f, 1.2f, 0.5f, 1.8f),
           "Glut/Rueckflug treffen bis Radius + Koerperradius waagerecht, in Koerperhoehe (2.1.0: nur ~0,5 m, Glut ohne Schaden)");
        HandCases();
        Ok((bool)Call("MsUndeadName", "Draugr_Elite", false) && (bool)Call("MsUndeadName", "Ghost", false) && (bool)Call("MsUndeadName", "Wolf", true) &&
           !(bool)Call("MsUndeadName", "Troll", false) && !(bool)Call("MsUndeadName", null, false), "Untote: Fraktion Undead oder Draugr/Skelett/Geist/Wraith/Charred");
        Ok(Math.Abs((float)Call("MsScale", 4f, 0.5f) - 6f) < 0.001f && Math.Abs((float)Call("MsScale", 4f, -5f) - 0.4f) < 0.001f, "Flaeche/Dauer: Basis x (1 + Support), mindestens 10 %");
        object spore = null;
        foreach (object g in gems) if ((string)F(g, "Id") == "senf-granted-spore-cap") spore = g;
        Ok((string)Call("MsGrantLine", spore) == "<link=\"grants-skill\">Grants skill</link>: <link=\"gem:senf-granted-spore-cap\">Spore Cap</link>",
           "Item-Zeile wie PoVs StatText (1950: Grants skill: Fireball)");
        LambdaCases();
        // Effekt-Prefabs: geprueft im Server-Dump 05.12. 12:12 (Vanilla, ohne Aoe/Projectile); keine MS- (_DO) oder Therzie-Namen (_TW)
        var vanillaFx = new HashSet<string> { "vfx_Poison", "vfx_blob_attack", "vfx_GoblinShield", "vfx_StaffShield", "vfx_ghost_death", "vfx_Wraith_death",
            "vfx_BombBlob_explode_poison", "vfx_blob_death", "vfx_Burning", "vfx_FireballHit", "vfx_Potion_health_medium", "vfx_HealthUpgrade" };
        Type fxt = p.GetNestedType("MsFxNames", S | BindingFlags.Public);
        bool fxOk = fxt != null && fxt.GetFields(S).Length == 6;
        if (fxt != null)
            foreach (FieldInfo f in fxt.GetFields(S))
                foreach (string n in (string[])f.GetValue(null))
                    if (!vanillaFx.Contains(n) || n.EndsWith("_DO") || n.EndsWith("_TW")) { fxOk = false; Console.WriteLine("    Effekt nicht freigegeben: " + f.Name + " " + n); }
        Ok(fxOk, "Sichteffekte nur aus der geprueften Vanilla-Liste (6 Listen, kein _DO/_TW)");

        // 3) PoV-IL
        foreach (string pov in povs)
        {
            ModuleDefinition m = ModuleDefinition.ReadModule(pov);
            string ver = Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(pov))));
            Console.WriteLine("PoV " + pov);
            TypeDefinition ss = m.GetType("PassiveTree.Gems.StaffSpells");
            TypeDefinition sp = ss != null ? Nested(ss, "Spell") : null;
            TypeDefinition mark = ss != null ? Nested(ss, "SpellMark") : null;
            TypeDefinition alt = m.GetType("PassiveTree.AltAttacks");
            TypeDefinition prov = alt != null ? Nested(alt, "Provider") : null;
            TypeDefinition cat = m.GetType("PassiveTree.Gems.GemCatalog");
            TypeDefinition st = m.GetType("PassiveTree.StatText");
            TypeDefinition ig = m.GetType("PassiveTree.Gems.ItemGrants");
            TypeDefinition stat = m.GetType("PassiveTree.Stat");
            Ok(ss != null && sp != null && mark != null && alt != null && prov != null && cat != null && st != null && ig != null && stat != null, ver + ": Typen vorhanden");
            if (ss == null || sp == null || mark == null || alt == null || prov == null || cat == null || st == null || ig == null) continue;
            Ok(HasFields(ss, "All", "byStaff", "byProvider", "Providers", "hitting") &&
               HasFields(sp, "Id", "Name", "Weapons", "Text", "Glyph", "Row", "Staves", "Takes", "Tags", "Chips", "Own", "Level", "Shape", "Theme", "Reach", "Def", "Provider") &&
               HasFields(mark, "Spell", "Level") && HasFields(prov, "Id", "Applies", "Make", "Name", "Primary", "Spell") &&
               HasFields(cat, "granted") && HasFields(st, "I", "A"), ver + ": Felder fuer Spell, SpellMark, Provider, GemCatalog.granted, StatText.I/A");
            Ok(HasMethod(ss, "OfAttack", 1) && HasMethod(ss, "MarkOf", 1) && HasMethod(ss, "LevelNow", 1) && HasMethod(ss, "Grow", 2) && HasMethod(ss, "HandNode", 1) &&
               HasMethod(ss, "Applies", 2) && (HasMethod(ss, "Make", 2, true) || HasMethod(ss, "Make", 3)) && HasMethod(ss, "EitrOf", 2) && HasMethod(ss, "CanTrigger", 4) && HasMethod(ss, "RunTriggered", 4) &&
               HasMethod(ss, "Triggered", 1) && HasMethod(alt, "Add", 1) && HasMethod(cat, "Name", 1) && HasMethod(cat, "Grant", 11) && HasMethod(cat, "Register", 2) &&
               HasMethod(st, "Flag", 1) && HasMethod(ig, "Register", 3), ver + ": Methoden StaffSpells/AltAttacks/GemCatalog/StatText/ItemGrants");
            bool makeOwn = false, hasVariant = false;
            foreach (MethodDefinition md in ss.Methods)
                if (md.Name == "Make" && md.Parameters.Count >= 2 && md.Parameters[0].ParameterType.Name == "Spell" &&
                    md.Parameters[md.Parameters.Count - 1].Name == "own" && md.ReturnType.Name == "Attack") makeOwn = true;
            foreach (FieldDefinition fd in prov.Fields) if (fd.Name == "Variant") hasVariant = true;
            Ok(makeOwn && (!hasVariant || HasMethod(ss, "Variant", 1)), ver + ": Make(Spell, ..., Attack own) fuer MsMakeMethod und den Prefix (ref Attack own)" +
               (hasVariant ? "; Provider.Variant -> StaffSpells.Variant(ItemData)" : ""));
            HashSet<string> cctor = Strings(ss, ".cctor");
            bool haveSpells = true;
            foreach (string id in spellIds) if (!cctor.Contains(id)) haveSpells = false;
            Ok(haveSpells, ver + ": PoV-Zauber Rime Volley, Fracture, Thunder Scatter, Thunderfall, Blood Ward vorhanden");
            bool free = true;
            foreach (FieldDefinition f in stat.Fields) if (f.HasConstant && Convert.ToInt32(f.Constant) >= 9101 && Convert.ToInt32(f.Constant) <= 9110) free = false;
            Ok(free, ver + ": Stat 9101-9110 in PoV frei");
            List<string> make = Body(ss, "Make");
            Ok(make.Contains("callvirt Attack::Clone") && make.Contains("call StaffSpells::Template") && make.Contains("ldstr eitr") && make.Contains("ldstr share"),
               ver + ": Make = Klon des eigenen Angriffs (sonst Template), Eitr x P(eitr), Schaden x P(share)");
            List<string> gg = BodyNested(ss, "<GrantedGems>", "MoveNext");
            Ok(gg.Contains("call ItemGrants::Register") && gg.Contains("call GemCatalog::Grant") && gg.Contains("stfld GemDef::ByRows") && gg.Contains("stfld GemDef::CostOf") &&
               gg.Contains("stfld GemDef::SpellCanRun") && gg.Contains("stfld GemDef::SpellRun") && gg.Contains("stfld GemDef::OnKinds") && gg.Contains("callvirt GemDef::PaidIn") &&
               gg.Contains("stfld GemDef::LevelRows") && gg.Contains("stfld GemDef::Leveled") && gg.Contains("stfld Spell::Def"),
               ver + ": GrantedGems baut den Def wie InitMs (Register, Grant, ByRows, CostOf, SpellCanRun/Run, OnKinds, PaidIn, LevelRows, Leveled, Def)");
            List<string> of = Body(m.GetType("PassiveTree.Gems.GemGrants"), "Of");
            Ok(of.Contains("call GemCatalog::get_Granted"), ver + ": GemGrants.Of sucht in GemCatalog.Granted (darum Def auch in granted)");
            // 2.1.1
            List<string> hand = Body(ss, "HandNode");
            int schemes = 0;
            foreach (string x in hand) if (x == "call GemPlayer::get_Scheme") schemes++;
            bool fallback = schemes == 1 && hand.Contains("call StaffSpells::NodeOf") && hand.IndexOf("call StaffSpells::NodeOf") < hand.IndexOf("call GemPlayer::get_Scheme");
            List<string> bodyBound = Body(ig, "NodeOf");
            bool boundToItem = !hand.Contains("call StaffSpells::NodeOf") && hand.Contains("call ItemGrants::NodeOf") &&
                               bodyBound.Contains("ldfld Scheme::ItemHands") && bodyBound.Contains("call ItemGrants::UidOf");
            Ok(fallback || boundToItem, ver + ": HandNode " + (fallback ? "= eigener Zauber (NodeOf), danach ein Rueckfall ueber GemPlayer.get_Scheme -> Hand-Sperre greift"
               : boundToItem ? "= ItemGrants.NodeOf(scheme, item): nur der Gem dieses Items (ItemHands/UidOf), keine Sperre noetig" : "unbekannt (" + schemes + "x get_Scheme)"));
            TypeDefinition blasts = m.GetType("PassiveTree.Blasts");
            bool grow = false;
            if (blasts != null) foreach (MethodDefinition md in blasts.Methods) if (md.Name == "Grow" && md.Parameters.Count == 2 && md.Parameters[0].ParameterType.Name == "Aoe" && md.Parameters[1].ParameterType.Name == "Single") grow = true;
            Ok(grow && Body(blasts, "Grow").Contains("stfld Aoe::m_radius") && Body(blasts, "Grow").Contains("callvirt Transform::set_localScale"),
               ver + ": Blasts.Grow(Aoe, Single) vergroessert Radius und Modelle (MsGrowPrefix laesst bei _DO nur den Radius)");
            Ok(HasMethod(alt, "OwnPrimary", 1) && HasMethod(alt, "MadeBy", 1) && HasMethod(ss, "OfAttack", 1),
               ver + ": AltAttacks.OwnPrimary/MadeBy und StaffSpells.OfAttack fuer Vorlage und Diagnose");
            // 2.1.2: Gem-Wahl-Diagnose liest diese PoV-Mitglieder per Reflection
            TypeDefinition gpT = m.GetType("PassiveTree.Gems.GemPlayer"), sch = m.GetType("PassiveTree.Gems.Scheme"), nodeT = m.GetType("PassiveTree.Gems.Node"),
                           giT = m.GetType("PassiveTree.Gems.GemInstance"), cellT = m.GetType("PassiveTree.Gems.Cell"), castT = m.GetType("PassiveTree.Gems.GemCast"),
                           techT = m.GetType("PassiveTree.Gems.GemTechniques"), sgT = m.GetType("PassiveTree.Gems.SpellGems"), defT = m.GetType("PassiveTree.Gems.GemDef");
            int uidOfs = 0;
            foreach (MethodDefinition md in ig.Methods) if (md.Name == "UidOf" && md.Parameters.Count == 1) uidOfs++;
            bool dgTypes = gpT != null && sch != null && nodeT != null && giT != null && cellT != null && castT != null && techT != null && sgT != null && defT != null;
            Ok(dgTypes && HasMethod(gpT, "get_Scheme", 0) && uidOfs == 2 && HasMethod(castT, "Triggered", 1) && HasMethod(techT, "ByHand", 1) && HasMethod(sgT, "Staff", 1) &&
               HasFields(sch, "Nodes") && HasFields(nodeT, "Gem", "Cell", "State", "Why") && HasFields(cellT, "Id") && HasFields(giT, "Def", "Iid") && HasFields(defT, "Id"),
               ver + ": PoV-Mitglieder der Gem-Wahl-Diagnose (Scheme.Nodes, Node.Gem/Cell/State/Why, UidOf x2, Triggered, ByHand, Staff)");
            List<string> srcs = Body(ig, "Sources");
            Ok(srcs.Contains("ldflda ItemData::m_gridPos") && srcs.Contains("ldfld Vector2i::y"),
               ver + ": ItemGrants.Sources verleiht nur aus der obersten Inventarreihe (m_gridPos.y == 0; Diagnose meldet die Reihe)");
        }

        // 4) Einbau
        HashSet<string> init = StringsPlugin(dll, "InitMs");
        Ok(init.Contains("Make") && init.Contains("FireProjectileBurst") && init.Contains("Setup") && init.Contains("OnAttackTrigger") && init.Contains("Damage") &&
           init.Contains("RPC_Damage") && init.Contains("MsMakePrefix") && init.Contains("MsSetupPostfix") &&
           init.Contains("MsTriggerPostfix") && init.Contains("MsDamagePrefix") && init.Contains("MsTakenPrefix"), "InitMs haengt alle Wirkungs-Patches an");
        Ok(init.Contains("HandNode") && init.Contains("MsHandNodeTranspiler") && init.Contains("Grow") && init.Contains("MsGrowPrefix") &&
           init.Contains("StartAttack") && init.Contains("MsDiagTryPostfix") && init.Contains("Start") && init.Contains("MsDiagStartPrefix") &&
           init.Contains("MsDiagStartPostfix") && init.Contains("MsDiagFirePrefix") && init.Contains("MsDiagFirePostfix") && !init.Contains("MsFirePrefix"),
           "2.1.1: Hand-Sperre, MS-Flaechen-Radius, Diagnose (Versuch/Start/Schuss) angehaengt; kein Zieh-Patch mehr");
        // Sperre gegen den 2.1.0-Fehler: unser Code setzt nie Attack.m_projectiles (PoV zaehlt Zusatz-Projektile, Anzeige muss passen)
        List<string> setters = Writers(dll, "m_projectiles");
        Ok(setters.Count == 0, "kein eigener Code setzt Attack.m_projectiles (" + (setters.Count == 0 ? "keiner" : string.Join(", ", setters.ToArray())) + ")");
        Ok(Callers(dll, "MsPrefabOfOwn").Contains("MsMakePrefix") && Callers(dll, "GetCurrentWeapon").IndexOf("MsMakePrefix") < 0,
           "Vorlage nach dem Original-Angriff der Waffe (MsPrefabOfOwn), nicht nach der Waffe in der Hand");
        Ok(Callers(dll, "MsPrefabOfProjectile").Contains("MsPrefabOfOwn"),
           "2.1.3: Waffe des Original-Angriffs zuerst ueber das MS-Geschoss (_DO), weil OwnPrimary im Spiel nicht passte (Autopilot)");
        HashSet<string> dgNames = StringsPlugin(dll, "MsDiagHandInit");
        bool dgAll = true;
        foreach (string n in new[] { "Scheme", "UidOf", "Triggered", "ByHand", "Staff", "Nodes", "ItemHands", "Gem", "Cell", "State", "Why", "Id", "Def", "Iid" })
            if (!dgNames.Contains(n)) { dgAll = false; Console.WriteLine("    MsDiagHandInit ohne " + n); }
        Ok(dgAll && Callers(dll, "MsDiagHand").Contains("MsDiagTryPostfix") && Callers(dll, "MsDiagIsStaff").Contains("MsDiagTryPostfix"),
           "2.1.2: Gem-Wahl je Linksklick (MsDiagHand aus MsDiagTryPostfix, Namen wie in PoV)");
        Ok(Callers(dll, "InitMs").Contains("Awake") && Callers(dll, "MsTick").Contains("Update"), "InitMs beim Start, MsTick im Update");
        Ok(!StringsPlugin(dll, "InitMs").Contains("Jotunn") && Callers(dll, "AddStatusEffect").Contains("Add"), "Jotunn nur in MsJotunn (Offline-Tests laden Jotunn nie)");

        Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle)" : bad + " von " + cases + " FALSCH");
        return bad == 0 ? 0 : 1;
    }

    static TypeDefinition Nested(TypeDefinition t, string name)
    {
        foreach (TypeDefinition n in t.NestedTypes) if (n.Name == name) return n;
        return null;
    }

    static bool HasFields(TypeDefinition t, params string[] names)
    {
        var have = new HashSet<string>();
        foreach (FieldDefinition f in t.Fields) have.Add(f.Name);
        foreach (string n in names) if (!have.Contains(n)) { Console.WriteLine("    fehlt " + t.Name + "." + n); return false; }
        return true;
    }

    static bool HasMethod(TypeDefinition t, string name, int args, bool quiet = false)
    {
        foreach (MethodDefinition m in t.Methods) if (m.Name == name && m.Parameters.Count == args) return true;
        if (!quiet) Console.WriteLine("    fehlt " + t.Name + "." + name + "/" + args);
        return false;
    }

    // Stellvertreter fuer die typbasierte Lambda-Zuordnung (PoV 7.0.2 Make(Spell, Attack) / 7.0.3 Make(Spell, ItemData, Attack))
    public sealed class StubSpell { public string Id = "sp"; }
    public sealed class StubAttack { public string Tag; }
    public static StubAttack Make2(StubSpell sp, StubAttack own) { return new StubAttack { Tag = sp.Id + "|" + own.Tag }; }
    public static StubAttack Make3(StubSpell sp, string it, StubAttack own) { return new StubAttack { Tag = sp.Id + "|" + it + "|" + own.Tag }; }
    public static bool Applies(string it, StubSpell sp) { return it == "staff" && sp.Id == "sp"; }
    public static float EitrOf(StubSpell sp, Version n) { return n.Major * 10f; }

    static void LambdaCases()
    {
        FieldInfo tSpell = p.GetField("tSpell", S);
        MethodInfo lam = p.GetMethod("Lambda", S);
        object old = tSpell.GetValue(null);
        tSpell.SetValue(null, typeof(StubSpell));
        try
        {
            var sp = new StubSpell();
            var own = new StubAttack { Tag = "own" };
            var m2 = (Func<string, StubAttack, StubAttack>)lam.Invoke(null, new object[] { typeof(Func<string, StubAttack, StubAttack>), typeof(MsTest).GetMethod("Make2"), sp, 2 });
            var m3 = (Func<string, StubAttack, StubAttack>)lam.Invoke(null, new object[] { typeof(Func<string, StubAttack, StubAttack>), typeof(MsTest).GetMethod("Make3"), sp, 2 });
            var ap = (Func<string, int, bool>)lam.Invoke(null, new object[] { typeof(Func<string, int, bool>), typeof(MsTest).GetMethod("Applies"), sp, 1 });
            var eo = (Func<Version, float>)lam.Invoke(null, new object[] { typeof(Func<Version, float>), typeof(MsTest).GetMethod("EitrOf"), sp, 0 });
            Ok(m2("staff", own).Tag == "sp|own" && m3("staff", own).Tag == "sp|staff|own",
               "Provider.Make: (Item, Angriff) -> Make(Spell, Angriff) unter 7.0.2 und Make(Spell, Item, Angriff) unter 7.0.3");
            Ok(ap("staff", 7) && !ap("bow", 7) && eo(new Version(3, 0)) == 30f, "Provider.Applies (Item, Werte) -> Applies(Item, Spell); CostOf (Knoten) -> EitrOf(Spell, Knoten)");
        }
        finally { tSpell.SetValue(null, old); }
    }

    static string Short(object operand)
    {
        var mr = operand as MemberReference;
        if (mr == null) return operand != null ? operand.ToString() : "";
        return (mr.DeclaringType != null ? mr.DeclaringType.Name + "::" : "") + mr.Name;
    }

    static List<string> Body(TypeDefinition t, string method)
    {
        var s = new List<string>();
        if (t == null) return s;
        foreach (MethodDefinition m in t.Methods)
            if (m.Name == method && m.HasBody)
                foreach (Ci.Instruction ins in m.Body.Instructions) s.Add(ins.OpCode.Name + " " + Short(ins.Operand));
        return s;
    }

    static List<string> BodyNested(TypeDefinition t, string prefix, string method)
    {
        var s = new List<string>();
        foreach (TypeDefinition n in t.NestedTypes) if (n.Name.StartsWith(prefix)) s.AddRange(Body(n, method));
        return s;
    }

    static HashSet<string> Strings(TypeDefinition t, string method)
    {
        var s = new HashSet<string>();
        foreach (MethodDefinition m in t.Methods)
            if (m.Name == method && m.HasBody)
                foreach (Ci.Instruction ins in m.Body.Instructions) if (ins.Operand is string) s.Add((string)ins.Operand);
        return s;
    }

    static HashSet<string> StringsPlugin(string dll, string method)
    {
        var s = new HashSet<string>();
        foreach (TypeDefinition t in ModuleDefinition.ReadModule(dll).GetTypes())
            foreach (MethodDefinition m in t.Methods)
                if ((m.Name == method || m.Name.StartsWith("<" + method + ">")) && m.HasBody)
                    foreach (Ci.Instruction ins in m.Body.Instructions)
                    {
                        if (ins.Operand is string) s.Add((string)ins.Operand);
                        var mr = ins.Operand as MemberReference;
                        if (mr != null) { s.Add(mr.Name); if (mr.DeclaringType != null && mr.DeclaringType.Namespace.StartsWith("Jotunn")) s.Add("Jotunn"); }
                    }
        return s;
    }

    static List<string> Writers(string dll, string field)
    {
        var s = new List<string>();
        foreach (TypeDefinition t in ModuleDefinition.ReadModule(dll).GetTypes())
            foreach (MethodDefinition m in t.Methods)
                if (m.HasBody)
                    foreach (Ci.Instruction ins in m.Body.Instructions)
                    {
                        var fr = ins.Operand as FieldReference;
                        if (fr != null && fr.Name == field && ins.OpCode.Code == Ci.Code.Stfld && !s.Contains(m.Name)) s.Add(t.Name + "." + m.Name);
                    }
        return s;
    }

    // Hand-Sperre (nur PoV-7.0.2-Aufbau): StaffSpells.NodeOf(item, spell), danach genau ein GemPlayer.get_Scheme() -> ldnull.
    // PoV 7.0.3 (ItemGrants.NodeOf(scheme, item, filter), an das Item gebunden) bleibt unveraendert; fremde Muster auch.
    static void HandCases()
    {
        // Typnamen muessen exakt stimmen (MsHandRewrite vergleicht DeclaringType.Name): eigene Assembly je Stub
        Func<string, string, int, MethodInfo> mk = (type, name, args) =>
        {
            var a2 = System.AppDomain.CurrentDomain.DefineDynamicAssembly(new AssemblyName("Stub" + type + name + args), System.Reflection.Emit.AssemblyBuilderAccess.Run);
            var tb = a2.DefineDynamicModule("m").DefineType(type, System.Reflection.TypeAttributes.Public);
            var ps = new Type[args];
            for (int i = 0; i < args; i++) ps[i] = typeof(object);
            var md = tb.DefineMethod(name, System.Reflection.MethodAttributes.Public | System.Reflection.MethodAttributes.Static, typeof(object), ps);
            var il = md.GetILGenerator(); il.Emit(System.Reflection.Emit.OpCodes.Ldnull); il.Emit(System.Reflection.Emit.OpCodes.Ret);
            return tb.CreateType().GetMethod(name);
        };
        MethodInfo scheme = mk("GemPlayer", "get_Scheme", 0), ownNode = mk("StaffSpells", "NodeOf", 2), bound = mk("ItemGrants", "NodeOf", 3), other = mk("Other", "get_Scheme", 0);
        MethodInfo rw = p.GetMethod("MsHandRewrite", S);
        FieldInfo sites = p.GetField("msHandSites", S);
        Func<MethodInfo[], object[]> run = calls =>
        {
            sites.SetValue(null, 0);
            var list = new List<HarmonyLib.CodeInstruction>();
            list.Add(new HarmonyLib.CodeInstruction(System.Reflection.Emit.OpCodes.Ldarg_0));
            foreach (MethodInfo c in calls)
            {
                var ci = new HarmonyLib.CodeInstruction(System.Reflection.Emit.OpCodes.Call, c);
                ci.labels.Add(new System.Reflection.Emit.Label());
                list.Add(ci);
            }
            list.Add(new HarmonyLib.CodeInstruction(System.Reflection.Emit.OpCodes.Ret));
            var args = new object[] { list, null };
            var res = (List<HarmonyLib.CodeInstruction>)rw.Invoke(null, args);
            return new object[] { res, args[1], sites.GetValue(null) };
        };
        System.Reflection.Emit.OpCode call = System.Reflection.Emit.OpCodes.Call, ldnull = System.Reflection.Emit.OpCodes.Ldnull;
        object[] v702 = run(new[] { ownNode, scheme });
        var l702 = (List<HarmonyLib.CodeInstruction>)v702[0];
        Ok(v702[1] == null && (int)v702[2] == 1 && l702[1].opcode == call && l702[2].opcode == ldnull && l702[2].labels.Count == 1,
           "Hand-Sperre 7.0.2: eigener Zauber bleibt, Rueckfall GemPlayer.get_Scheme() -> ldnull (Label bleibt)");
        object[] v703 = run(new[] { scheme, bound });
        var l703 = (List<HarmonyLib.CodeInstruction>)v703[0];
        Ok((int)v703[2] == 2 && l703[1].opcode == call && l703[2].opcode == call,
           "Hand-Sperre 7.0.3: HandNode = ItemGrants.NodeOf(scheme, item) bleibt unveraendert (PoV bindet selbst ans Item)");
        object[] two = run(new[] { ownNode, scheme, scheme });
        object[] rev = run(new[] { scheme, ownNode });
        object[] none = run(new[] { ownNode, other });
        Ok(two[1] != null && (int)two[2] == 0 && ((List<HarmonyLib.CodeInstruction>)two[0])[2].opcode == call &&
           rev[1] != null && ((List<HarmonyLib.CodeInstruction>)rev[0])[1].opcode == call &&
           none[1] != null && ((List<HarmonyLib.CodeInstruction>)none[0])[2].opcode == call,
           "Hand-Sperre: doppeltes, vertauschtes oder fremdes Muster bleibt unveraendert (mit Grund)");
    }

    static List<string> Callers(string dll, string method)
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

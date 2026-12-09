// Offline-Pruefung 2.0.7 (Schleiffenster + ein Uncut Gem):
// (1) CutPick: Seiten enthalten jede Kachel genau einmal in PoVs Reihenfolge, keine Seite ist hoeher als das Raster, Abschnittskoepfe
//     stehen am Anfang und wiederholen sich auf Folgeseiten; Filter Art/Element.
// (2) Uncut Gem: oeffnet die Rollen, die PoVs drei Rohsteine zusammen oeffnen (Trigger, Effect, Support, Aura, Technique; nie Gift),
//     Gewicht = Summe der alten Sorten ("Same total"), alte Sorten erkannt.
// (5) 2.0.8: Fensterebene knapp ueber Valheims Chat und dem Clans-Chat-Panel (CoverOrder, IL CwOpen -> CwCoverChat, PoV Fill
//     setzt canvas.sortingOrder, Clans: eigenes Canvas, bei offenem Inventar sichtbar).
// (3) PoV-Logik unveraendert (IL, PoV 7.0.2 und optional 7.0.3): PoV schneidet mit GemCut.Cut(blank, def) und schliesst bei null,
//     hebt mit GemCut.Raise(blank, rr) und schliesst bei null, zeigt RaisableFor(..).Take(4), Kandidaten = !Hidden && Opens.
//     Unser Fenster: Kandidaten aus PoVs Liste "cuts", Schneiden/Heben ueber genau diese Methoden mit PoVs Feld "blank", Take 4.
// (8) 2.0.9: Tastensperre im Suchfeld: gesperrte/freie Tasten, unsere Bindung (IL), Ziele in Valheim/BepInEx/PoV, Ursache
//     AdventureBackpacks (Rucksack-Taste "I", Texteingabe nur TextInput.IsVisible).
// (9) 2.0.9: SeneaLs Item-Tooltip und Slot: Signaturen in SeneaL-UI.dll, unsere Bindung per Name, Ebene ueber dem Fenster.
// (10) 2.0.10: wirkende Werte im Tooltip: Zusammenfuehren der Texte (NowText.Merge), eine Quelle der Wahrheit im IL (nur FxNow liest
//     Effektwerte, Puls und Tooltip rufen AuraNow/ZoneNow/FxNow), PoVs Formel in GemAuras.Strength und Pulse (7.0.2/7.0.3).
// (11) 2.0.11: unsere Zeile heisst "Compatible supports (n)" (Schluessel gem.prop.compatible-supports), kein alter Text im Plugin,
//     PoVs eigene "Supported by"-Zeile (gem.ui.supported) bleibt PoVs; kein PoV/Sprachdatei kennt unseren Schluessel.
// (12) 2.3.1: Typ-Reiter (jeder Gem in genau einem Typ, aus PoVs Rolle/IsCurse/Tag Minion), Filter-Chips Element/Waffe/Art (UND,
//     jeder weitere engt ein, 'Clear filters'), Suche ueber Typ, Tags, Waffen und Text (PoVs HayOf + CutPick.Extra), Platz in der
//     Filter-Spalte; unser IL und die PoV-Merkmale je PoV-Fassung (GemGrants.Kinds, Subjects.OfKind, SpellGems.MayCast, HayOf).
// Bauen: csc /target:exe /platform:x64 /r:<Mono.Cecil.dll> CutWindowTest.cs
// Aufruf: CutWindowTest.exe <Plugin-DLL> <PoV-7.0.2-DLL> [<PoV-7.0.3-DLL>] <Suchordner...>
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;

public static class CutWindowTest
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static int bad, cases;

    static int Main(string[] args)
    {
        string plugin = args[0], pov2 = args[1], pov3 = null;
        int k = 2;
        if (args.Length > 2 && args[2].EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) { pov3 = args[2]; k = 3; }
        for (int i = k; i < args.Length; i++) dirs.Add(args[i]);
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        Assembly asm = Assembly.LoadFrom(plugin);
        Type pick = asm.GetType("Senfdeckel.PoVGemLevels.CutPick", true);
        Type p = asm.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin", true);

        // (1) Seiten
        MethodInfo pag = pick.GetMethod("Paginate", S);
        Type rowT = pick.GetNestedType("Row", BindingFlags.NonPublic | BindingFlags.Public);
        int cols = (int)pick.GetField("Cols", S).GetValue(null);
        float cellH = (float)pick.GetField("CellH", S).GetValue(null), headH = (float)pick.GetField("HeadH", S).GetValue(null), pageH = (float)pick.GetField("PageH", S).GetValue(null);
        Ok(cols == 7 && pageH == 4 * cellH, "Raster 7 x 4 (" + cols + ", " + pageH + ")");
        foreach (int n in new[] { 0, 1, 7, 27, 28, 29, 61, 250 })
        {
            var sec = new List<List<int>> { Enumerable.Range(0, n).ToList() };
            var pages = (IList)pag.Invoke(null, new object[] { new List<string> { null }, sec, pageH });
            var seen = new List<int>();
            bool heightOk = true;
            foreach (IList page in pages)
            {
                float h = 0f;
                foreach (object r in page)
                {
                    bool head = (bool)rowT.GetField("Head").GetValue(r);
                    h += head ? headH : cellH;
                    if (!head) { int st = (int)rowT.GetField("Start").GetValue(r), c = (int)rowT.GetField("Count").GetValue(r); for (int j = 0; j < c; j++) seen.Add(sec[0][st + j]); }
                }
                if (h > pageH + 0.01f) heightOk = false;
            }
            int expectPages = Math.Max(1, (n + 27) / 28);
            Ok(seen.SequenceEqual(sec[0]) && heightOk && pages.Count == expectPages, n + " Gems: " + pages.Count + " Seite(n), jede Kachel genau einmal in Reihenfolge, Hoehe ok");
        }
        {
            var heads = new List<string> { "For Comet", null, "For Fireball", "Leer" };
            var secs = new List<List<int>> { Enumerable.Range(0, 9).ToList(), Enumerable.Range(100, 3).ToList(), Enumerable.Range(200, 30).ToList(), new List<int>() };
            var pages = (IList)pag.Invoke(null, new object[] { heads, secs, pageH });
            var seen = new List<int>();
            bool heightOk = true, headFirst = true;
            var headsSeen = new List<int>();
            foreach (IList page in pages)
            {
                float h = 0f;
                int lastSec = -1;
                foreach (object r in page)
                {
                    bool head = (bool)rowT.GetField("Head").GetValue(r);
                    int s = (int)rowT.GetField("Section").GetValue(r);
                    h += head ? headH : cellH;
                    if (head) { headsSeen.Add(s); lastSec = s; continue; }
                    if (heads[s] != null && lastSec != s) headFirst = false;
                    lastSec = s;
                    int st = (int)rowT.GetField("Start").GetValue(r), c = (int)rowT.GetField("Count").GetValue(r);
                    for (int j = 0; j < c; j++) seen.Add(secs[s][st + j]);
                }
                if (h > pageH + 0.01f) heightOk = false;
            }
            var all = secs[0].Concat(secs[1]).Concat(secs[2]).ToList();
            Ok(seen.SequenceEqual(all) && heightOk && headFirst && !headsSeen.Contains(3), "Abschnitte (Suitable): " + pages.Count + " Seiten, Koepfe vor ihren Kacheln, leerer Abschnitt ohne Kopf");
            Ok(headsSeen.Count(x => x == 2) >= 2, "Kopf 'For Fireball' wiederholt sich auf der Folgeseite (" + headsSeen.Count(x => x == 2) + "x)");
        }
        MethodInfo pass = pick.GetMethod("Pass", S), elems = pick.GetMethod("ElemsOf", S);
        int fireCold = (int)elems.Invoke(null, new object[] { 2048L | 4096L | 1L });
        Ok(fireCold == 0x6, "ElemsOf Feuer+Kaelte (+Damage) = Bits 1,2 (" + fireCold + ")");
        // 2.3.1: Pass(type, elems, weapons, kinds, tab, selE, selW, selK); Typ 0, Feuer+Kaelte
        Ok((bool)pass.Invoke(null, new object[] { 0, fireCold, 0, 0, -1, 0, 0, 0 }) && (bool)pass.Invoke(null, new object[] { 0, fireCold, 0, 0, 0, 0x2, 0, 0 }) &&
           !(bool)pass.Invoke(null, new object[] { 0, fireCold, 0, 0, 1, 0, 0, 0 }) && !(bool)pass.Invoke(null, new object[] { 0, fireCold, 0, 0, -1, 0x1, 0, 0 }), "Filter Typ UND Element");

        // (2) Uncut Gem
        MethodInfo opens = p.GetMethod("AllOpensRole", S), merged = p.GetMethod("MergedWeight", S), isOld = p.GetMethod("IsOldUncut", S), isAny = p.GetMethod("IsAnyUncut", S);
        var roles = Enumerable.Range(0, 6).Where(r => (bool)opens.Invoke(null, new object[] { r })).ToList();
        // PoV 7.0.2 GemItems.Opens: Trigger -> 0, Support -> 2, Effect -> 1/3/4 (IL unten geprueft)
        Ok(roles.SequenceEqual(new[] { 0, 1, 2, 3, 4 }), "Uncut Gem oeffnet Rollen " + string.Join(",", roles) + " (Vereinigung von PoVs Rohsteinen, nie Gift)");
        float w = (float)merged.Invoke(null, new object[] { new List<float> { 130f, 100f, 60f, 130f, -5f } });
        Ok(Math.Abs(w - 420f) < 0.001f, "Gewicht = Summe der alten Sorten (" + w + ")");
        Ok((bool)isOld.Invoke(null, new object[] { "PT_GemUncutSupport" }) && (bool)isOld.Invoke(null, new object[] { "PT_GemUncutAura" }) &&
           !(bool)isOld.Invoke(null, new object[] { "PT_GemUncutAll" }) && (bool)isAny.Invoke(null, new object[] { "PT_GemUncutAll" }) &&
           !(bool)isAny.Invoke(null, new object[] { "Ruby" }), "alte Sorten und Uncut Gem erkannt");

        // (4) Supports an PoV-7-Spells/Techniken (Nachtrag 05.12.): Regel je SupportKind (Reihenfolge wie im Plugin)
        MethodInfo fits = p.GetMethod("EffectSupportFits", S);
        string[] kinds = { "Effect", "Reach", "Linger", "Hymn", "HairTrigger", "TwinEcho", "NarrowFocus", "KeenFacet", "FrostInfusion", "StormInfusion", "Afterburn" };
        var onSkills = new List<string>();
        bool effAll = true;
        for (int kk = 4; kk < kinds.Length; kk++)
        {
            if (!(bool)fits.Invoke(null, new object[] { kk, 1 })) effAll = false;
            if ((bool)fits.Invoke(null, new object[] { kk, 4 }) && (bool)fits.Invoke(null, new object[] { kk, 5 })) onSkills.Add(kinds[kk]);
            if ((bool)fits.Invoke(null, new object[] { kk, 0 }) || (bool)fits.Invoke(null, new object[] { kk, 3 })) effAll = false;
        }
        Ok(effAll && string.Join(",", onSkills) == "NarrowFocus,KeenFacet,FrostInfusion,StormInfusion,Afterburn",
           "Effekt-Supports: alle an Effekten, an Techniken/Gifts nur " + string.Join(", ", onSkills) + " (Hair Trigger/Twin Echo nur beim Ausloesen)");

        // (5) 2.0.8: Fensterebene ueber Chat-Panels (Clans: eigenes Canvas mit Sortierung 900, PoVs Fenster 630)
        MethodInfo cover = pick.GetMethod("CoverOrder", S);
        Func<int, int[], int> co = (own, o) => (int)cover.Invoke(null, new object[] { own, new List<int>(o) });
        Ok(co(630, new[] { 900 }) == 901 && co(630, new[] { 0, 100 }) == 630 && co(630, new int[0]) == 630 && co(950, new[] { 900 }) == 950 &&
           co(630, new[] { 32767 }) == 32767 && co(630, new[] { 900, 1200 }) == 1201,
           "Fensterebene: knapp ueber dem hoechsten Chat-Canvas (630 unter 900 -> 901), nie tiefer als PoV, hoechstens 32767");

        // (6) 2.0.8: Swift Steel / Swift Fury tragen ihren Wirkwert unter "speed" (PoV: rankFree) und markieren ihn als Grows
        Ok(GrowsOf(p, "Auras", "senf-haste-aura").Contains("speed") && GrowsOf(p, "Effects", "senf-swift-fury").Contains("speed") &&
           !GrowsOf(p, "Effects", "senf-swift-fury").Contains("duration") && !GrowsOf(p, "Effects", "senf-swift-fury").Contains("cooldown"),
           "Swift Steel und Swift Fury: 'speed' waechst mit dem Rang (Grows), Dauer und Ruhe bleiben fest");

        // (3) IL: PoV
        PovPaths("7.0.2", pov2, true);
        if (pov3 != null) PovPaths("7.0.3", pov3, false);
        Ours(plugin);
        string clans = Environment.GetEnvironmentVariable("PGE_CLANS_DLL") ?? @"C:\Valheim\client-pov7\BepInEx\plugins\MidnightMods-Clans\Clans.dll";
        if (File.Exists(clans)) ClansPanel(clans); else Console.WriteLine("  (Clans.dll nicht gefunden, Clans-Pruefung uebersprungen)");

        // (7) 2.0.8: SeneaL-Optik. Zuordnung vollstaendig, Namen gibt es in SeneaL API, keine Bau-Abhaengigkeit
        Type skin = asm.GetType("Senfdeckel.PoVGemLevels.CutSkin", true);
        Type el = skin.GetNestedType("El", BindingFlags.NonPublic | BindingFlags.Public);
        var parts = new List<string>((string[])skin.GetField("Parts", S).GetValue(null));
        bool mapOk = true;
        foreach (object e in Enum.GetValues(el))
        {
            string part = (string)skin.GetMethod("PartOf", S).Invoke(null, new[] { e }), hover = (string)skin.GetMethod("HoverOf", S).Invoke(null, new[] { e });
            if (!parts.Contains(part) || (hover != null && !parts.Contains(hover))) mapOk = false;
        }
        var fonts = new List<string>((string[])skin.GetField("Fonts", S).GetValue(null)); var colors = new List<string>((string[])skin.GetField("Colors", S).GetValue(null));
        for (int kind = 0; kind < 4; kind++)
            if (!fonts.Contains((string)skin.GetMethod("FontOf", S).Invoke(null, new object[] { kind })) || !colors.Contains((string)skin.GetMethod("ColorOf", S).Invoke(null, new object[] { kind }))) mapOk = false;
        Ok(mapOk, "SeneaL-Optik: jedes Element hat Teil/Hover aus der Liste, jede PoV-Textart Schrift und Farbe");
        string sn = Environment.GetEnvironmentVariable("PGE_SENEAL_API") ?? @"C:\Valheim\client-pov7\BepInEx\plugins\seneaL-SeneaL_API\SeneaL-API\SeneaL-API.dll";
        if (File.Exists(sn)) SeneaLNames(sn, parts, fonts, colors); else Console.WriteLine("  (SeneaL-API.dll nicht gefunden, Namenspruefung uebersprungen)");
        SkinIl(plugin);

        // (8) 2.0.9: Tastensperre im Suchfeld (Ursache: AdventureBackpacks "Open Backpack = I" + "Close Inventory")
        Type keys = asm.GetType("Senfdeckel.PoVGemLevels.CutKeys", true);
        MethodInfo passes = keys.GetMethod("Passes", S);
        Func<int, bool> ps = kc => (bool)passes.Invoke(null, new object[] { kc });
        // KeyCode: Esc 27, Tab 9, Return 13, Space 32, Alpha1..8 49..56, a..z 97..122, Shift 303/304, Strg 305/306, Alt 307/308, AltGr 313, Mouse0..6 323..329
        var blocked = new List<int> { 9, 13, 32 }; for (int c = 49; c <= 56; c++) blocked.Add(c); for (int c = 97; c <= 122; c++) blocked.Add(c);
        blocked.AddRange(new[] { 96, 127, 277, 278, 279, 280, 281, 282, 283 }); // BackQuote, Delete, Insert, Home, End, PageUp, PageDown, F1, F2
        var kept = new List<int> { 27, 303, 304, 305, 306, 307, 308, 313, 323, 324, 327, 329 };
        Ok(blocked.All(kc => !ps(kc)) && kept.All(ps),
           "Tippen: alle Buchstaben, Ziffern, Tab, Enter, Leertaste, Entf, Pos1, F-Tasten gesperrt; Esc, Umschalt/Strg/Alt/AltGr und Maustasten bleiben");
        KeysIl(plugin);
        string mg = dirs.FirstOrDefault(d => File.Exists(Path.Combine(d, "assembly_valheim.dll")));
        string bx = dirs.FirstOrDefault(d => File.Exists(Path.Combine(d, "BepInEx.dll")));
        if (mg != null && bx != null) KeyTargets(mg, bx, pov2, pov3); else Console.WriteLine("  (Valheim/BepInEx nicht in den Suchordnern, Zielpruefung uebersprungen)");
        string ab = Environment.GetEnvironmentVariable("PGE_AB_DLL") ?? @"C:\Valheim\client-pov7\BepInEx\plugins\Vapok-AdventureBackpacks\AdventureBackpacks.dll";
        if (File.Exists(ab)) Backpacks(ab); else Console.WriteLine("  (AdventureBackpacks.dll nicht gefunden, Ursachen-Pruefung uebersprungen)");

        // (9) 2.0.9: SeneaLs Item-Tooltip und Slot (nur Reflection)
        string ui = Environment.GetEnvironmentVariable("PGE_SENEAL_UI") ?? @"C:\Valheim\client-pov7\BepInEx\plugins\seneaL-SeneaL_UI\SeneaL-UI\SeneaL-UI.dll";
        if (File.Exists(ui)) SeneaLUi(ui); else Console.WriteLine("  (SeneaL-UI.dll nicht gefunden, SeneaL-Tooltip-Pruefung uebersprungen)");
        TipIl(plugin);

        // (10) 2.0.10: wirkende Werte im Tooltip ("(now X)"), eine Quelle der Wahrheit fuer Wirkung und Anzeige
        Type nt = asm.GetType("Senfdeckel.PoVGemLevels.NowText", true);
        MethodInfo merge = nt.GetMethod("Merge", S);
        Func<string, string, string> mrg = (a, b) => (string)merge.Invoke(null, new object[] { a, b });
        const string G = " <color=#8fe08f>(now ";
        Ok(mrg("have <color=#e8c06a>10%</color> increased attack speed", "have <color=#e8c06a>13.2%</color> increased attack speed") ==
           "have <color=#e8c06a>10%</color>" + G + "13.2%)</color> increased attack speed",
           "Tooltip-Text: '10%' -> '10% (now 13.2%)' hinter %/</color>, Farbcodes mit Ziffern bleiben unberuehrt");
        Ok(mrg("within <color=#e8c06a>12</color> m have 5", "within <color=#e8c06a>14.4</color> m have 5") ==
           "within <color=#e8c06a>12</color> m" + G + "14.4 m)</color> have 5" &&
           mrg("lasts 6 s and 50%", "lasts 6 s and 65%") == "lasts 6 s and 50%" + G + "65%)</color>",
           "Tooltip-Text: Einheit m/s und % am Ende kommen mit, gleiche Zahlen bleiben ohne Zusatz");
        Ok(mrg("a 10 b", "a 10 b") == "a 10 b" && mrg("a 10 b", "a 10 c") == null && mrg("a 10 b", "a 10 b 3") == null && mrg(null, "x") == null,
           "Tooltip-Text: gleicher Text bleibt, anderer Text oder andere Zahlenzahl -> null (dann eigene Zeile)");
        NowIl(plugin);
        NowPov("7.0.2", pov2);
        if (pov3 != null) NowPov("7.0.3", pov3);

        // (11) 2.0.11: unsere Zeile heisst "Compatible supports (n)" (neuer Schluessel), PoVs "Supported by" bleibt PoVs Zeile
        NameIl(plugin, asm);
        NamePov("7.0.2", pov2);
        if (pov3 != null) NamePov("7.0.3", pov3);

        // (12) 2.3.1: Typ-Reiter (jeder Gem in genau einem), kombinierbare Filter-Chips, Suche ueber Typ, Tags, Waffen und Text
        Filters(pick, p);
        FiltersIl(plugin);
        PovFilters(pov2, pick);
        if (pov3 != null) PovFilters(pov3, pick);

        Console.WriteLine(bad == 0 ? "CutWindowTest: alle " + cases + " Faelle bestanden" : "CutWindowTest: " + bad + " von " + cases + " Faellen FEHLGESCHLAGEN");
        return bad == 0 ? 0 : 1;
    }

    // (12) reines Modell: Typen, Reiter, Chips, Suchzusatz, Platz in der Filter-Spalte
    static void Filters(Type pick, Type p)
    {
        MethodInfo typeOf = pick.GetMethod("TypeOf", S), pass = pick.GetMethod("Pass", S), order = pick.GetMethod("TabOrder", S), wbit = pick.GetMethod("WeaponBit", S),
                   extra = pick.GetMethod("Extra", S), rowH = pick.GetMethod("ChipRowH", S), elemsOf = pick.GetMethod("ElemsOf", S), kindsOf = pick.GetMethod("KindsOf", S);
        if (typeOf == null || pass == null || order == null || wbit == null || extra == null || rowH == null || kindsOf == null) { Ok(false, "CutPick 2.3.1: TypeOf/Pass/TabOrder/WeaponBit/Extra/ChipRowH/KindsOf fehlen"); return; }
        Func<int, bool, long, int> ty = (role, curse, tags) => (int)typeOf.Invoke(null, new object[] { role, curse, tags });
        string[] words = (string[])pick.GetField("TypeWords", S).GetValue(null);
        int types = (int)pick.GetField("Types", S).GetRawConstantValue();
        const long Minion = 128L, Area = 4L, Proj = 8L, Move = 8589934592L, Melee = 34359738368L, Fire = 2048L, Cold = 4096L, Light = 1024L;
        Ok(types == 8 && string.Join(",", words) == "Attack,Spell,Aura,Minion,Curse,Trigger,Support,Other" &&
           (int)pick.GetField("TabSuitable", S).GetRawConstantValue() == -2 && (int)pick.GetField("TabAll", S).GetRawConstantValue() == -1,
           "Typ-Reiter: " + string.Join(", ", words) + " (dazu Suitable -2 und All -1)");
        // PoV-Rollen: Trigger 0, Effect 1, Support 2, Aura 3, Technique 4, Gift 5
        Ok(ty(4, false, 0) == 0 && ty(1, false, 0) == 1 && ty(3, false, 0) == 2 && ty(1, true, 0) == 4 && ty(0, false, 0) == 5 && ty(2, false, 0) == 6 && ty(5, false, 0) == 7 && ty(9, false, 0) == 7,
           "Typ aus PoVs Rolle: Technique -> Attack, Effect -> Spell, Aura -> Aura, Effect mit Curse -> Curse, Trigger, Support, Gift/unbekannt -> Other");
        Ok(ty(1, false, Minion) == 3 && ty(3, false, Minion | Area) == 3 && ty(4, false, Minion) == 3 && ty(5, false, Minion) == 3 &&
           ty(0, false, Minion) == 5 && ty(2, false, Minion) == 6 && ty(1, true, Minion) == 4,
           "Tag Minion macht Spells, Auren, Techniken zum Typ Minion; Trigger, Support und Curse bleiben, was sie sind");
        // Kuenstliches Angebot: jede Rolle x Curse x Tag-Mischung
        var gems = new List<int[]>(); // type, elems, weapons, kinds
        long[] tagMix = { 0, Minion, Area | Fire, Fire | Proj, Proj | Cold, Melee | Area, Move, Fire | Cold | Area | Proj, Light | Minion | Proj };
        var rnd = new Random(231);
        for (int role = 0; role <= 6; role++)
            foreach (bool curse in new[] { false, true })
                foreach (long tags in tagMix)
                    for (int rep = 0; rep < 3; rep++)
                        gems.Add(new[] { ty(role, curse, tags), (int)elemsOf.Invoke(null, new object[] { tags }), rnd.Next(0, 1 << 15) & rnd.Next(0, 1 << 15), (int)kindsOf.Invoke(null, new object[] { tags }) });
        Func<int, int, int, int, int> count = (tab, e, w, k) => gems.Count(g => (bool)pass.Invoke(null, new object[] { g[0], g[1], g[2], g[3], tab, e, w, k }));
        int sum = 0; bool inRange = gems.All(g => g[0] >= 0 && g[0] < types);
        for (int t = 0; t < types; t++) sum += count(t, 0, 0, 0);
        bool once = gems.All(g => Enumerable.Range(0, types).Count(t => (bool)pass.Invoke(null, new object[] { g[0], g[1], g[2], g[3], t, 0, 0, 0 })) == 1);
        Ok(inRange && once && sum == gems.Count && count(-1, 0, 0, 0) == gems.Count,
           gems.Count + " Gems: jeder in genau einem Typ-Reiter, Summe der Typ-Reiter = All (" + sum + ")");
        // Reiter-Reihenfolge, leere Typen fehlen
        Func<bool, int[], string> ord = (suit, tot) => string.Join(",", ((List<int>)order.Invoke(null, new object[] { suit, tot })).Select(x => x.ToString()).ToArray());
        Ok(ord(true, new[] { 3, 0, 2, 1, 0, 0, 5, 0 }) == "-2,0,2,3,6,-1" && ord(false, new int[8]) == "-1" && ord(false, new[] { 1, 1, 1, 1, 1, 1, 1, 1 }) == "0,1,2,3,4,5,6,7,-1",
           "Reiter: Suitable (wenn Passendes da ist), Typen mit Gems in fester Reihenfolge, All zuletzt (" + ord(true, new[] { 3, 0, 2, 1, 0, 0, 5, 0 }) + ")");
        // Chips: Bits, UND-Verknuepfung, jeder weitere Chip engt ein
        int eFC = (int)elemsOf.Invoke(null, new object[] { Fire | Cold }), kAP = (int)kindsOf.Invoke(null, new object[] { Area | Proj }), kAll = (int)kindsOf.Invoke(null, new object[] { Area | Proj | Melee | Move });
        int bows = 1 << (int)wbit.Invoke(null, new object[] { "Bows" }), swords = 1 << (int)wbit.Invoke(null, new object[] { "Swords" });
        Func<int, int, int, int, bool> ps = (tab, e, w, k) => (bool)pass.Invoke(null, new object[] { 1, eFC, bows, kAP, tab, e, w, k });
        Ok(eFC == 0x6 && kAP == 0x3 && kAll == 0xF, "Chip-Bits: Element Feuer+Kaelte = " + eFC + ", Art Area+Projectile = " + kAP + ", alle vier Arten = " + kAll);
        Ok(ps(-1, 0x2, 0, 0) && ps(-1, 0x6, 0, 0) && !ps(-1, 0x2 | 0x8, 0, 0) && ps(-1, 0x2, 0, 0x1) && !ps(-1, 0x2, 0, 0x4) && ps(-1, 0, bows, 0) &&
           !ps(-1, 0, bows | swords, 0) && ps(1, 0x2, bows, 0x3) && !ps(0, 0x2, bows, 0x3),
           "Chips kombinieren mit UND: Feuer, Feuer+Kaelte, Feuer+Area, Bogen passen; Feuer+Blitz, Melee, Bogen+Schwert, falscher Reiter nicht");
        bool narrows = true; int checkedPairs = 0;
        for (int a = 0; a < 6; a++)
            for (int b = 0; b < 4; b++)
            {
                int ca = count(-1, 1 << a, 0, 0), cb = count(-1, 0, 0, 1 << b), cab = count(-1, 1 << a, 0, 1 << b);
                if (cab > Math.Min(ca, cb)) narrows = false;
                for (int w = 0; w < 15; w += 7) { if (count(-1, 1 << a, 1 << w, 1 << b) > cab) narrows = false; checkedPairs++; }
            }
        Ok(narrows && count(-1, 0x2, 0, 0x1) > 0 && count(-1, 0x2, 0, 0x1) < count(-1, 0x2, 0, 0),
           "Jeder weitere Chip engt die Liste ein (" + checkedPairs + " Kombinationen; Feuer " + count(-1, 0x2, 0, 0) + ", Feuer+Area " + count(-1, 0x2, 0, 0x1) + ")");
        Ok(count(-1, 0, 0, 0) == gems.Count && count(3, 0, 0, 0) > 0 && count(3, 0x8, 0, 0x2) > 0 && count(3, 0x8, 0, 0x2) <= count(3, 0, 0, 0),
           "Ohne Chips alle Gems (ein Klick auf 'Clear filters' setzt alle Chips zurueck); Chips gelten auch im Typ-Reiter (Minion + Blitz + Projectile: " + count(3, 0x8, 0, 0x2) + ")");
        // Waffen: PoVs WeaponKind nach Namen
        Func<string, int> wb = n => (int)wbit.Invoke(null, new object[] { n });
        string[] ww = (string[])pick.GetField("WeaponWords", S).GetValue(null);
        string[] kindNames = { "Swords", "Knives", "Clubs", "Polearms", "Spears", "Axes", "Unarmed", "Bows", "Crossbows", "ElementalMagic", "BloodMagic", "Pickaxes", "BareHands", "Bombs", "Scepters", "Traps", "Torch" };
        var bits = kindNames.Select(wb).ToList();
        Ok(bits.All(b => b >= 0 && b < ww.Length) && bits.Distinct().Count() == ww.Length && wb("Unarmed") == wb("BareHands") && wb("ElementalMagic") == wb("BloodMagic") &&
           wb("ElementalMagic") == (int)pick.GetField("WeaponStaves", S).GetRawConstantValue() && wb("None") == -1 && wb("Quark") == -1 && ww[wb("Bows")] == "Bows" && ww[wb("ElementalMagic")] == "Staves",
           "Waffen-Chips: 17 PoV-Waffenarten -> " + ww.Length + " Chips (Unarmed/BareHands = Fists, ElementalMagic/BloodMagic = Staves), None und Unbekanntes ohne Chip");
        // Suche: Zusatz zum Heuhaufen; Treffer wie PoVs Matches (jedes Wort muss vorkommen, nach FoldSearch = Kleinbuchstaben)
        Func<int, int, int, int, string, string> ex = (t, e, w, k, r) => ((string)extra.Invoke(null, new object[] { t, e, w, k, r })).ToLowerInvariant();
        Func<string, string, bool> finds = (hay, q) => q.ToLowerInvariant().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries).All(x => hay.IndexOf(x, StringComparison.Ordinal) >= 0);
        string staves = ex(3, eFC, bows | (1 << wb("ElementalMagic")), kAP, "Melee weapons and staves");
        Ok(finds(staves, "minion") && finds(staves, "bow") && finds(staves, "staff") && finds(staves, "staves") && finds(staves, "frost") && finds(staves, "cold") &&
           finds(staves, "fire area") && finds(staves, "projectile bow minion") && finds(staves, "melee weapons") && !finds(staves, "sword") && !finds(staves, "lightning") && !finds(staves, "curse"),
           "Suchzusatz: Typ (minion), Waffe (bow, staff), Element (frost fuer Cold), Art (area, projectile), PoVs Waffen-Zeile; fremde Worte treffen nicht");
        string povHay = "ember wights\nspell\nfire, minion\nsummons wights that burn enemies for 6 s\n".ToLowerInvariant() + ex(3, 0x2, 0, 0, null);
        Ok(finds(povHay, "burn") && finds(povHay, "minion") && finds(povHay, "wights fire") && !finds(povHay, "bow") && ex(1, 0, 0, 0, null).Trim() == "spell",
           "Suche ueber Text und Tags: 'burn' (Beschreibung), 'minion' (Tag und Typ), mehrere Worte = alle muessen vorkommen; ein Gem ohne Waffe traegt kein Waffenwort");
        // Filter-Spalte: auch mit allen 25 Chips (13 Zeilen, 3 Koepfe) passt alles in die Spalte; Fenstergroesse unveraendert
        Func<string, float> cf = n => Convert.ToSingle(p.GetField(n, S).GetRawConstantValue());
        float side = cf("CwSideH"), top = 60f, headH = 20f;
        float h13 = (float)rowH.Invoke(null, new object[] { 13, 3, side - top - 4f, headH, 26f }), h3 = (float)rowH.Invoke(null, new object[] { 3, 2, side - top - 4f, headH, 26f });
        Ok(top + 3 * headH + 13 * h13 <= side + 0.01f && h13 >= 20f && h3 == 26f && (float)rowH.Invoke(null, new object[] { 40, 3, side - top - 4f, headH, 26f }) >= 12f,
           "Filter-Spalte: 25 Chips in 13 Zeilen mit 3 Koepfen passen (Zeile " + h13 + " px), wenige Chips bleiben bei 26 px");
        Ok(cf("CwW") == 1060f && cf("CwH") == 720f && cf("CwGridY") + side <= 600f && cf("CwGridX") + cf("CwGridW") <= cf("CwW") - 16f && 16f + 210f <= cf("CwGridX") && 94f + 30f <= cf("CwGridY"),
           "Fenster bleibt 1060 x 720 (wie 2.0.8: passt bei kleinen Aufloesungen, Ebene ueber dem Chat); Reiterleiste, Filter-Spalte und Raster ueberlappen nicht");
    }

    // (12) unser IL: Typ und Chips kommen aus PoVs Merkmalen, die Suche aus PoVs Heuhaufen plus Zusatz, Bedienung wie bisher
    static void FiltersIl(string plugin)
    {
        var mine = ModuleDefinition.ReadModule(plugin);
        var pt = mine.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin");
        if (!pt.Methods.Any(x => x.Name == "CwWeaponsOf")) { Ok(false, "Plugin ohne 2.3.1-Fenster (CwWeaponsOf fehlt)"); return; }
        var collect = M(pt, "CwCollect");
        Ok(Seq(collect, "ldsfld:mCwShownTags", "ldsfld:fCwDefRole", "call:CwIsCurse", "call:TypeOf", "call:ElemsOf", "call:KindsOf", "call:CwWeaponsOf"),
           "CwCollect: Typ aus PoVs ShownTags, GemDef.Role und IsCurse; Chips aus Tags und Waffenarten");
        Ok(Seq(collect, "ldsfld:mCwHayOf", "call:CwRequires", "call:Extra", "call:CwFold"),
           "CwCollect: Heuhaufen = PoVs HayOf + gefalteter Zusatz (Typ, Waffen, Frost, PoVs Waffen-Zeile)");
        Ok(Seq(M(pt, "CwWeaponsOf"), "ldsfld:mCwKinds", "call:WeaponBit", "ldsfld:fCwDefReplaces", "ldsfld:mCwAnyWeapon", "WeaponStaves", "ldsfld:fCwDefCastWith", "ldsfld:cwSubjectBit") ||
           Seq(M(pt, "CwWeaponsOf"), "ldsfld:mCwKinds", "call:WeaponBit", "ldsfld:fCwDefReplaces", "ldsfld:mCwAnyWeapon", "ldsfld:fCwDefCastWith", "ldsfld:cwSubjectBit"),
           "Waffen eines Gems: PoVs GemGrants.Kinds; Spells von Hand wie PoVs MayCast (Stab, ausser AnyWeapon; dazu CastWith)");
        Ok(Seq(M(pt, "CwBindSubjects"), "ldsfld:tCwWeaponKind", "call:WeaponBit", "ldsfld:mCwOfKind"), "Subject -> Waffen-Chip ueber PoVs Subjects.OfKind(WeaponKind)");
        var init = Strings(M(pt, "InitCutWindow"));
        Ok(new[] { "IsCurse", "Curse", "CastWith", "Kinds", "AnyWeapon", "OfKind", "RequiresWord", "FoldSearch", "PassiveTree.WeaponKind", "PassiveTree.Subjects", "PassiveTree.Wiki" }.All(init.Contains),
           "Bindung an GemDef.IsCurse/CastWith, GemGrants.Kinds, SpellGems.AnyWeapon, Subjects.OfKind, GemWeapons.RequiresWord, Wiki.FoldSearch");
        Ok(Seq(M(pt, "CwHit"), "ldsfld:cwSuitable", "call:Pass", "ldsfld:cwMatch") && Seq(M(pt, "CwMatchWords"), "ldsfld:mCwMatches", "ldsfld:cwHay", "ldsfld:cwWords"),
           "Treffer = Suitable-Liste (nur im Reiter Suitable) UND CutPick.Pass UND PoVs Matches auf dem Heuhaufen");
        var refresh = M(pt, "CwRefresh");
        Ok(Seq(refresh, "call:CwMatchWords", "call:TabOrder", "call:CwTabLabel", "call:CwCount", "call:CwTabBtn", "call:CwDrawFilters", "call:Paginate"),
           "Anzeige: Reiter mit Trefferzahl, Filter-Spalte, dann die Seiten");
        Ok(Seq(refresh, "call:Paginate", "ldsfld:cwSel", "call:CwShown", "stsfld:cwSel", "call:CwDrawPage"),
           "Ein ausgeblendeter Gem bleibt nicht gewaehlt (Cut und Gamepad-A treffen nur Sichtbares)");
        var filt = M(pt, "CwDrawFilters");
        var fs = Strings(filt);
        Ok(fs.Contains("PGE_Hits") && fs.Contains("PGE_ClearFilters") && fs.Contains("{0} of {1} gems") && fs.Contains("Clear filters") && fs.Contains("Element") && fs.Contains("Weapon") && fs.Contains("Kind") &&
           Seq(filt, "call:CwCount", "call:CwChipLabel", "call:CwChip"),
           "Filter-Spalte: Trefferzahl '{0} of {1} gems', 'Clear filters', Gruppen Element/Weapon/Kind (englische Texte), Chips mit Trefferzahl");
        Ok(Seq(M(pt, "CwToggleChip"), "ldsfld:cwSelE", "xor") && Seq(M(pt, "CwToggleChip"), "call:CwRefresh") &&
           Seq(M(pt, "CwClearChips"), "stsfld:cwSel", "stsfld:cwSel", "stsfld:cwSel", "call:CwRefresh"),
           "Chip-Klick schaltet um (an/aus), 'Clear filters' setzt alle drei Gruppen in einem Klick zurueck");
        Ok(Seq(M(pt, "CwInput"), "JoyTabLeft", "call:CwStepTab", "JoyTabRight", "call:CwStepTab", "JoyButtonA", "call:CwCutNow") && Seq(M(pt, "CwStepTab"), "call:TabOrder", "call:CwPickTab"),
           "Gamepad wie bisher: Schultertasten wechseln den Reiter, Steuerkreuz waehlt, A schleift");
        Ok(Seq(M(pt, "CwTyped"), "ldsfld:mCwWords", "ldsfld:cwTab", "call:CwRefresh") && Seq(M(pt, "CwBuild"), "ldftn:CwTyped", "ldsfld:mCwSearchField", "call:CwWireSearchKeys"),
           "Suche: PoVs Words, PoVs Suchfeld mit der Tastensperre aus 2.0.9 (CwWireSearchKeys), Tippen im Reiter Suitable wechselt zu All");
        var open = M(pt, "CwOpen");
        Ok(Seq(open, "stsfld:cwSelK", "ldsfld:cwSuitable", "stsfld:cwTab") || Seq(open, "stsfld:cwSelE", "ldsfld:cwSuitable", "stsfld:cwTab"),
           "Frisch geoeffnet: keine Chips, Reiter Suitable (wenn es Passendes gibt), sonst All");
    }

    // (12) PoV: die Merkmale, aus denen Typ, Chips und Suche kommen, gibt es in dieser PoV-Fassung so, wie das Plugin sie liest
    static void PovFilters(string path, Type pick)
    {
        var m = ModuleDefinition.ReadModule(path);
        string ver = "PoV " + m.Assembly.Name.Version;
        var def = m.GetType("PassiveTree.Gems.GemDef");
        var role = m.GetType("PassiveTree.Gems.Role");
        var tag = m.GetType("PassiveTree.Gems.Tag");
        var w = m.GetType("PassiveTree.Gems.GemCutWindow");
        Func<TypeDefinition, string, long> ev = (t, n) => { var f = t.Fields.FirstOrDefault(x => x.Name == n && x.HasConstant); return f == null ? long.MinValue : Convert.ToInt64(f.Constant); };
        Ok(ev(role, "Trigger") == 0 && ev(role, "Effect") == 1 && ev(role, "Support") == 2 && ev(role, "Aura") == 3 && ev(role, "Technique") == 4 &&
           def.Fields.Any(f => f.Name == "Role" && f.FieldType.Name == "Role") && def.Fields.Any(f => f.Name == "Curse" && f.FieldType.Name == "String"),
           ver + ": Role Trigger 0, Effect 1, Support 2, Aura 3, Technique 4; GemDef.Role und GemDef.Curse");
        var isCurse = def.Methods.FirstOrDefault(x => x.Name == "get_IsCurse"); var isSpell = def.Methods.FirstOrDefault(x => x.Name == "get_IsSpell"); var isAura = def.Methods.FirstOrDefault(x => x.Name == "get_IsAura");
        // 2.4.0: ab PoV 7.4.0 ist IsSpell = IsCastSpell (Effect ohne Curse, die alte Regel) ODER IsAuraSkill (Aura mit Tag Spell:
        // Answering Heat). GE hat keinen Aura-Skill; fuer die eigenen Gems bleibt die Einteilung dieselbe.
        var isCast = def.Methods.FirstOrDefault(x => x.Name == "get_IsCastSpell");
        bool spell74 = isSpell != null && isCast != null && Seq(isSpell, "get_IsCastSpell", "get_IsAuraSkill") && Seq(isCast, "ldfld:GemDef::Role", "ldc.i4.1", "get_IsCurse");
        Ok(isCurse != null && Seq(isCurse, "ldfld:GemDef::Curse", "ldnull") && isSpell != null && (spell74 || Seq(isSpell, "ldfld:GemDef::Role", "ldc.i4.1", "get_IsCurse")) &&
           isAura != null && Seq(isAura, "ldfld:GemDef::Role", "ldc.i4.3"),
           ver + ": IsCurse = Curse != null, IsSpell = Effect ohne Curse" + (spell74 ? " (IsCastSpell) oder Aura-Skill" : "") + ", IsAura = Rolle Aura (daraus Curse, Spell, Aura)");
        var inCat = w.Methods.FirstOrDefault(x => x.Name == "In");
        Ok(inCat != null && Seq(inCat, "ldfld:GemDef::Role", "ldc.i4.4", "get_IsSpell", "ldfld:GemDef::Role", "ldc.i4.2", "ldfld:GemDef::Role", "ldc.i4.0", "get_IsAura", "get_IsCurse"),
           ver + ": PoVs Fenster teilt nach denselben Merkmalen ein (In: Technique, IsSpell, Support, Trigger, IsAura, IsCurse)");
        long melee = ev(tag, "Melee");
        Ok(ev(tag, "Minion") == 128 && ev(tag, "Area") == 4 && ev(tag, "Projectile") == 8 && ev(tag, "Movement") == 8589934592L && (melee == 34359738368L || melee == long.MinValue) &&
           ev(tag, "Physical") == 8192 && ev(tag, "Fire") == 2048 && ev(tag, "Cold") == 4096 && ev(tag, "Lightning") == 1024 && ev(tag, "Poison") == 16384 && ev(tag, "Spirit") == 524288,
           ver + ": Tags Minion, Area, Projectile, Movement, sechs Elemente mit den erwarteten Werten; Melee " + (melee == long.MinValue ? "gibt es hier noch nicht (Chip fehlt dann)" : "da"));
        var grants = m.GetType("PassiveTree.Gems.GemGrants");
        var kinds = grants != null ? grants.Methods.FirstOrDefault(x => x.Name == "Kinds" && x.IsStatic && x.Parameters.Count == 1) : null;
        var subjects = m.GetType("PassiveTree.Subjects");
        var ofKind = subjects != null ? subjects.Methods.FirstOrDefault(x => x.Name == "OfKind" && x.IsStatic && x.Parameters.Count == 1 && x.Parameters[0].ParameterType.Name == "WeaponKind") : null;
        Ok(kinds != null && kinds.ReturnType.FullName.Contains("HashSet") && kinds.ReturnType.FullName.Contains("WeaponKind") && Seq(kinds, "ldfld:GemDef::Chips", "ldfld:GemDef::OnKinds") && ofKind != null,
           ver + ": GemGrants.Kinds(GemDef) -> HashSet<WeaponKind> aus Chips und OnKinds; Subjects.OfKind(WeaponKind)");
        var wk = m.GetType("PassiveTree.WeaponKind");
        MethodInfo wbit = pick.GetMethod("WeaponBit", S);
        var noChip = wk.Fields.Where(f => f.HasConstant && f.Name != "None" && (wbit == null || (int)wbit.Invoke(null, new object[] { f.Name }) < 0)).Select(f => f.Name).ToList();
        Ok(noChip.Count == 0 && ev(wk, "ElementalMagic") == 10 && ev(wk, "BloodMagic") == 11,
           ver + ": jede WeaponKind hat einen Waffen-Chip (" + (wk.Fields.Count(f => f.HasConstant) - 1) + " Arten" + (noChip.Count > 0 ? ", ohne Chip: " + string.Join(",", noChip.ToArray()) : "") + ")");
        var spells = m.GetType("PassiveTree.Gems.SpellGems");
        var mayCast = spells.Methods.FirstOrDefault(x => x.Name == "MayCast"); var anyW = spells.Methods.FirstOrDefault(x => x.Name == "AnyWeapon" && x.IsStatic && x.Parameters.Count == 1);
        var staff = spells.Methods.FirstOrDefault(x => x.Name == "Staff" && x.Parameters.Count == 1);
        // 2.3.5: ab PoV 7.3.0 ruft MayCast SpellGems.Caster (Stab oder Zepter); GE zeigt fuer Zepter noch keinen Waffen-Chip (spaeterer Umfang)
        var caster = spells.Methods.FirstOrDefault(x => x.Name == "Caster" && x.Parameters.Count == 1);
        // 2.4.0: ab PoV 7.4.0 fragt MayCast IsCastSpell statt IsSpell (ein Aura-Skill wird nicht von Hand gezaubert)
        bool viaCaster = caster != null && mayCast != null && (Seq(mayCast, "get_IsSpell", "ldfld:GemDef::Replaces", "call:SpellGems::AnyWeapon", "call:SpellGems::Caster") ||
                                                              Seq(mayCast, "get_IsCastSpell", "ldfld:GemDef::Replaces", "call:SpellGems::AnyWeapon", "call:SpellGems::Caster")) &&
                         Seq(caster, "call:SpellGems::Staff", "call:SpellGems::Sceptre");
        Ok(mayCast != null && anyW != null && staff != null && (viaCaster || Seq(mayCast, "get_IsSpell", "ldfld:GemDef::Replaces", "call:SpellGems::AnyWeapon", "call:SpellGems::Staff")) &&
           Seq(staff, "ldfld:WeaponProfile::Kind", "ldc.i4.s:10", "sub", "ldc.i4.1", "bgt") && def.Fields.Any(f => f.Name == "CastWith" && f.FieldType.IsArray),
           ver + ": Spells von Hand: MayCast = jede Waffe (AnyWeapon) oder ein Stab (WeaponKind 10/11)" + (viaCaster ? " oder ein Zepter (SpellGems.Caster)" : "") + "; GemDef.CastWith ist ein Feld");
        var hay = w.Methods.FirstOrDefault(x => x.Name == "HayOf"); var matches = w.Methods.FirstOrDefault(x => x.Name == "Matches"); var wordsM = w.Methods.FirstOrDefault(x => x.Name == "Words");
        Ok(hay != null && Seq(hay, "call:GemCatalog::Name", "call:GemCatalog::RoleLabel", "call:GemCatalog::TagWords", "call:GemCatalog::Describe", "ldfld:GemDef::Text", "call:Wiki::FoldSearch") &&
           matches != null && Seq(matches, "ldc.i4.4", "IndexOf") && wordsM != null && Seq(wordsM, "call:Wiki::FoldSearch", "Split"),
           ver + ": PoVs Heuhaufen = Name, Rolle, Tags, Text der Stufe, Rohtext (gefaltet); Matches = jedes Wort muss vorkommen");
        var gw = m.GetType("PassiveTree.Gems.GemWeapons"); var wiki = m.GetType("PassiveTree.Wiki");
        Ok(gw != null && gw.Methods.Any(x => x.Name == "RequiresWord" && x.IsStatic && x.Parameters.Count == 1 && x.ReturnType.Name == "String") &&
           wiki != null && wiki.Methods.Any(x => x.Name == "FoldSearch" && x.IsStatic && x.Parameters.Count == 1 && x.ReturnType.Name == "String"),
           ver + ": GemWeapons.RequiresWord(GemDef) und Wiki.FoldSearch(string)");
    }

    // (3) IL: unser Fenster (eigene Methode: Mono.Cecil erst nach AssemblyResolve laden)
    static void Ours(string plugin)
    {
        var mine = ModuleDefinition.ReadModule(plugin);
        var pt = mine.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin");
        Ok(Seq(M(pt, "CwCutNow"), "ldsfld:fCwBlank", "ldsfld:mCwCut", "Invoke", "ldsfld:mCwClose", "Invoke"),
           "Unser Schneiden: blank aus PoVs Fenster, GemCut.Cut, bei null GemCutWindow.Close");
        Ok(Seq(M(pt, "CwRaiseNow"), "ldsfld:fCwBlank", "ldsfld:mCwRaise", "Invoke", "ldsfld:mCwClose", "Invoke"),
           "Unser Heben: GemCut.Raise(blank, rr), bei null Close");
        var collect = M(pt, "CwCollect");
        Ok(Seq(collect, "ldsfld:fCwCuts", "ldsfld:fCwCutDef", "ldsfld:fCwEntryWhy") && Seq(collect, "ldsfld:mCwRaisableFor", "ldc.i4.4"),
           "Unsere Kandidaten aus PoVs Liste 'cuts' (Def, Entry.Why), Heben: RaisableFor, hoechstens 4");
        var init = M(pt, "InitCutWindow");
        Ok(Strings(init).Contains("Cut") && Strings(init).Contains("Raise") && Strings(init).Contains("RaisableFor") && Strings(init).Contains("cuts") &&
           Strings(init).Contains("blank"), "Bindung an GemCut.Cut/Raise/RaisableFor und GemCutWindow.cuts/blank");
        Ok(Seq(M(pt, "DealPrefix"), "call:DealOwnNode"), "GemHits.Deal ausserhalb von GemRuntime.Run: Supports des Knotens (DealOwnNode)");
        Ok(Seq(M(pt, "DealOwnNode"), "call:OwnSupports"), "DealOwnNode liest die Supports des treffenden Knotens");
        Ok(Seq(M(pt, "SupportsPostfix"), "call:EffectSupportFits"), "Support-Regel nutzt EffectSupportFits");
        Ok(Seq(M(pt, "SupportersOf"), "ldsfld:mSupportsFn", "Invoke") && Seq(M(pt, "RowsPostfix"), "call:AddSupportedBy"),
           "Tooltip 'Compatible supports' fragt PoVs GemBoard.Supports (dieselbe Methode wie das Spiel)");
        Ok(Seq(M(pt, "CwOpen"), "call:CwCoverChat") &&
           Seq(M(pt, "CwCoverChat"), "ldsfld:fCwCanvas", "m_chatWindow", "ldsfld:fCwClansPanel", "call:CoverOrder", "set_sortingOrder"),
           "Unser Fenster hebt PoVs Fenster-Canvas ueber Valheims Chat und das Clans-Chat-Panel (Sortierung, unabhaengig von der Lage)");
        Ok(Seq(M(pt, "MakeAuraDef"), "call:MarkGrows") && Seq(M(pt, "MakePackDefs"), "call:MarkGrows") &&
           Seq(M(pt, "MarkGrows"), "ldsfld:fDefGrows", "HashSet"),
           "Auren und Effekte tragen Grows in PoVs GemDef.Grows ein (MakeAuraDef, MakePackDefs -> MarkGrows)");
        var cov = Strings(M(pt, "CwCoverChat"));
        Ok(cov.Contains("canvas") && cov.Contains("Clans.UI.ChatPanel") && cov.Contains("instance"),
           "Bindung an GemCutWindow.canvas und Clans.UI.ChatPanel.instance (fehlt Clans: nur Valheims Chat)");
    }

    static void SeneaLNames(string path, List<string> parts, List<string> fonts, List<string> colors)
    {
        var m = ModuleDefinition.ReadModule(path);
        Func<string, List<string>> names = n => m.GetType(n).Fields.Where(f => f.Name != "value__").Select(f => f.Name).ToList();
        var p = names("SeneaL.API.ThemePart"); var f2 = names("SeneaL.API.ThemeFont"); var c = names("SeneaL.API.ThemeColor");
        var themes = m.GetType("SeneaL.API.Themes");
        bool api = themes.Methods.Any(x => x.Name == "Sprite") && themes.Methods.Any(x => x.Name == "Font") && themes.Methods.Any(x => x.Name == "TryColor") &&
                   themes.Methods.Any(x => x.Name == "get_HasProvider") && themes.Methods.Any(x => x.Name == "get_PixelsPerUnit") && themes.Events.Any(x => x.Name == "Changed") &&
                   m.GetType("SeneaL.API.Api").Methods.Any(x => x.Name == "Has");
        Ok(api && parts.All(p.Contains) && fonts.All(f2.Contains) && colors.All(c.Contains),
           "SeneaL API " + m.Assembly.Name.Version + ": Themes.Sprite/Font/TryColor/HasProvider/PixelsPerUnit/Changed, Api.Has und alle " + (parts.Count + fonts.Count + colors.Count) + " Namen vorhanden");
    }

    static void SkinIl(string plugin)
    {
        var mine = ModuleDefinition.ReadModule(plugin);
        Ok(!mine.AssemblyReferences.Any(r => r.Name.IndexOf("SeneaL", StringComparison.OrdinalIgnoreCase) >= 0),
           "Keine Bau-Abhaengigkeit zu SeneaL (nur Reflection, Plugin laedt ohne SeneaL)");
        var pt = mine.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin");
        var build = M(pt, "CwBuild");
        Ok(Seq(build, "call:CwSkinLoad", "call:CwSkinWindow", "ldsfld:mCwWood") && Seq(M(pt, "CwOpen"), "call:CwThemeOn", "call:CwBuild") &&
           Seq(M(pt, "CwSkinWindow"), "SkinUnder", "Shade", "SkinFrame", "Window") &&
           Strings(M(pt, "CwSkinBind")).Contains("SeneaL.API.Themes") && Strings(M(pt, "CwThemeOn")).Contains("theme"),
           "Aufbau: SeneaL-Theme (Api.Has(\"theme\") + Anbieter) vor PoVs Holz-Look, deckende Unterlage unter dem Rahmen; Theme-Wechsel baut beim Oeffnen neu");
    }

    // (8) 2.0.9: unsere Tastensperre (IL)
    static void KeysIl(string plugin)
    {
        var mine = ModuleDefinition.ReadModule(plugin);
        var pt = mine.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin");
        var bind = Strings(M(pt, "BindCutKeys"));
        var kc = Strings(M(mine.GetType("Senfdeckel.PoVGemLevels.CutKeys"), ".cctor"));
        Ok(new[] { "IsVisible", "CwKeyTextInput", "CwKeyButton", "CwKeyCode", "CwKeyFalse", "PassiveTree.Plugin", "PassiveTree.Gear.Keys", "Pressed",
                   "escFrame", "EscapeKey", "FinishEditing", "ClearQuery", "Blur" }.All(bind.Contains) &&
           new[] { "GetButtonDown", "GetButton", "GetButtonUp", "GetKeyDown", "GetKey", "GetKeyUp", "BepInEx.LegacyInputSystem", "BepInEx.NewInputSystem" }.All(kc.Contains),
           "Sperre bindet TextInput.IsVisible, ZInput Get{Button,Key}{Down,,Up}, BepInEx-Eingabe, UnityEngine.Input.GetKey* und PoVs Pressed");
        Ok(Seq(M(pt, "InitCutWindow"), "call:BindCutKeys") && Seq(M(pt, "CwBuild"), "call:CwWireSearchKeys"),
           "Sperre wird mit dem Schleiffenster gebunden; unser Suchfeld bekommt beim Aufbau EscapeKey/FinishEditing");
        Ok(Seq(M(pt, "CwKeyCode"), "call:get_CwTyping", "call:CutKeys::Passes") && Seq(M(pt, "CwKeyTextInput"), "call:get_CwTyping") &&
           Seq(M(pt, "CwKeyButton"), "call:get_CwTyping") && Seq(M(pt, "CwKeyFalse"), "call:get_CwTyping") &&
           Seq(M(pt, "get_CwTyping"), "ldsfld:cwActive", "ldsfld:cwSearch", "get_isFocused"),
           "Postfixe greifen nur bei Fokus auf unserem Suchfeld (cwActive und cwSearch.isFocused), Ausnahmen ueber CutKeys.Passes");
        Ok(Seq(M(pt, "CwSearchFinish"), "call:CwMarkEsc", "ldsfld:mCwSearchClear", "ldsfld:mCwSearchBlur") &&
           Seq(M(pt, "CwMarkEsc"), "ldsfld:fCwEscFrame", "ldsfld:cwPov", "get_frameCount", "SetValue") && Seq(M(pt, "CwSearchEscape"), "call:CwMarkEsc"),
           "Esc: escFrame wie PoV, Suche leeren, Feld verlassen (Blur); Enter: nur verlassen");
    }

    // (8) Ziele der Sperre in Valheim, BepInEx und PoV
    static void KeyTargets(string managed, string bx, string pov2, string pov3)
    {
        var v = ModuleDefinition.ReadModule(Path.Combine(managed, "assembly_valheim.dll"));
        var vis = v.GetType("TextInput").Methods.First(x => x.Name == "IsVisible" && x.IsStatic && x.Parameters.Count == 0);
        Func<string, string, bool> callsTi = (type, meth) => v.GetType(type).Methods.Where(x => x.Name == meth && x.HasBody).Any(x => Seq(x, "call:TextInput::IsVisible"));
        Ok(vis.Body.CodeSize > 20 && callsTi("Player", "TakeInput") && callsTi("PlayerController", "TakeInput") && callsTi("Minimap", "Update") &&
           callsTi("Menu", "Update") && callsTi("Chat", "Update"),
           "Valheim: TextInput.IsVisible (" + vis.Body.CodeSize + " Byte IL, nicht eingebettet) sperrt Spieler-Eingabe, Bewegung, Karte, Menue und Chat-Oeffnen");
        var z = ModuleDefinition.ReadModule(Path.Combine(managed, "assembly_utils.dll")).GetType("ZInput");
        bool zOk = new[] { "GetButtonDown", "GetButton", "GetButtonUp" }.All(n => z.Methods.Any(x => x.Name == n && x.IsStatic && x.Parameters.Count == 1 &&
                       x.Parameters[0].ParameterType.Name == "String" && x.Body.CodeSize > 20)) &&
                   new[] { "GetKeyDown", "GetKey", "GetKeyUp" }.All(n => z.Methods.Any(x => x.Name == n && x.IsStatic && x.Parameters.Count == 2 &&
                       x.Parameters[0].ParameterType.Name == "KeyCode" && x.Parameters[1].ParameterType.Name == "Boolean" && x.Body.CodeSize > 20));
        Ok(zOk, "ZInput: GetButton*(string) und GetKey*(KeyCode, bool) wie gebunden, gross genug zum Patchen");
        Ok(Seq(v.GetType("InventoryGui").Methods.First(x => x.Name == "Update"), "Inventory", "call:ZInput::GetButtonDown", "Use", "call:ZInput::GetButtonDown", "call:InventoryGui::Hide") &&
           Seq(v.GetType("Player").Methods.First(x => x.Name == "Update"), "Hotbar{0}", "call:ZInput::GetButtonDown", "call:Player::UseHotbarItem"),
           "Valheim: Inventar schliessen (Inventory/Use) und Hotbar 1-8 laufen ueber ZInput.GetButtonDown -> beim Tippen gesperrt");
        var b = ModuleDefinition.ReadModule(Path.Combine(bx, "BepInEx.dll"));
        int impl = 0;
        foreach (string tn in new[] { "BepInEx.LegacyInputSystem", "BepInEx.NewInputSystem" })
        {
            var t = b.GetType(tn);
            if (t != null && new[] { "GetKeyDown", "GetKey", "GetKeyUp" }.All(n => t.Methods.Any(x => x.Name == n && x.Parameters.Count == 1 && x.Parameters[0].ParameterType.Name == "KeyCode"))) impl++;
        }
        var ks = b.GetType("BepInEx.Configuration.KeyboardShortcut");
        Ok(impl == 2 && Seq(ks.Methods.First(x => x.Name == "IsDown"), "callvirt:IInputSystem::GetKeyDown"),
           "BepInEx " + b.Assembly.Name.Version + ": Legacy-/NewInputSystem.GetKey*(KeyCode); KeyboardShortcut.IsDown ruft sie ueber die Schnittstelle");
        foreach (var pv in new[] { new KeyValuePair<string, string>("7.0.2", pov2), new KeyValuePair<string, string>("7.0.3", pov3) })
        {
            if (pv.Value == null) continue;
            var m = ModuleDefinition.ReadModule(pv.Value);
            var tsi = m.GetType("PassiveTree.UI.TreeSearchInput"); var cw = m.GetType("PassiveTree.Gems.GemCutWindow");
            bool f = tsi.Fields.Any(x => x.Name == "EscapeKey" && x.FieldType.FullName == "System.Action") &&
                     tsi.Fields.Any(x => x.Name == "FinishEditing" && x.FieldType.FullName == "System.Action`1<System.Boolean>") &&
                     tsi.Methods.Any(x => x.Name == "ClearQuery" && x.Parameters.Count == 0) && tsi.Methods.Any(x => x.Name == "Blur" && x.Parameters.Count == 0) &&
                     cw.Fields.Any(x => x.Name == "escFrame" && x.FieldType.Name == "Int32");
            var bag = cw.NestedTypes.First(x => x.Name == "BagUpdate").Methods.First(x => x.Name == "Prefix");
            bool keep = Seq(bag, "call:GemCutWindow::get_Typing", "ldfld:GemCutWindow::escFrame", "stfld:InventoryGui::m_shownFrames");
            var desk = tsi.NestedTypes.FirstOrDefault(x => x.Name == "DesktopKeys");
            bool route = desk != null && Seq(desk.Methods.First(x => x.Name == "Prefix"), "call:TreeSearchInput::Handle");
            var plug = m.GetType("PassiveTree.Plugin"); var gk = m.GetType("PassiveTree.Gear.Keys");
            bool pressed = plug.Methods.Any(x => x.Name == "Pressed" && x.Parameters.Count == 1 && x.Parameters[0].ParameterType.Name.StartsWith("ConfigEntry")) &&
                           gk != null && gk.Methods.Any(x => x.Name == "Pressed" && x.Parameters.Count == 1 && x.Parameters[0].ParameterType.Name == "KeyboardShortcut");
            Ok(f && keep && route && pressed, "PoV " + pv.Key + ": TreeSearchInput.EscapeKey/FinishEditing/ClearQuery/Blur und escFrame da, BagUpdate haelt das Inventar bei " +
               "Typing/escFrame offen, KeyPressed -> Handle, Plugin.Pressed und Gear.Keys.Pressed da (" + f + "/" + keep + "/" + route + "/" + pressed + ")");
        }
    }

    // (8) Ursache: AdventureBackpacks liest seine Taste selbst und kennt als Texteingabe nur TextInput.IsVisible
    static void Backpacks(string path)
    {
        var m = ModuleDefinition.ReadModule(path);
        var p = m.GetType("AdventureBackpacks.Patches.InventoryGuiPatches");
        var det = M(p, "DetectInputToHide");
        Ok(Seq(M(p, "CheckForTextInput"), "call:TextInput::IsVisible") && !Seq(M(p, "CheckForTextInput"), "Chat::HasFocus") &&
           Seq(det, "call:ZInput::GetKeyDown", "call:KeyboardShortcut::IsDown", "call:Input::GetKeyDown") &&
           Seq(det, "call:InventoryGuiPatches::CheckForTextInput", "callvirt:InventoryGui::CloseContainer", "callvirt:InventoryGui::Hide"),
           "AdventureBackpacks " + m.Assembly.Name.Version + " (Ursache): Rucksack-Taste ueber ZInput/KeyboardShortcut/Input, Texteingabe nur TextInput.IsVisible, dann CloseContainer + Hide");
    }

    // (9) SeneaL UI: was wir per Name binden
    static void SeneaLUi(string path)
    {
        var m = ModuleDefinition.ReadModule(path);
        var tt = m.GetType("SeneaLUI.Components.Tooltip"); var tips = m.GetType("SeneaLUI.Inv.Tips"); var slot = m.GetType("SeneaLUI.Components.Slot");
        var plug = m.GetType("SeneaLUI.Plugin");
        Func<MethodDefinition, string> sig = x => string.Join(",", x.Parameters.Select(q => q.ParameterType.Name).ToArray());
        bool bind = tt.Methods.Any(x => x.Name == "Bind" && x.IsStatic && x.Parameters.Count == 3 && x.Parameters[0].ParameterType.Name == "RectTransform" &&
                    x.Parameters[1].ParameterType.FullName == "System.Func`1<SeneaLUI.Components.Tip>" && x.Parameters[2].ParameterType.Name == "RectTransform");
        bool root = tt.Fields.Any(x => x.Name == "_root" && x.IsStatic && x.FieldType.Name == "RectTransform") && tt.Methods.Any(x => x.Name == "Hide" && x.IsStatic && x.Parameters.Count == 0);
        bool forItem = tips.Methods.Any(x => x.Name == "ForItem" && x.IsStatic && x.ReturnType.FullName == "SeneaLUI.Components.Tip" && sig(x) == "ItemData,Int32,Boolean,Int32") &&
                       tips.Fields.Any(x => x.Name == "Info");
        bool sl = slot.Methods.Any(x => x.IsConstructor && sig(x) == "RectTransform,Int32,Int32,String,Boolean,Boolean,Boolean") &&
                  slot.Methods.Any(x => x.Name == "Set" && sig(x) == "ItemData") && slot.Methods.Any(x => x.Name == "SetHover" && sig(x) == "Boolean");
        bool act = plug.Fields.Any(x => x.Name == "Active" && x.IsStatic && x.FieldType.FullName == "System.Boolean");
        Ok(bind && root && forItem && sl && act, "SeneaL UI " + m.Assembly.Name.Version + ": Tooltip.Bind(rt, Func<Tip>, rt), _root, Hide, Tips.ForItem(item, ctx, locked, quick) + Info, " +
           "Slot(host, ...)/Set/SetHover, Plugin.Active (" + bind + "/" + root + "/" + forItem + "/" + sl + "/" + act + ")");
        var up = m.GetType("SeneaLUI.Patches.InventoryGuiPatches").Methods.First(x => x.Name == "Update" && x.Parameters.Count == 1);
        Ok(Seq(up, "call:Tooltip::Attach", "call:Tooltip::Tick"), "SeneaL haengt den Tooltip jedes Frame an den Inventar-Canvas (Attach, Tick) -> eigenes Canvas ueber unserem Fenster noetig");
    }

    static void TipIl(string plugin)
    {
        var mine = ModuleDefinition.ReadModule(plugin);
        var pt = mine.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin");
        var sb = Strings(M(pt, "SenBind"));
        Ok(new[] { "SeneaLUI.Components.Tooltip", "SeneaLUI.Inv.Tips", "SeneaLUI.Components.Tip", "SeneaLUI.Components.Slot", "SeneaLUI.Plugin", "Active", "Bind", "Hide",
                   "_root", "ForItem", "Info", "Set", "SetHover" }.All(sb.Contains),
           "Bindung an SeneaL UI nur per Name (Tooltip.Bind/Hide/_root, Tips.ForItem/Info, Slot/Set/SetHover, Plugin.Active)");
        Ok(Seq(M(pt, "CwTile"), "call:CwBindTip", "call:CwSenSlot") && Seq(M(pt, "CwDrawRaise"), "call:CwBindTip") &&
           Seq(M(pt, "CwBindTip"), "ldsfld:senTipOk", "ldsfld:mSenBind", "Invoke", "ldsfld:mCwTip", "Invoke") && Seq(M(pt, "CwSenSlot"), "ldsfld:cwThemed", "ldsfld:cSenSlot", "Invoke", "ldsfld:mSenSlotSet"),
           "Kacheln und Heben-Knoepfe: SeneaL-Tooltip, wenn nutzbar, sonst PoVs ItemTooltip.ForItem; Kachel-Slot nur mit SeneaL-Theme");
        Ok(Seq(M(pt, "CwOpen"), "call:CwCoverChat", "call:CwSenTipLayer") && Seq(M(pt, "CwClosePostfix"), "call:CwSenTipLayer") &&
           Seq(M(pt, "CwSenTipLayer"), "set_overrideSorting", "get_sortingOrder", "set_sortingOrder"),
           "SeneaL-Tooltip liegt bei offenem Fenster eine Ebene ueber unserem Canvas, beim Schliessen wie vorher");
    }

    static List<string> GrowsOf(Type p, string field, string id)
    {
        var arr = p.GetField(field, S).GetValue(null) as Array;
        foreach (object spec in arr)
        {
            if ((string)spec.GetType().GetField("Id").GetValue(spec) != id) continue;
            return new List<string>((IEnumerable<string>)spec.GetType().GetField("Grows").GetValue(spec));
        }
        return new List<string>();
    }

    // Clans (MidnightsFX) Chat-Panel: eigenes Canvas mit overrideSorting, bei offenem Inventar sichtbar (Befund 05.12.)
    static void ClansPanel(string path)
    {
        var m = ModuleDefinition.ReadModule(path);
        var cp = m.GetType("Clans.UI.ChatPanel");
        bool inst = cp != null && cp.Fields.Any(f => f.Name == "instance" && f.IsStatic && f.FieldType.Name == "ChatPanel");
        Ok(inst && Seq(M(cp, "Ensure"), "AddComponent", "set_overrideSorting", "set_sortingOrder"),
           "Clans " + m.Assembly.Name.Version + ": ChatPanel.instance + eigenes Canvas (overrideSorting) -> Sortierung muss zur Laufzeit gelesen werden");
        Ok(Seq(M(cp, "UpdateVisibility"), "call:InventoryGui::IsVisible", "set_alpha", "set_blocksRaycasts"),
           "Clans: Panel bei offenem Inventar sichtbar und klickfest (darum ueber dem Schleiffenster, wenn tiefer sortiert)");
    }

    static void PovPaths(string ver, string path, bool opensCheck)
    {
        var m = ModuleDefinition.ReadModule(path);
        var w = m.GetType("PassiveTree.Gems.GemCutWindow");
        var bodies = new List<MethodDefinition>(w.Methods.Where(x => x.HasBody));
        foreach (var n in w.NestedTypes) bodies.AddRange(n.Methods.Where(x => x.HasBody));
        bool cut = bodies.Any(b => Seq(b, "ldfld:blank", "call:GemCut::Cut", "br", "call:GemCutWindow::Close"));
        bool raise = bodies.Any(b => Seq(b, "ldfld:blank", "call:GemCut::Raise", "br", "call:GemCutWindow::Close"));
        Ok(cut, "PoV " + ver + ": Schneiden = GemCut.Cut(blank, def), bei null Close");
        Ok(raise, "PoV " + ver + ": Heben = GemCut.Raise(blank, rr), bei null Close");
        var fill = w.Methods.First(x => x.Name == "Fill");
        Ok(Seq(fill, "call:GemCut::RaisableFor", "ldc.i4.4", "call:Enumerable::Take"), "PoV " + ver + ": RaisableFor(..).Take(4)");
        bool pred = bodies.Any(b => Seq(b, "ldfld:Hidden", "ldfld:uncut", "call:GemItems::Opens"));
        Ok(pred, "PoV " + ver + ": Kandidaten = !Hidden && GemItems.Opens(uncut, d)");
        Ok(w.Fields.Any(f => f.Name == "canvas" && f.FieldType.Name == "Canvas") &&
           Seq(fill, "ldfld:canvas", "call:Mathf::Max", "add", "set_sortingOrder"),
           "PoV " + ver + ": Fill setzt canvas.sortingOrder = Max(Inventar, 600) + 30 (vor unserem Postfix)");
        var cat = m.GetType("PassiveTree.Gems.GemCatalog");
        var value = cat.Methods.First(x => x.Name == "Value" && x.Parameters.Count == 3);
        string cctor = string.Join(" ", cat.Methods.First(x => x.Name == ".cctor").Body.Instructions.Select(i => "" + i.Operand));
        Ok(Seq(value, "ldfld:GemDef::Fixed", "ldfld:GemDef::Grows", "ldsfld:GemCatalog::rankFree", "call:GemCatalog::Rank") &&
           cctor.Contains("speed") && cctor.Contains("rankFree"),
           "PoV " + ver + ": Value laesst rankFree-Namen (u. a. 'speed') fest, ausser sie stehen in GemDef.Grows (Ursache Swift Steel/Fury)");
        if (!opensCheck) return;
        var items = m.GetType("PassiveTree.Gems.GemItems");
        var op = items.Methods.First(x => x.Name == "Opens");
        string il = string.Join(" ", op.Body.Instructions.Select(i => i.OpCode.Name + " " + i.Operand));
        Ok(il.Contains("PT_GemUncutTrigger") && il.Contains("PT_GemUncutSupport") && il.Contains("PT_GemUncutEffect") &&
           op.Body.Instructions.Count(i => i.OpCode.Code == Code.Ldfld && ("" + i.Operand).Contains("GemDef::Role")) == 5,
           "PoV " + ver + ": Opens prueft drei Rohsteine ueber Role (Effect 1/3/4, Support 2, Trigger 0)");
    }

    // (10) 2.0.10: Wirkung und Tooltip rufen dieselben Funktionen (unser IL)
    // (11) Name der Zeile: Konstanten, IL von SupportedByText, kein alter Schluessel/Text im ganzen Plugin
    static void NameIl(string plugin, Assembly asm)
    {
        Type pp = asm.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin", true);
        FieldInfo fk = pp.GetField("CompatibleSupportsKey", S), fe = pp.GetField("CompatibleSupportsEn", S);
        string key = fk != null ? (string)fk.GetRawConstantValue() : null, en = fe != null ? (string)fe.GetRawConstantValue() : null;
        Ok(key == "gem.prop.compatible-supports" && en == "Compatible supports",
           "Zeile 'Compatible supports' mit neuem Schluessel gem.prop.compatible-supports (" + key + " / " + en + ")");
        var mine = ModuleDefinition.ReadModule(plugin);
        var pt = mine.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin");
        var sbt = M(pt, "SupportedByText");
        Ok(Seq(sbt, "gem.prop.compatible-supports", "Compatible supports", "call:CwL", "ldstr: (", "ldstr:):</color> ") && Seq(M(pt, "RowsPostfix"), "call:AddSupportedBy"),
           "SupportedByText: CwL(gem.prop.compatible-supports, Compatible supports) + ' (n):', RowsPostfix -> AddSupportedBy (auch Quelle fuer SeneaLs Tooltip)");
        var all = new List<MethodDefinition>();
        Action<TypeDefinition> add = null;
        add = t => { all.AddRange(t.Methods.Where(x => x.HasBody)); foreach (var n in t.NestedTypes) add(n); };
        foreach (var t in mine.Types) add(t);
        var old = all.Where(m => m.Body.Instructions.Any(i => i.OpCode.Code == Code.Ldstr &&
            (((string)i.Operand).Contains("gem.prop.supportedby") || ((string)i.Operand).Contains("Supported by") || ((string)i.Operand) == "gem.ui.supported")))
            .Select(m => m.DeclaringType.Name + "." + m.Name).Distinct().ToList();
        Ok(old.Count == 0, "Kein alter Schluessel/Text 'Supported by' und nicht PoVs gem.ui.supported im Plugin (" + string.Join(",", old.ToArray()) + ")");
    }

    // PoVs eigene Zeile: Schluessel gem.ui.supported im PoV-IL, unser neuer Schluessel nicht in PoV und nicht in PoVs Sprachdateien
    static void NamePov(string ver, string path)
    {
        var pov = ModuleDefinition.ReadModule(path);
        bool has = false, ours = false;
        Action<TypeDefinition> scan = null;
        scan = t =>
        {
            foreach (var m in t.Methods.Where(x => x.HasBody))
                foreach (var i in m.Body.Instructions)
                    if (i.OpCode.Code == Code.Ldstr)
                    {
                        var s = (string)i.Operand;
                        if (s == "gem.ui.supported") has = true;
                        if (s.Contains("compatible-supports") || s.Contains("Compatible supports")) ours = true;
                    }
            foreach (var n in t.NestedTypes) scan(n);
        };
        foreach (var t in pov.Types) scan(t);
        string loc = Path.Combine(Path.GetDirectoryName(path), "Localization");
        int files = 0, hits = 0, povKey = 0;
        if (Directory.Exists(loc))
            foreach (var f in Directory.GetFiles(loc, "*.txt"))
            {
                files++;
                foreach (var l in File.ReadAllLines(f))
                {
                    if (l.StartsWith("@gem.prop.compatible-supports") || l.StartsWith("@gem.prop.supportedby")) hits++;
                    if (l.StartsWith("@gem.ui.supported")) povKey++;
                }
            }
        // 2.4.5: PoV 7.5.1 hat seine "Supported by"-Zeile ganz entfernt (kein gem.ui.supported im IL und in keiner Sprachdatei).
        // Unsere Zeile "Compatible supports (n)" haengt nicht davon ab (AddSupportedBy haengt sie an GemText.Rows an). Gilt nur,
        // wenn der Schluessel konsistent weg ist; ein halber Stand (IL weg, Sprachdatei da oder umgekehrt) bleibt FALSCH.
        bool gone = !has && povKey == 0 && files > 0;
        Ok((has || gone) && !ours && hits == 0, "PoV " + ver + ": " + (gone ? "keine eigene 'Supported by'-Zeile mehr (ab 7.5.1, gem.ui.supported in IL und Sprachdateien weg)"
           : "eigene Zeile ueber gem.ui.supported") + ", kein 'Compatible supports' in PoV, " + files + " Sprachdateien ohne unseren alten/neuen Schluessel (" + hits + ")");
    }

    static void NowIl(string plugin)
    {
        var mine = ModuleDefinition.ReadModule(plugin);
        var pt = mine.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin");
        var all = new List<MethodDefinition>();
        Action<TypeDefinition> add = null;
        add = t => { all.AddRange(t.Methods.Where(x => x.HasBody)); foreach (var n in t.NestedTypes) add(n); };
        foreach (var t in mine.Types) add(t);
        Func<string, int, List<string>> callersN = (name, np) => all.Where(m => m.Body.Instructions.Any(i =>
            (i.OpCode.Code == Code.Call || i.OpCode.Code == Code.Callvirt) && i.Operand is MethodReference &&
            ((MethodReference)i.Operand).DeclaringType.Name == "PoVGemLevelsPlugin" && ((MethodReference)i.Operand).Name == name &&
            (np < 0 || ((MethodReference)i.Operand).Parameters.Count == np)))
            .Select(m => m.Name).Distinct().ToList();
        Func<string, List<string>> callers = name => callersN(name, -1);
        var v = callersN("V", 3); // V(def, param, rank); V(float, float) ist eine Optik-Hilfe
        Ok(v.Count == 1 && v[0] == "FxNow", "Effekte: rangabhaengige Werte (GemCatalog.Value ueber V) liest nur FxNow (" + string.Join(",", v.ToArray()) + ")");
        var fx = callers("FxNow");
        // 2.3: Heilungen laufen ueber FxHealSent (FxNow ohne die Heilungs-Wirkung, die PoV beim Empfaenger anwendet)
        if (fx.Contains("FxHealSent")) fx.AddRange(callers("FxHealSent").Where(x => !fx.Contains(x)).ToList());
        var want = new[] { "RunOwn", "Skyfall", "BogBreath", "SummonPup", "RavensCry", "RuneWard", "BloodDraught", "SwiftFury", "Rift",
                           "HailOfShafts", "SummonBlades", "ThrowStars", "SummonBows", "TryNow" };
        Ok(want.All(fx.Contains), "Alle 13 Effekt-Wirkungen und der Tooltip (TryNow) rufen FxNow (" + string.Join(",", fx.ToArray()) + ")");
        var an = callers("AuraNow");
        var zn = callers("ZoneNow");
        Ok(new[] { "PulsePostfix", "ZoneNow", "TryNow", "PovAuraNow" }.All(an.Contains) && zn.Contains("ZonePulse") && zn.Contains("TryNow") &&
           !Seq(M(pt, "PulsePostfix"), "ldsfld:mDefP"),
           "Eigene Auren: Puls (PulsePostfix, ZonePulse) und Tooltip (TryNow) rechnen mit AuraNow/ZoneNow, kein eigenes GemDef.P im Puls");
        Ok(Seq(M(pt, "RowsPostfix"), "call:AddNow") && Seq(M(pt, "ValueNowPostfix"), "call:TryNow") &&
           all.Any(x => x.Name.Contains("InitNow") && Strings(x).Contains("ValueNowPostfix")) &&
           Seq(M(pt, "NowDescribe"), "stsfld:nowCtx", "ldsfld:mNowDescribe", "Invoke", "stsfld:nowCtx"),
           "Tooltip: RowsPostfix -> AddNow; zweite Beschreibung nur mit Kontext; GemCatalog.Value-Postfix -> TryNow");
    }

    // (10) 2.0.10: PoVs Aura-Formel (IL): Strength und die Werte der vier PoV-Auren im Puls
    static void NowPov(string ver, string path)
    {
        var m = ModuleDefinition.ReadModule(path);
        var au = m.GetType("PassiveTree.Gems.GemAuras");
        var st = au.Methods.First(x => x.Name == "Strength" && x.Parameters.Count == 1);
        // 2.4.0: PoV 7.4.0 hat den ersten Teil nach GemAuras.EffectStrength gezogen; die Formel ist dieselbe
        var est = au.Methods.FirstOrDefault(x => x.Name == "EffectStrength" && x.Parameters.Count == 1);
        bool split = est != null && Seq(est, "call:GemCast::With", "call:Auras::Strength", "ldfld:SupportMods::EffectInc", "add", "mul") &&
                     Seq(st, "call:GemAuras::EffectStrength", "get_Rank", "call:GemCatalog::Rank", "mul");
        Ok(split || Seq(st, "call:GemCast::With", "call:Auras::Strength", "ldfld:SupportMods::EffectInc", "add", "mul", "get_Rank", "call:GemCatalog::Rank", "mul"),
           "PoV " + ver + ": GemAuras.Strength = Auras.Strength(GemCast.With(node)) x (1 + Supports EffectInc) x Rank(1, node.Rank)" + (split ? " (ueber EffectStrength)" : ""));
        var pulse = au.Methods.First(x => x.Name == "Pulse" && x.Parameters.Count == 1);
        var ins = pulse.Body.Instructions.ToList();
        int si = ins.FindIndex(i => i.OpCode.Code == Code.Call && ("" + i.Operand).Contains("GemAuras::Strength"));
        var sv = si >= 0 && si + 1 < ins.Count ? Var(pulse, ins[si + 1], true) : null;
        var ids = Strings(pulse);
        bool idsOk = new[] { "rune-aura", "endurance-aura", "renewal-aura", "poison-aura" }.All(ids.Contains);
        bool plain = sv != null && PxS(pulse, ins, sv, "shield", false) && PxS(pulse, ins, sv, "more", false) && PxS(pulse, ins, sv, "regen", false);
        bool poison = sv != null && PxS(pulse, ins, sv, "dps", true) && Seq(pulse, "ldstr:dps", "call:GemCast::Periodic");
        Ok(idsOk && plain && poison,
           "PoV " + ver + ": Pulse rechnet Rune 'shield', Endurance 'more', Renewal 'regen' = P x Strength, Poison 'dps' x Puls x Strength -> GemCast.Periodic");
        var cast = m.GetType("PassiveTree.Gems.GemCast");
        var text = m.GetType("PassiveTree.Gems.GemText");
        Ok(cast.Methods.Any(x => x.Name == "get_S") && text.Methods.Any(x => x.Name == "CellOf") &&
           m.GetType("PassiveTree.Gems.GemCatalog").Methods.Any(x => x.Name == "Describe" && x.Parameters.Count == 3) &&
           Seq(text.Methods.First(x => x.Name == "Rows"), "call:GemLevels::Working", "call:GemCatalog::Describe"),
           "PoV " + ver + ": Rows beschreibt mit Describe(def, Working(Rang), true); CellOf, GemCast.S vorhanden");
    }

    // ldstr param; callvirt GemDef::P; [ldloc.0; mul;] ldloc <Strength>; mul (unmittelbar hintereinander)
    static bool PxS(MethodDefinition m, List<Instruction> ins, VariableDefinition sv, string param, bool pulse)
    {
        for (int i = 0; i + 3 < ins.Count; i++)
        {
            if (ins[i].OpCode.Code != Code.Ldstr || (string)ins[i].Operand != param || !("" + ins[i + 1].Operand).Contains("GemDef::P")) continue;
            int k = i + 2;
            if (pulse)
            {
                if (k + 1 >= ins.Count || Var(m, ins[k], false) != m.Body.Variables[0] || ins[k + 1].OpCode.Code != Code.Mul) continue;
                k += 2;
            }
            if (k + 1 < ins.Count && Var(m, ins[k], false) == sv && ins[k + 1].OpCode.Code == Code.Mul) return true;
        }
        return false;
    }

    // Lokale Variable eines stloc (store = true) oder ldloc
    static VariableDefinition Var(MethodDefinition m, Instruction i, bool store)
    {
        var vars = m.Body.Variables;
        switch (i.OpCode.Code)
        {
            case Code.Stloc_0: return store ? vars[0] : null;
            case Code.Stloc_1: return store ? vars[1] : null;
            case Code.Stloc_2: return store ? vars[2] : null;
            case Code.Stloc_3: return store ? vars[3] : null;
            case Code.Stloc: case Code.Stloc_S: return store ? (VariableDefinition)i.Operand : null;
            case Code.Ldloc_0: return store ? null : vars[0];
            case Code.Ldloc_1: return store ? null : vars[1];
            case Code.Ldloc_2: return store ? null : vars[2];
            case Code.Ldloc_3: return store ? null : vars[3];
            case Code.Ldloc: case Code.Ldloc_S: return store ? null : (VariableDefinition)i.Operand;
        }
        return null;
    }

    static MethodDefinition M(TypeDefinition t, string n) { return t.Methods.First(x => x.Name == n); }

    static List<string> Strings(MethodDefinition m)
    {
        var l = new List<string>();
        foreach (var i in m.Body.Instructions) if (i.OpCode.Code == Code.Ldstr) l.Add((string)i.Operand);
        return l;
    }

    // Folge von Mustern in Reihenfolge ("opcode:operand-Teil", "Teil" = nur Operand/Opcode enthaelt)
    static bool Seq(MethodDefinition m, params string[] pats)
    {
        int k = 0;
        foreach (var i in m.Body.Instructions)
        {
            if (k >= pats.Length) break;
            string pat = pats[k], op = i.OpCode.Name, arg = "" + i.Operand;
            int c = pat.IndexOf(':');
            bool hit = c > 0 ? op.StartsWith(pat.Substring(0, c)) && arg.Contains(pat.Substring(c + 1)) : (op.StartsWith(pat) || arg.Contains(pat));
            if (hit) k++;
        }
        return k >= pats.Length;
    }

    static void Ok(bool b, string what) { cases++; if (!b) bad++; Console.WriteLine((b ? "  ok   " : "  FAIL ") + what); }

    static Assembly Resolve(object s, ResolveEventArgs e)
    {
        string n = new AssemblyName(e.Name).Name + ".dll";
        foreach (string d in dirs) { string f = Path.Combine(d, n); if (File.Exists(f)) return Assembly.LoadFrom(f); }
        return null;
    }
}

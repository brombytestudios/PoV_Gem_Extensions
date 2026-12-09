// PoV Gem Extensions 2.4.0: Offline-Test der Umstellung der Magic_Supremacy-Stab-Gems (PoVGemLevels.MsMigrate.cs).
// Startet nichts vom Spiel, nimmt keine echten Spielstaende: alle Staende sind hier von Hand nachgebaut.
// Getestet wird der Kern AUS DER GEBAUTEN DLL (Senfdeckel.PoVGemLevels.MsMigrate), nicht eine Kopie der Quelle.
// Teil A (rein): der Kern auf nachgebauten Profil-Woerterbuechern, darunter B1 (Reihe mit Trigger), W1 (Kern wirft: nichts
//   geaendert), W2 (nur Schema v1), Wiederholbarkeit Zeichen fuer Zeichen, "kein Gem geht verloren".
// Teil B (mit PoVs echtem BoardState.Parse/Serialize und Gem Rows 2.1.3 Migration.BeforeLoad/AfterLoad und RowRules.Check):
//   was PoV und Gem Rows mit dem Stand tun - ohne Umstellung, mit Umstellung, und im Zustand NACH PoVs Abgleich (Ersatz-Gem
//   im alten Sockel bzw. in der Ablage). GemInstance.Parse ist wie in der Gem-Rows-Suite ersetzt (GemCatalog laedt ausserhalb
//   von Unity nicht): bekannte Test-Gems werden gelesen, unbekannte Ids liefern null wie bei PoV (GemCatalog.Find == null).
// Aufruf: MsMigrateTest.exe <PoVGemLevels.dll> <PoVGemRows.dll> <PoV-DLL> <Suchordner...>
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Senfdeckel.PoVGemLevels;
using Senfdeckel.PoVGemRows;

public static class MsMigrateTest
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static int bad, cases;
    internal static readonly Dictionary<string, object> Defs = new Dictionary<string, object>();

    static int Main(string[] args)
    {
        for (int i = 0; i < args.Length; i++) dirs.Add(Directory.Exists(args[i]) ? args[i] : Path.GetDirectoryName(Path.GetFullPath(args[i])));
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        return Body(args);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string[] args)
    {
        try { PartA(); }
        catch (Exception e) { System.Console.WriteLine("  FALSCH Ausnahme Teil A: " + e); bad++; }
        try { PartB(args); }
        catch (Exception e) { System.Console.WriteLine("  FALSCH Ausnahme Teil B: " + e); bad++; }
        System.Console.WriteLine(cases + " Faelle, " + bad + " FALSCH");
        return bad == 0 ? 0 : 1;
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

    static void Ok(bool ok, string what) { cases++; if (!ok) bad++; System.Console.WriteLine((ok ? "  ok   " : "  FALSCH ") + what); }

    // ------------------------------------------------------------------ nachgebaute Staende
    const string U1 = "11111111111111111111111111111111", U2 = "22222222222222222222222222222222", U3 = "33333333333333333333333333333333";
    const string Spore = "senf-granted-spore-cap", Halo = "senf-granted-ember-halo", Rime = "spell-rime-volley";
    const string Mush = "StaffMushroomcallerMushroom_DO", Ring = "StaffFirecallerRing_DO", Frost = "StaffFrostcallerShotgun_DO";
    static string Granted(string def, string uid, int rank) { return def + "~i:" + uid + ":" + def + "~" + rank + "~2"; }
    static string Gem(string def, int n, int rank) { return def + "~" + (0x1000000000000000L + n).ToString("x16") + "~" + rank + "~2"; }

    // Rollen wie PoVs Katalog (0 Trigger, 1 Effekt, 2 Support, 4 Technik); unbekannt = -1
    static int Role(string id)
    {
        if (id == "wide" || id == "far") return 2;
        if (id == "activate-hit") return 0;
        if (id == "spell-area" || id == Rime) return 1;
        if (id.StartsWith("addon-weapon-", StringComparison.Ordinal)) return 4;
        return -1;
    }

    // Reihe 0: verliehener Gem im Haupt-Sockel, Support daneben; mit trigger = true zusaetzlich ein Meta-Trigger (Input in beide
    // Richtungen), On gesetzt. Reihe 1: eigener Zauber mit Support (darf sich nie aendern). Ablage: zweiter verliehener Gem.
    static string Board(bool wornInRow, bool trigger)
    {
        var cells = new List<string>();
        if (wornInRow) cells.Add("r0s0=" + Granted(Spore, U1, 3));
        cells.Add("r0s1=" + Gem("wide", 1, 5));
        if (trigger) cells.Add("r0s2=" + Gem("activate-hit", 2, 5));
        cells.Add("r1s0=" + Gem("spell-area", 3, 7));
        cells.Add("r1s1=" + Gem("wide", 4, 5));
        cells.Add("home:" + Halo + "@" + U2 + "=" + Granted(Halo, U2, 9));
        string input = wornInRow && trigger ? "r0s0=r0s2;r1s0=r0s0" : wornInRow ? "r1s0=r0s0" : "";
        string on = wornInRow ? "r0s0,r1s0" : "r1s0";
        return "v1|42|r0s1,r0s2,r1s1|" + string.Join(";", cells.ToArray()) + "|" + input + "|" + on + "|req1,req2";
    }

    static Dictionary<string, string> Player(bool wornInRow, bool trigger, bool hotbar)
    {
        var d = new Dictionary<string, string>();
        d["pt.gb"] = Board(wornInRow, trigger);
        d["senfdeckel.gemrows.board"] = Board(wornInRow, trigger);
        d["senfdeckel.gemrows.v"] = "1";
        d["senfdeckel.gemrows.reset2"] = "1";
        d["senfdeckel.gemrows.unlock"] = "v1|Col1,Col2";
        if (hotbar) d["pt.hb"] = "0=" + Spore + "~i:" + U1 + ":" + Spore + ";2=spell-area~" + (0x1000000000000003L).ToString("x16") + ";5=" + Rime + "~i:" + U2 + "x:" + Rime;
        d["senfdeckel.gemlevels"] = (0x1000000000000001L).ToString("x16") + "=1234.5;";
        d["senfdeckel.gemgrant"] = (0x1000000000000001L).ToString("x16") + "=9;";
        return d;
    }

    static MsItem Staff(string prefab, string uid, string oldCell)
    {
        var it = new MsItem { Prefab = prefab, Data = new Dictionary<string, string>(), TopRow = true };
        it.Data["pt.uid"] = uid;
        string old = MsMigrate.OldOf(prefab);
        if (oldCell != null && old != null) it.Data["pt.gcell:" + old] = oldCell;
        return it;
    }

    // 2.4.2 (W1): PoVs Loot-Huelle wie GearEnvelope.Encode: int32 Format, Guid, Herkunft, Item-Level, 0 Affixe, Erweiterungen, 0 Bloecke
    static string Envelope(string guid, int format)
    {
        using (var ms = new MemoryStream())
        using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8))
        {
            w.Write(format); w.Write(guid); w.Write("drop"); w.Write(12); w.Write(0); w.Write(""); w.Write(0);
            w.Flush();
            return Convert.ToBase64String(ms.ToArray());
        }
    }

    // Stab mit Huelle (gewuerfelte Affixe) und OHNE pt.uid: so traegt ihn PoV, wenn die Huelle vor dem ersten Verleihen da war
    static MsItem GearStaff(string prefab, string guid)
    {
        var it = new MsItem { Prefab = prefab, Data = new Dictionary<string, string>(), TopRow = true };
        it.Data["pt.gear"] = Envelope(guid, 2);
        return it;
    }

    static string Sec(string raw, int i) { string[] p = raw.Split('|'); return i < p.Length ? p[i] : null; }
    static string NewKey(string prefab) { return "pt.gcell:" + MsMigrate.NewId(prefab, true); }
    static Dictionary<string, string> Copy(Dictionary<string, string> d) { return new Dictionary<string, string>(d); }

    static bool Same(Dictionary<string, string> a, Dictionary<string, string> b)
    {
        if (a.Count != b.Count) return false;
        foreach (KeyValuePair<string, string> kv in a) { string v; if (!b.TryGetValue(kv.Key, out v) || v != kv.Value) return false; }
        return true;
    }

    // Alle Gem-Rohtexte eines Stands, die NICHT zu einem alten Stab-Gem gehoeren (Board, Reihen-Sicherung, Gem-Inventar, wartend)
    static List<string> ForeignRaws(Dictionary<string, string> d)
    {
        var all = new List<string>();
        foreach (string key in new[] { "pt.gb", "senfdeckel.gemrows.board" })
        {
            string v;
            if (!d.TryGetValue(key, out v)) continue;
            string[] p = v.Split('|');
            if (p.Length < 6) continue;
            foreach (string e in p[3].Split(';'))
            {
                int eq = e.IndexOf('=');
                if (eq > 0 && !e.Substring(eq + 1).StartsWith(MsMigrate.OldPrefix, StringComparison.Ordinal)) all.Add(key + ":" + e);
            }
        }
        foreach (string key in new[] { "senfdeckel.gemrows.stash", "senfdeckel.gemrows.pending" })
        {
            string v;
            if (!d.TryGetValue(key, out v)) continue;
            foreach (string e in v.Split('|')) if (e.IndexOf('~') > 0 && !e.StartsWith(MsMigrate.OldPrefix, StringComparison.Ordinal)) all.Add(key + ":" + e);
        }
        all.Sort(StringComparer.Ordinal);
        return all;
    }

    static bool SameList(List<string> a, List<string> b)
    {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
        return true;
    }

    // ------------------------------------------------------------------ Teil A
    static void PartA()
    {
        System.Console.WriteLine("Teil A: Kern MsMigrate aus der DLL (rein)");
        Ok(MsMigrate.NewId(Mush, true) == "addon-weapon-2b78a18d9db1f22dbc0b4bff-attack" &&
           MsMigrate.NewId("BowFrostcallerIce_DO", false) == "addon-weapon-952c2718df0c39188a462709-alternate", "NewId wie PoVs ImportedWeaponSkills.Id (SHA256, 12 Byte)");
        Ok(MsMigrate.Old.Length == 16, "16 Waffen in der Tabelle");
        int row, slot;
        Ok(MsMigrate.RowCell("r0s0", out row, out slot) && row == 0 && slot == 0 && MsMigrate.RowCell("r12s6", out row, out slot) && row == 12 && slot == 6 &&
           !MsMigrate.RowCell("ra0", out row, out slot) && !MsMigrate.RowCell("rb3", out row, out slot) && !MsMigrate.RowCell("home:x@y", out row, out slot) &&
           !MsMigrate.RowCell("c12", out row, out slot) && !MsMigrate.RowCell("r1s", out row, out slot) && !MsMigrate.RowCell("rs0", out row, out slot) &&
           !MsMigrate.RowCell("r1s0x", out row, out slot) && !MsMigrate.RowCell(null, out row, out slot),
           "RowCell erkennt nur Gem Rows' Reihen-Zellen r<n>s<k> (nicht ra/rb, Ablage, Hex-Zellen)");

        // A1) Stab getragen, Gem im Haupt-Sockel, NUR ein Support daneben, Hotbar-Bindung: Platz geht an PoVs Hauptangriff-Gem
        var p = Player(true, false, true);
        var items = new List<MsItem> { Staff(Mush, U1, "r0s0"), Staff(Ring, U2, "") };
        string before = p["pt.gb"];
        List<string> foreign0 = ForeignRaws(p);
        var keys0 = new HashSet<string>(p.Keys);
        MsMigrateResult r = MsMigrate.Run(p, items, Role);
        System.Console.WriteLine("    " + r.LogLine("Probe"));
        string gb = p["pt.gb"];
        Ok(r.Cells == 1 && r.HomeCells == 1 && r.Inputs == 1 && r.Ons == 1, "A1 Zaehler: 1 Reihen-Zelle, 1 Ablage, 1 Input, 1 On");
        Ok(gb.IndexOf("senf-granted-", StringComparison.Ordinal) < 0, "A1 kein senf-granted mehr im Board");
        Ok(Sec(gb, 0) == "v1" && Sec(gb, 1) == "42" && Sec(gb, 2) == Sec(before, 2) && Sec(gb, 6) == "req1,req2", "A1 Schema, Revision, Unlocked und Receipts unveraendert");
        Ok(Sec(gb, 3) == "r0s1=" + Gem("wide", 1, 5) + ";r1s0=" + Gem("spell-area", 3, 7) + ";r1s1=" + Gem("wide", 4, 5),
           "A1 alle anderen Gems (Support, zweite Reihe) stehen unveraendert in ihren Zellen");
        Ok(Sec(gb, 4) == "" && Sec(gb, 5) == "r1s0", "A1 Input auf die Zelle und On der Zelle entfernt, fremdes On bleibt");
        Ok(p["senfdeckel.gemrows.board"] == gb && r.BackupCells == 2, "A1 Reihen-Sicherung gleich bereinigt");
        Ok(r.Binds == 1 && p["pt.hb"] == "2=spell-area~" + (0x1000000000000003L).ToString("x16") + ";5=" + Rime + "~i:" + U2 + "x:" + Rime,
           "A1 Hotbar: nur die Bindung an den alten Gem entfernt");
        Ok(r.XpKeys == 0 && p["senfdeckel.gemlevels"].Length > 0, "A1 eigene XP-Eintraege unberuehrt");
        string a = NewKey(Mush), b = "pt.gcell:" + MsMigrate.NewId(Mush, false);
        Ok(r.ItemKeys == 1 && r.TriggerRows == 0 && items[0].Data[a] == "r0s0" && !items[0].Data.ContainsKey(b) && items[0].Data.ContainsKey("pt.gcell:" + Spore),
           "A1 Stab 1: Platz r0s0 nur an den Hauptangriff-Gem weitergegeben, alter Schluessel bleibt");
        Ok(items[1].Data.Count == 2, "A1 Stab 2 (Gem lag in der Ablage): keine neuen Schluessel");
        Ok(r.Places.Count == 1 && r.Places[0].State == MsPlace.Handed && r.Places[0].Cell == "r0s0", "A1 ein Platz gemeldet: weitergegeben");
        Ok(SameList(foreign0, ForeignRaws(p)), "A1 kein fremder Gem veraendert, verschoben oder verloren (" + foreign0.Count + " Rohtexte gleich)");
        var added = new List<string>();
        foreach (string k in p.Keys) if (!keys0.Contains(k)) added.Add(k);
        added.Sort(StringComparer.Ordinal);
        Ok(string.Join(",", added.ToArray()) == MsMigrate.SafeKey + "," + MsMigrate.SafeKey + ".gb," + MsMigrate.SafeKey + ".hb" && r.Backup,
           "A1 neu im Profil sind nur die drei Sicherungs-Schluessel");

        // A2) zweimal hintereinander: kein Zeichen aendert sich
        var snap = Copy(p);
        var snapItem = Copy(items[0].Data);
        MsMigrateResult r2 = MsMigrate.Run(p, items, Role);
        Ok(!r2.Changed && !r2.Backup && Same(snap, p) && Same(snapItem, items[0].Data) && r2.Places.Count == 0, "A2 zweiter Lauf aendert nichts (Zaehler alle 0, Profil und Item Zeichen fuer Zeichen gleich)");
        Ok(p[MsMigrate.SafeKey + ".gb"] == before && p[MsMigrate.SafeKey + ".hb"].StartsWith("0=" + Spore, StringComparison.Ordinal) && p[MsMigrate.SafeKey].StartsWith("v1|", StringComparison.Ordinal),
           "A2 Sicherung der Rohtexte von vor der Umstellung liegt im Profil und bleibt beim zweiten Lauf stehen");

        // A3) B1: Reihe mit Trigger -> alter Gem weg, Trigger und Support bleiben, der Platz wird NICHT weitergegeben
        var pt = Player(true, true, true);
        var itemsT = new List<MsItem> { Staff(Mush, U1, "r0s0") };
        List<string> foreignT = ForeignRaws(pt);
        MsMigrateResult rt = MsMigrate.Run(pt, itemsT, Role);
        System.Console.WriteLine("    " + rt.LogLine("Probe"));
        Ok(rt.Cells == 1 && rt.Inputs == 2 && rt.Ons == 1 && rt.TriggerRows == 1 && rt.ItemKeys == 0, "A3 Reihe mit Trigger: Zelle, 2 Input, 1 On entfernt; 1 Platz zurueckgehalten, 0 weitergegeben");
        Ok(!itemsT[0].Data.ContainsKey(NewKey(Mush)) && itemsT[0].Data.Count == 2, "A3 kein pt.gcell fuer PoVs Gem am Stab: PoV legt ihn in die Ablage");
        Ok(Sec(pt["pt.gb"], 3).StartsWith("r0s1=" + Gem("wide", 1, 5) + ";r0s2=" + Gem("activate-hit", 2, 5) + ";", StringComparison.Ordinal) && SameList(foreignT, ForeignRaws(pt)),
           "A3 Support und Trigger bleiben in ihren Zellen");
        Ok(rt.Places.Count == 1 && rt.Places[0].State == MsPlace.TriggerRow && rt.Places[0].Why.IndexOf("activate-hit", StringComparison.Ordinal) >= 0, "A3 Grund genannt: " + rt.Places[0].Why);
        var snapT = Copy(pt);
        MsMigrateResult rt2 = MsMigrate.Run(pt, itemsT, Role);
        Ok(!rt2.Changed && Same(snapT, pt) && rt2.TriggerRows == 0, "A3 zweiter Lauf: nichts mehr zu tun, auch kein zurueckgehaltener Platz mehr");

        // A4) Sockel-Gem mit unbekannter Rolle (Katalog kennt ihn nicht) oder ohne Rollen-Auskunft: gilt als Hindernis
        var pu = Player(true, false, false);
        pu["pt.gb"] = pu["pt.gb"].Replace("r0s1=" + Gem("wide", 1, 5), "r0s1=" + Gem("irgendwas", 1, 5));
        var itemsU = new List<MsItem> { Staff(Mush, U1, "r0s0") };
        MsMigrateResult ru = MsMigrate.Run(pu, itemsU, Role);
        Ok(ru.BlockedRows == 1 && ru.TriggerRows == 0 && ru.ItemKeys == 0 && !itemsU[0].Data.ContainsKey(NewKey(Mush)), "A4 unbekannter Gem im Sockel: Platz nicht weitergegeben (vorsichtig; 2.4.2: zaehlt als Reihe mit anderem Gem)");
        var pn = Player(true, false, false);
        var itemsN = new List<MsItem> { Staff(Mush, U1, "r0s0") };
        MsMigrateResult rn = MsMigrate.Run(pn, itemsN, null);
        Ok(rn.Cells == 1 && rn.BlockedRows == 1 && rn.ItemKeys == 0, "A4 ohne Rollen-Auskunft: aufgeraeumt wird, weitergegeben nichts");

        // A5) Stab nicht getragen (Kiste): Board ohne verliehenen Gem, keine Items
        var q = Player(false, false, false);
        q["pt.gb"] = q["pt.gb"].Replace(";home:" + Halo + "@" + U2 + "=" + Granted(Halo, U2, 9), "");
        q["senfdeckel.gemrows.board"] = q["pt.gb"];
        var snapQ = Copy(q);
        MsMigrateResult r3 = MsMigrate.Run(q, new List<MsItem>(), Role);
        Ok(!r3.Changed && Same(snapQ, q) && !q.ContainsKey(MsMigrate.SafeKey), "A5 Stab in der Kiste: nichts zu tun, Profil Zeichen fuer Zeichen gleich, keine Sicherung");

        // A6) Stab im Inventar, aber sein Gem liegt nicht auf dem Board (nicht in der obersten Reihe): kein Platz auf Vorrat
        var it6 = Staff("StaffLightcallerSphere_DO", U3, "r1s0");
        it6.TopRow = false;
        var snap6 = Copy(it6.Data);
        MsMigrateResult r6a = MsMigrate.Run(Copy(q), new List<MsItem> { it6 }, Role);
        Ok(r6a.ItemKeys == 0 && r6a.Places.Count == 0 && Same(snap6, it6.Data), "A6 Gem nicht auf dem Board: gemerkter alter Platz wird nicht auf Vorrat weitergegeben (koennte spaeter neben einem Trigger landen)");

        // A7) Anschluss an einen PoV-Zauber (Frostspike, Rime Volley): Bindung nur weg, wenn die Waffe mit dieser UID im Inventar
        //     liegt; Platz weitergegeben, wenn der Zauber im Haupt-Sockel liegt (PoVs Abgleich tauscht die Zelle selbst)
        var p7 = new Dictionary<string, string>();
        p7["pt.gb"] = "v1|7|r2s1|r2s0=" + Granted(Rime, U1, 4) + ";r2s1=" + Gem("far", 5, 5) + "|||";
        p7["pt.hb"] = "1=" + Rime + "~i:" + U1 + ":" + Rime + ";3=" + Rime + "~i:" + U2 + ":" + Rime;
        var it7 = Staff(Frost, U1, "r2s0");
        MsMigrateResult r7 = MsMigrate.Run(p7, new List<MsItem> { it7 }, Role);
        Ok(r7.Binds == 1 && p7["pt.hb"] == "3=" + Rime + "~i:" + U2 + ":" + Rime, "A7 Frostspike im Inventar: seine Bindung weg, die eines PoV-Stabs bleibt");
        Ok(r7.Cells == 0 && p7["pt.gb"].IndexOf(Granted(Rime, U1, 4), StringComparison.Ordinal) > 0, "A7 der PoV-Zauber bleibt auf dem Board (PoVs eigener Abgleich nimmt ihn)");
        Ok(r7.ItemKeys == 1 && it7.Data[NewKey(Frost)] == "r2s0", "A7 Platz des Rime Volley an PoVs Hauptangriff-Gem weitergegeben");
        Ok(p7.ContainsKey(MsMigrate.SafeKey) && p7[MsMigrate.SafeKey + ".hb"].StartsWith("1=" + Rime, StringComparison.Ordinal), "A7 Sicherung wegen der Hotbar-Aenderung");
        var snap7 = Copy(p7); var snap7i = Copy(it7.Data);
        MsMigrateResult r7b = MsMigrate.Run(p7, new List<MsItem> { it7 }, Role);
        Ok(!r7b.Changed && Same(snap7, p7) && Same(snap7i, it7.Data), "A7 zweiter Lauf (Zauber noch auf dem Board): nichts aendert sich");
        // nur ein Item-Schluessel aendert sich: keine Sicherung noetig (Board und Hotbar gleich)
        var p7c = new Dictionary<string, string>();
        p7c["pt.gb"] = "v1|7|r2s1|r2s0=" + Granted(Rime, U1, 4) + "|||";
        var it7c = Staff(Frost, U1, "r2s0");
        MsMigrateResult r7c = MsMigrate.Run(p7c, new List<MsItem> { it7c }, Role);
        Ok(r7c.ItemKeys == 1 && r7c.Changed && !r7c.Backup && !p7c.ContainsKey(MsMigrate.SafeKey) && p7c.Count == 1, "A7 aendert sich nur ein Item-Schluessel, entsteht keine Sicherung");

        // A8) PoVs Ersatz-Gem liegt schon auf dem Board (Rueckweg auf 2.1.0 und wieder vor): Schluessel bleibt unberuehrt
        var p8 = new Dictionary<string, string>();
        string newId = MsMigrate.NewId(Mush, true);
        p8["pt.gb"] = "v1|7||r0s0=" + Granted(Spore, U1, 3) + ";home:" + newId + "@" + U1 + "=" + Granted(newId, U1, 1) + "|||";
        var it8 = Staff(Mush, U1, "r0s0");
        it8.Data[NewKey(Mush)] = "";
        MsMigrateResult r8 = MsMigrate.Run(p8, new List<MsItem> { it8 }, Role);
        Ok(r8.Cells == 1 && r8.ItemKeys == 0 && r8.OtherPlaces == 1 && it8.Data[NewKey(Mush)] == "" && p8["pt.gb"].IndexOf(newId, StringComparison.Ordinal) > 0,
           "A8 PoVs Gem liegt schon auf dem Board: alter Gem weg, PoVs Gem und sein Schluessel unberuehrt");
        // ... liegt er nicht auf dem Board, aber ein veralteter leerer Schluessel steht am Stab: der Platz wird neu gesetzt
        var p8b = new Dictionary<string, string>();
        p8b["pt.gb"] = "v1|7||r0s0=" + Granted(Spore, U1, 3) + "|||";
        var it8b = Staff(Mush, U1, "r0s0");
        it8b.Data[NewKey(Mush)] = "";
        MsMigrateResult r8b = MsMigrate.Run(p8b, new List<MsItem> { it8b }, Role);
        Ok(r8b.ItemKeys == 1 && it8b.Data[NewKey(Mush)] == "r0s0", "A8 veralteter leerer Schluessel, PoVs Gem nicht auf dem Board: Platz gesetzt");

        // A9) alter Gem liegt nicht im Haupt-Sockel einer Reihe (alte Hex-Zelle, Sockel 3): kein Platz
        var p9 = new Dictionary<string, string>();
        p9["pt.gb"] = "v1|7||c12=" + Granted(Spore, U1, 3) + ";r3s3=" + Granted(Halo, U2, 3) + "|||";
        var it9a = Staff(Mush, U1, "c12"); var it9b = Staff(Ring, U2, "r3s3");
        MsMigrateResult r9 = MsMigrate.Run(p9, new List<MsItem> { it9a, it9b }, Role);
        Ok(r9.Cells == 2 && r9.ItemKeys == 0 && r9.OtherPlaces == 2 && it9a.Data.Count == 2 && it9b.Data.Count == 2, "A9 alter Gem ausserhalb eines Haupt-Sockels: aufgeraeumt, kein Platz weitergegeben");

        // A10) zwei Staebe derselben Art: jeder seine UID, jeder sein Platz
        var p10 = new Dictionary<string, string>();
        p10["pt.gb"] = "v1|7||r0s0=" + Granted(Spore, U1, 3) + ";r4s0=" + Granted(Spore, U2, 5) + ";r4s1=" + Gem("wide", 6, 5) + "|||";
        var i10a = Staff(Mush, U1, "r0s0"); var i10b = Staff(Mush, U2, "r4s0");
        MsMigrateResult r10 = MsMigrate.Run(p10, new List<MsItem> { i10a, i10b }, Role);
        Ok(r10.Cells == 2 && r10.ItemKeys == 2 && i10a.Data[NewKey(Mush)] == "r0s0" && i10b.Data[NewKey(Mush)] == "r4s0", "A10 zwei Staebe derselben Art: je eigener Platz");

        // A11) W2: nur Schema v1. Anderes Schema, Unlesbares und Leeres bleiben, wie sie sind - auch Hotbar und Items
        foreach (string odd in new[] { "v2|42||r0s0=" + Granted(Spore, U1, 3) + "|||", "kaputt|" + Spore, "v1|zu|kurz", "V1|42||r0s0=" + Granted(Spore, U1, 3) + "|||" })
        {
            var po = new Dictionary<string, string>();
            po["pt.gb"] = odd;
            po["pt.hb"] = "0=" + Spore + "~i:" + U1 + ":" + Spore;
            po["senfdeckel.gemrows.board"] = "v1|42||r0s0=" + Granted(Spore, U1, 3) + "|||";
            var ito = Staff(Mush, U1, "r0s0");
            var snapO = Copy(po); var snapOi = Copy(ito.Data);
            MsMigrateResult ro = MsMigrate.Run(po, new List<MsItem> { ito }, Role);
            Ok(!ro.Changed && ro.SchemaSkipped != null && Same(snapO, po) && Same(snapOi, ito.Data), "A11 W2 Board \"" + odd.Substring(0, Math.Min(10, odd.Length)) + "...\": nichts angefasst (Hotbar, Sicherung, Item), Hinweis Schema " + ro.SchemaSkipped);
        }
        Ok(!MsMigrate.Run(null, null, Role).Changed && !MsMigrate.Run(new Dictionary<string, string>(), null, Role).Changed, "A11 ohne Daten: nichts");
        int c0, h0, i0, o0;
        Ok(MsMigrate.CleanBoard("v2|1||r0s0=" + Granted(Spore, U1, 3) + "|||", out c0, out h0, out i0, out o0).IndexOf(Spore, StringComparison.Ordinal) > 0 && c0 == 0,
           "A11 CleanBoard selbst fasst ein Board mit anderem Schema nicht an");
        // kein Board, aber Hotbar: die Hotbar wird trotzdem aufgeraeumt (ein fehlendes Board ist kein unbekanntes Schema)
        var ph = new Dictionary<string, string>();
        ph["pt.hb"] = "0=" + Spore + "~i:" + U1 + ":" + Spore;
        MsMigrateResult rh = MsMigrate.Run(ph, null, Role);
        Ok(rh.Binds == 1 && !ph.ContainsKey("pt.hb") && ph[MsMigrate.SafeKey + ".hb"].StartsWith("0=", StringComparison.Ordinal), "A11 ohne Board: Hotbar-Bindung entfernt (Schluessel weg, Sicherung da)");

        // A12) Gem Rows: Rohtext im Gem-Inventar und wartend (kaeme nur aus einem frueheren Fehlweg), XP-Eintrag
        var p12 = new Dictionary<string, string>();
        p12["senfdeckel.gemrows.stash"] = "v2|" + Gem("wide", 9, 5) + "|" + Granted(Spore, U1, 3) + "||";
        p12["senfdeckel.gemrows.pending"] = "c=2|" + Granted(Halo, U2, 9) + "|" + Gem("wide", 8, 5);
        p12["senfdeckel.gemlevels"] = "i:" + U1 + ":" + Spore + "=5;" + (0x1000000000000001L).ToString("x16") + "=7;";
        List<string> f12 = ForeignRaws(p12);
        MsMigrateResult r12 = MsMigrate.Run(p12, null, Role);
        Ok(r12.StashRaws == 1 && p12["senfdeckel.gemrows.stash"] == "v2|" + Gem("wide", 9, 5) + "|||", "A12 Gem-Inventar: Platz geleert, Platznummern bleiben");
        Ok(r12.PendingRaws == 1 && p12["senfdeckel.gemrows.pending"] == "c=2|" + Gem("wide", 8, 5), "A12 wartend: alter Gem entfernt, Chisel und andere bleiben");
        Ok(r12.XpKeys == 1 && p12["senfdeckel.gemlevels"] == (0x1000000000000001L).ToString("x16") + "=7;", "A12 XP-Eintrag des alten Gems entfernt, anderer bleibt");
        Ok(SameList(f12, ForeignRaws(p12)) && !p12.ContainsKey(MsMigrate.SafeKey), "A12 fremde Gems gleich; keine Board-Sicherung (Board und Hotbar unberuehrt)");

        // A13) W1: der Kern wirft mitten in der Planung (Rollen-Auskunft wirft) -> kein Zeichen geaendert, naechster Lauf klappt
        var pw = Player(true, false, true);
        var itemsW = new List<MsItem> { Staff(Mush, U1, "r0s0"), Staff(Ring, U2, "") };
        var snapW = Copy(pw); var snapWi = Copy(itemsW[0].Data);
        bool threw = false;
        try { MsMigrate.Run(pw, itemsW, delegate (string id) { throw new InvalidOperationException("Probe"); }); }
        catch (InvalidOperationException) { threw = true; }
        Ok(threw && Same(snapW, pw) && Same(snapWi, itemsW[0].Data), "A13 W1 Kern wirft in der Planung: Ausnahme kommt beim Aufrufer an, Profil und Items Zeichen fuer Zeichen unveraendert");
        MsMigrateResult rw = MsMigrate.Run(pw, itemsW, Role);
        Ok(rw.Cells == 1 && rw.HomeCells == 1 && rw.ItemKeys == 1 && pw["pt.gb"].IndexOf("senf-granted-", StringComparison.Ordinal) < 0, "A13 der naechste Lauf stellt vollstaendig um");
        // Item ohne customData oder ohne UID, null in der Liste: keine Ausnahme
        var pz = Player(true, false, false);
        MsMigrateResult rz = MsMigrate.Run(pz, new List<MsItem> { null, new MsItem { Prefab = Mush, Data = null }, new MsItem { Prefab = Mush, Data = new Dictionary<string, string>() }, new MsItem { Prefab = "Club", Data = null } }, Role);
        Ok(rz.Cells == 1 && rz.ItemKeys == 0, "A13 Items ohne Daten, ohne UID, fremde Items und null in der Liste: keine Ausnahme, nichts weitergegeben");

        // A14) Sicherung wird nie erneuert (H1): zweite aendernde Umstellung laesst die erste Sicherung stehen
        var p14 = Player(true, false, true);
        MsMigrate.Run(p14, new List<MsItem> { Staff(Mush, U1, "r0s0") }, Role);
        string safe1 = p14[MsMigrate.SafeKey + ".gb"], head1 = p14[MsMigrate.SafeKey];
        p14["pt.gb"] = Board(true, false); // wie nach einem Rueckweg auf 2.1.0: der alte Gem ist wieder da
        MsMigrateResult r14 = MsMigrate.Run(p14, new List<MsItem> { Staff(Mush, U1, "r0s0") }, Role);
        Ok(r14.Cells == 1 && !r14.Backup && p14[MsMigrate.SafeKey + ".gb"] == safe1 && p14[MsMigrate.SafeKey] == head1, "A14 erneute Umstellung: raeumt wieder auf, die erste Sicherung bleibt (wird nie erneuert)");

        PartA242();
    }

    // ------------------------------------------------------------------ Teil A, 2.4.2 (Gegenlesen C2: W1, W2, H4)
    static void PartA242()
    {
        // A15) W1: Stab mit Loot-Huelle (pt.gear) und OHNE pt.uid - PoV nimmt dann die Guid der Huelle als Kennung
        const string G1 = "abcdef0123456789abcdef0123456789";
        Ok(MsMigrate.GearGuid(Envelope(G1, 2)) == G1 && MsMigrate.GearGuid(Envelope(G1, 1)) == null && MsMigrate.GearGuid("kein base64 !") == null &&
           MsMigrate.GearGuid(null) == null && MsMigrate.GearGuid("") == null && MsMigrate.GearGuid(Envelope(new string('x', 129), 2)) == null &&
           MsMigrate.GearGuid(new string('A', 32772)) == null && MsMigrate.GearGuid(Convert.ToBase64String(new byte[] { 2, 0 })) == null,
           "A15 GearGuid liest die Guid aus PoVs Huelle (Format 2) und sonst nichts (anderes Format, kein Base64, zu lang, abgeschnitten)");
        var p15 = Player(true, false, true);
        p15["pt.gb"] = p15["pt.gb"].Replace(U1, G1); p15["senfdeckel.gemrows.board"] = p15["senfdeckel.gemrows.board"].Replace(U1, G1);
        p15["pt.hb"] = p15["pt.hb"].Replace(U1, G1);
        var it15 = GearStaff(Mush, G1);
        MsMigrateResult r15 = MsMigrate.Run(p15, new List<MsItem> { it15 }, Role);
        System.Console.WriteLine("    " + r15.LogLine("Probe"));
        Ok(r15.ItemKeys == 1 && r15.Orphans == 0 && it15.Data.ContainsKey(NewKey(Mush)) && it15.Data[NewKey(Mush)] == "r0s0" && !it15.Data.ContainsKey("pt.uid") && it15.Data.Count == 2,
           "A15 W1 Stab mit Huelle ohne pt.uid: Platz r0s0 weitergegeben, pt.uid wird nicht angelegt");
        Ok(r15.Places.Count == 1 && r15.Places[0].State == MsPlace.Handed && r15.Binds == 1, "A15 ein Platz, Zustand weitergegeben, Hotbar-Bindung des alten Gems entfernt");
        var p15b = Player(true, false, false);
        p15b["pt.gb"] = p15b["pt.gb"].Replace(U1, G1);
        var it15b = new MsItem { Prefab = Mush, Data = new Dictionary<string, string>(), TopRow = true, Uid = G1 };
        MsMigrateResult r15b = MsMigrate.Run(p15b, new List<MsItem> { it15b }, Role);
        Ok(r15b.ItemKeys == 1 && it15b.Data.ContainsKey(NewKey(Mush)) && it15b.Data[NewKey(Mush)] == "r0s0", "A15 Kennung vom Aufrufer (MsItem.Uid, PoVs eigene Lesart): Platz weitergegeben");
        var p15c = Player(true, false, false);
        var it15c = Staff(Mush, U1, "r0s0"); it15c.Data["pt.gear"] = Envelope(G1, 2); it15c.Uid = G1;
        Ok(MsMigrate.UidOf(it15c) == U1 && MsMigrate.Run(p15c, new List<MsItem> { it15c }, Role).ItemKeys == 1, "A15 pt.uid geht vor der Huelle (wie ItemGrants.UidOf)");
        var p15d = new Dictionary<string, string>();
        p15d["pt.gb"] = "v1|7||r2s0=" + Granted(Rime, G1, 4) + ";r2s1=" + Gem("wide", 1, 5) + "||r2s0|";
        p15d["pt.hb"] = "3=" + Rime + "~i:" + G1 + ":" + Rime;
        var it15d = GearStaff(Frost, G1);
        MsMigrateResult r15d = MsMigrate.Run(p15d, new List<MsItem> { it15d }, Role);
        Ok(r15d.Binds == 1 && !p15d.ContainsKey("pt.hb") && r15d.ItemKeys == 1 && it15d.Data.ContainsKey(NewKey(Frost)) && it15d.Data[NewKey(Frost)] == "r2s0",
           "A15 Anschluss-Waffe mit Huelle: Hotbar-Bindung an den PoV-Zauber weg, Platz weitergegeben (Fall Z8)");

        // A16) W2, Ablauf A: erstes Update gibt r0s0 weiter; Rueckweg, der alte Gem liegt wieder in r0s0, der Spieler setzt einen
        //      Trigger dazu; zweites Update: nichts weitergeben UND den alten Merker leeren (sonst legt PoV die Technik neben den Trigger)
        var p16 = Player(true, false, false);
        var it16 = Staff(Mush, U1, "r0s0");
        MsMigrate.Run(p16, new List<MsItem> { it16 }, Role);
        bool handed16 = it16.Data.ContainsKey(NewKey(Mush)) && it16.Data[NewKey(Mush)] == "r0s0";
        p16["pt.gb"] = Board(true, true);
        MsMigrateResult r16 = MsMigrate.Run(p16, new List<MsItem> { it16 }, Role);
        System.Console.WriteLine("    " + r16.LogLine("Probe"));
        Ok(handed16 && r16.TriggerRows == 1 && r16.ItemKeys == 0 && r16.KeysCleared == 1 && r16.Changed && it16.Data[NewKey(Mush)] == "",
           "A16 W2 Rueckweg, Trigger in die Stab-Reihe, erneutes Update: Platz nicht weitergegeben, alter Merker geleert (PoVs Gem kommt in die Ablage)");
        Ok(r16.Notes.Count == 1 && r16.Notes[0].IndexOf("stand auf r0s0", StringComparison.Ordinal) > 0 && r16.Notes[0].IndexOf("Trigger activate-hit", StringComparison.Ordinal) > 0,
           "A16 Zeile fuers Log: " + (r16.Notes.Count > 0 ? r16.Notes[0] : "fehlt"));
        var snap16 = Copy(p16); var snap16i = Copy(it16.Data);
        MsMigrateResult r16b = MsMigrate.Run(p16, new List<MsItem> { it16 }, Role);
        Ok(!r16b.Changed && r16b.KeysCleared == 0 && Same(snap16, p16) && Same(snap16i, it16.Data), "A16 dritter Lauf: aendert kein Zeichen");

        // A17) W2: auch die anderen Zweige ohne Weitergabe sperren den Platz; liegt PoVs Gem schon auf dem Board, bleibt sein Merker
        var p17 = new Dictionary<string, string>();
        p17["pt.gb"] = "v1|7||r3s2=" + Granted(Spore, U1, 3) + "||r3s2|";
        var it17 = Staff(Mush, U1, "r3s2"); it17.Data[NewKey(Mush)] = "r5s0";
        MsMigrateResult r17 = MsMigrate.Run(p17, new List<MsItem> { it17 }, Role);
        Ok(r17.OtherPlaces == 1 && r17.KeysCleared == 1 && it17.Data[NewKey(Mush)] == "", "A17 kein Haupt-Sockel: alter Merker r5s0 geleert");
        var p17b = new Dictionary<string, string>();
        p17b["pt.gb"] = "v1|7||home:" + Spore + "@" + U1 + "=" + Granted(Spore, U1, 3) + "|||";
        var it17b = Staff(Mush, U1, ""); it17b.Data[NewKey(Mush)] = "r5s0";
        MsMigrateResult r17b = MsMigrate.Run(p17b, new List<MsItem> { it17b }, Role);
        Ok(r17b.HomeCells == 1 && r17b.Places.Count == 0 && r17b.KeysCleared == 1 && it17b.Data[NewKey(Mush)] == "", "A17 alter Gem in der Ablage: alter Merker geleert, kein Platz");
        var p17c = new Dictionary<string, string>();
        string new17 = MsMigrate.NewId(Mush, true);
        p17c["pt.gb"] = "v1|7||r0s0=" + Granted(Spore, U1, 3) + ";r0s1=" + Gem("activate-hit", 2, 5) + ";r4s0=" + Granted(new17, U1, 1) + "||r0s0|";
        var it17c = Staff(Mush, U1, "r0s0"); it17c.Data[NewKey(Mush)] = "r4s0";
        MsMigrateResult r17c = MsMigrate.Run(p17c, new List<MsItem> { it17c }, Role);
        Ok(r17c.TriggerRows == 1 && r17c.KeysCleared == 0 && it17c.Data[NewKey(Mush)] == "r4s0", "A17 PoVs Gem liegt schon auf dem Board: sein Merker bleibt (PoV fuehrt ihn selbst)");
        var p17d = new Dictionary<string, string>();
        p17d["pt.gb"] = "v1|7||r0s1=" + Gem("activate-hit", 2, 5) + "|||";
        var it17d = Staff(Mush, U1, "r0s0"); it17d.Data[NewKey(Mush)] = "r0s0";
        var snap17d = Copy(it17d.Data);
        MsMigrateResult r17d = MsMigrate.Run(p17d, new List<MsItem> { it17d }, Role);
        Ok(!r17d.Changed && Same(snap17d, it17d.Data), "A17 alter Gem nicht auf dem Board: PoVs Merker bleibt unberuehrt (PoVs eigene Buchfuehrung)");

        // A18) W2 (2): kennt PoV den Ersatz-Gem nicht, gibt es keinen Platz auf Vorrat; die Waffe muss in der obersten Reihe liegen
        var p18 = Player(true, false, false);
        var it18 = Staff(Mush, U1, "r0s0"); it18.Data[NewKey(Mush)] = "r0s0";
        MsMigrateResult r18 = MsMigrate.Run(p18, new List<MsItem> { it18 }, Role, delegate (string id) { return false; });
        Ok(r18.ItemKeys == 0 && r18.OtherPlaces == 1 && r18.Places[0].State == MsPlace.NoNewGem && r18.KeysCleared == 1 && it18.Data[NewKey(Mush)] == "",
           "A18 PoV kennt den Ersatz-Gem nicht: kein Platz, vorhandener Merker geleert");
        var p18b = Player(true, false, false);
        var it18b = Staff(Mush, U1, "r0s0");
        string asked = null;
        MsMigrateResult r18b = MsMigrate.Run(p18b, new List<MsItem> { it18b }, Role, delegate (string id) { asked = id; return true; });
        Ok(r18b.ItemKeys == 1 && asked == MsMigrate.NewId(Mush, true), "A18 PoV kennt den Ersatz-Gem: Platz weitergegeben (gefragt wird nach PoVs Hauptangriff-Gem)");
        var p18c = Player(true, false, false);
        var it18c = Staff(Mush, U1, "r0s0"); it18c.TopRow = false;
        MsMigrateResult r18c = MsMigrate.Run(p18c, new List<MsItem> { it18c }, Role);
        Ok(r18c.ItemKeys == 0 && r18c.Places.Count == 1 && r18c.Places[0].State == MsPlace.NotTopRow && !it18c.Data.ContainsKey(NewKey(Mush)), "A18 Waffe nicht in der obersten Reihe: kein Platz auf Vorrat");

        // A19) H4: getrennte Zaehler. Ein Effekt neben dem Stab-Gem ist kein Trigger; liegt beides in der Reihe, nennt der Grund den Trigger
        var p19 = new Dictionary<string, string>();
        p19["pt.gb"] = "v1|7||r0s0=" + Granted(Spore, U1, 3) + ";r0s1=" + Gem("spell-area", 3, 7) + "||r0s0|";
        MsMigrateResult r19 = MsMigrate.Run(p19, new List<MsItem> { Staff(Mush, U1, "r0s0") }, Role);
        Ok(r19.BlockedRows == 1 && r19.TriggerRows == 0 && r19.Places[0].State == MsPlace.OtherInRow, "A19 H4 Effekt in der Reihe: 'Reihe mit anderem Gem' 1, 'Reihe mit Trigger' 0");
        var p19b = new Dictionary<string, string>();
        p19b["pt.gb"] = "v1|7||r0s0=" + Granted(Spore, U1, 3) + ";r0s1=" + Gem("spell-area", 3, 7) + ";r0s2=" + Gem("activate-hit", 2, 5) + ";r0s3=" + Gem("irgendwas", 5, 1) + "||r0s0|";
        MsMigrateResult r19b = MsMigrate.Run(p19b, new List<MsItem> { Staff(Mush, U1, "r0s0") }, Role);
        Ok(r19b.TriggerRows == 1 && r19b.BlockedRows == 0 && r19b.Places[0].Why.StartsWith("Trigger activate-hit", StringComparison.Ordinal), "A19 Trigger und anderes in der Reihe: zaehlt als Trigger, Grund nennt den Trigger");

        // A20) W1: Zelle mit altem Stab-Gem, zu der keine Waffe im Inventar gehoert -> geraeumt, mit Zeile fuers Log
        var p20 = new Dictionary<string, string>();
        p20["pt.gb"] = "v1|7||r3s0=" + Granted(Spore, U3, 3) + ";r3s1=" + Gem("wide", 1, 5) + "||r3s0|";
        var it20 = new MsItem { Prefab = Mush, Data = new Dictionary<string, string>(), TopRow = true };
        MsMigrateResult r20 = MsMigrate.Run(p20, new List<MsItem> { it20 }, Role);
        Ok(r20.Cells == 1 && r20.ItemKeys == 0 && r20.Orphans == 1 && r20.Notes.Count == 1 && r20.Notes[0].IndexOf("ohne lesbare Kennung", StringComparison.Ordinal) > 0 && it20.Data.Count == 0,
           "A20 W1 Zelle ohne Waffe: geraeumt, Zeile nennt die Waffe ohne Kennung: " + (r20.Notes.Count > 0 ? r20.Notes[0] : "fehlt"));
        MsMigrateResult r20b = MsMigrate.Run(p20, new List<MsItem> { it20 }, Role);
        Ok(!r20b.Changed && r20b.Orphans == 0 && r20b.Notes.Count == 0, "A20 zweiter Lauf: nichts mehr zu melden");
    }

    // ------------------------------------------------------------------ Teil B
    static void PartB(string[] args)
    {
        System.Console.WriteLine("Teil B: PoVs BoardState und Gem Rows 2.1.3");
        Assembly.LoadFrom(args[2]);
        PoVGemRowsPlugin.log = new BepInEx.Logging.ManualLogSource("test");
        string missing = Pov.Bind();
        Ok(missing == null, "Gem Rows bindet an diese PoV-Fassung" + (missing == null ? "" : ": fehlt " + missing));
        if (missing != null) return;
        var h = new Harmony("test.msmigrate");
        Offline.Prepare(h);
        RowPatches.OfflineTest = true;
        RowPatches.Install(h, true);
        MakeDef("activate-hit", Pov.RoleTrigger, 0, 7, 0, true);
        MakeDef("wide", Pov.RoleSupport, 0, 0, 4, false);
        MakeDef("spell-area", Pov.RoleEffect, 1 | 4 | 16777216, 0, 0, false);
        string attack = MsMigrate.NewId(Mush, true);
        MakeDef(attack, Pov.RoleTechnique, 0, 0, 0, false); // PoVs Ersatz-Gem: Rolle Technik (ImportedWeaponSkills.ImportSlot)
        Ok(PoVGemRowsPlugin.PluginGuid == "senfdeckel.povgemrows", "Harmony-Id von Gem Rows ist senfdeckel.povgemrows (HarmonyBefore in MsCompat.cs)");

        // B1) OHNE Umstellung: was PoV aus dem Stand macht, wenn GE die Gems nicht mehr anmeldet
        var p = Player(true, true, true);
        object st = Pov.ParseBoard(p["pt.gb"]);
        Ok(st != null, "B1 PoV liest das Board (kein Verwerfen des ganzen Stands)");
        IDictionary cells = Pov.CellsOf(st);
        Ok(!cells.Contains("r0s0") && !cells.Contains("home:" + Halo + "@" + U2), "B1 PoV verwirft beide verliehenen Gems (unbekannte Id ohne Punkt)");
        Ok(cells.Contains("r0s1") && cells.Contains("r0s2") && cells.Contains("r1s0") && cells.Contains("r1s1") && cells.Count == 4, "B1 Support, Trigger und zweite Reihe bleiben in ihren Zellen");
        Ok(Pov.DormantOf(st).Count == 0, "B1 nichts in Dormant (dorthin kommen nur Ids mit Punkt)");
        IDictionary input = Pov.InputOf(st);
        Ok(input.Contains("r0s0") && input.Contains("r1s0") && Pov.OnOf(st).Contains("r0s0"), "B1 BEFUND: Input (beide Richtungen) und On der leeren Zelle bleiben als tote Eintraege stehen");
        string ser = Pov.SerializeBoard(st);
        Ok(Sec(ser, 4).IndexOf("r0s0", StringComparison.Ordinal) >= 0 && Sec(ser, 5).IndexOf("r0s0", StringComparison.Ordinal) >= 0, "B1 BEFUND: PoV schreibt die toten Eintraege wieder mit");
        Migration.SaveBlocked = false; Migration.Waiting = false;
        Migration.AfterLoad(p, st);
        Ok(!p.ContainsKey("senfdeckel.gemrows.pending") && Pov.CellsOf(st).Count == 4, "B1 Gem Rows repariert nichts: Supports und Trigger ohne Haupt-Gem sind erlaubt");

        // B2) MIT Umstellung vor dem Laden, Reihe NUR mit Support: Platz weitergegeben, Sockel offen und frei
        var p2 = Player(true, false, true);
        var items = new List<MsItem> { Staff(Mush, U1, "r0s0"), Staff(Ring, U2, "") };
        MsMigrateResult m2 = MsMigrate.Run(p2, items, Role);
        Migration.BeforeLoad(p2);
        object st2 = Pov.ParseBoard(p2["pt.gb"]);
        Ok(st2 != null && Pov.CellsOf(st2).Count == 3 && Pov.InputOf(st2).Count == 0 && Pov.OnOf(st2).Count == 1 && Pov.OnOf(st2).Contains("r1s0"),
           "B2 nach der Umstellung liest PoV 3 Gems, kein Input, On nur r1s0");
        Migration.AfterLoad(p2, st2);
        Ok(!p2.ContainsKey("senfdeckel.gemrows.pending"), "B2 Gem Rows repariert nichts");
        string ser2 = Pov.SerializeBoard(st2);
        Ok(Sec(ser2, 1) == "42" && ser2.IndexOf("senf-granted-", StringComparison.Ordinal) < 0, "B2 Revision bleibt 42, kein alter Gem im geschriebenen Stand");
        Ok(m2.ItemKeys == 1 && Pov.IsOpen(st2, "r0s0") && !Pov.CellsOf(st2).Contains("r0s0"), "B2 der alte Haupt-Sockel ist offen und frei (PoVs Sync kann den Ersatz-Gem dorthin legen)");

        // B5) B1 des Gegenlesens, Zustand NACH PoVs Abgleich. (i) Reihe nur mit Support: PoVs Technik-Gem liegt im alten Sockel
        //     -> Gem Rows' Regeln erfuellt, keine Reparatur, auch nicht beim zweiten Laden
        Pov.CellsOf(st2)["r0s0"] = Offline.Instance(attack, "i:" + U1 + ":" + attack, 1);
        Ok(RowRules.Check(Pov.CellsOf(st2)) == null, "B5 (i) Technik im Haupt-Sockel neben einem Support: RowRules.Check erlaubt den Zustand");
        Migration.AfterLoad(p2, st2);
        Ok(!p2.ContainsKey("senfdeckel.gemrows.pending") && Pov.CellsOf(st2).Contains("r0s0"), "B5 (i) erstes Laden: Gem Rows repariert nichts, PoVs Gem bleibt im Sockel");
        Ok(SecondLogin(p2, st2) == 0, "B5 (i) zweites Laden: keine Meldung \"Reihen repariert\", Umstellung aendert nichts mehr");

        // (ii) Reihe mit Trigger, gewaehlte Regel: kein Platz -> PoVs Gem liegt in der Ablage, Sockel leer, Trigger bleibt
        var p5 = Player(true, true, true);
        var items5 = new List<MsItem> { Staff(Mush, U1, "r0s0") };
        MsMigrateResult m5 = MsMigrate.Run(p5, items5, Role);
        Migration.BeforeLoad(p5);
        object st5 = Pov.ParseBoard(p5["pt.gb"]);
        Pov.CellsOf(st5)["home:" + attack + "@" + U1] = Offline.Instance(attack, "i:" + U1 + ":" + attack, 1);
        Ok(m5.TriggerRows == 1 && RowRules.Check(Pov.CellsOf(st5)) == null, "B5 (ii) Reihe mit Trigger: PoVs Gem in der Ablage, RowRules.Check erlaubt den Zustand");
        Migration.AfterLoad(p5, st5);
        Ok(!p5.ContainsKey("senfdeckel.gemrows.pending") && Pov.CellsOf(st5).Contains("r0s2") && Pov.CellsOf(st5).Contains("r0s1"), "B5 (ii) erstes Laden: nichts repariert, Trigger und Support bleiben in der Reihe");
        Ok(SecondLogin(p5, st5) == 0, "B5 (ii) zweites Laden: keine Meldung \"Reihen repariert\" (Fall 2 des Gegenlesens unter der gewaehlten Regel)");

        // (iii) Gegenprobe: laege PoVs Technik-Gem doch neben dem Trigger (alte Empfehlung "immer gleicher Sockel"), waere der Zustand
        //       regelwidrig und Gem Rows raeumte den Trigger beim Laden ins Gem-Inventar. Genau das vermeidet die Regel.
        var p6 = Player(true, true, false);
        MsMigrate.Run(p6, new List<MsItem> { Staff(Mush, U1, "r0s0") }, Role);
        Migration.BeforeLoad(p6);
        object st6 = Pov.ParseBoard(p6["pt.gb"]);
        Pov.CellsOf(st6)["r0s0"] = Offline.Instance(attack, "i:" + U1 + ":" + attack, 1);
        Ok(RowRules.Check(Pov.CellsOf(st6)) == RowRules.Trigger, "B5 (iii) Gegenprobe: Technik neben Trigger verletzt Gem Rows' Regel (" + RowRules.Check(Pov.CellsOf(st6)) + ")");
        Migration.AfterLoad(p6, st6);
        Ok(p6.ContainsKey("senfdeckel.gemrows.pending") && !Pov.CellsOf(st6).Contains("r0s2"), "B5 (iii) Gegenprobe: Gem Rows raeumte den Trigger heraus (B1 war echt)");

        // B3) Charakter, der das Zuruecklegen von Gem Rows 2.0 noch vor sich hat (kein reset2): OHNE Umstellung landet der Rohtext im Gem-Inventar
        var p3 = Player(true, true, false);
        p3.Remove("senfdeckel.gemrows.reset2");
        Migration.BeforeLoad(p3);
        string stash3 = p3.ContainsKey(GemStash.Key) ? p3[GemStash.Key] : "";
        Ok(stash3.IndexOf(Spore, StringComparison.Ordinal) >= 0, "B3 BEFUND ohne Umstellung: Gem Rows legt den unlesbaren Rohtext des alten Gems ins Gem-Inventar (toter Platz)");
        var p4 = Player(true, true, false);
        p4.Remove("senfdeckel.gemrows.reset2");
        MsMigrate.Run(p4, null, Role);
        Migration.BeforeLoad(p4);
        string stash4 = p4.ContainsKey(GemStash.Key) ? p4[GemStash.Key] : "";
        Ok(stash4.IndexOf("senf-granted-", StringComparison.Ordinal) < 0 && stash4.IndexOf("wide~", StringComparison.Ordinal) >= 0,
           "B3 mit Umstellung davor: kein alter Gem im Gem-Inventar, die uebrigen Gems sind dort");

        // B4) Umstellung NACH Gem Rows' BeforeLoad (falsche Reihenfolge) raeumt das Gem-Inventar trotzdem auf
        MsMigrateResult late = MsMigrate.Run(p3, null, Role);
        Ok(late.StashRaws >= 1 && p3[GemStash.Key].IndexOf("senf-granted-", StringComparison.Ordinal) < 0, "B4 spaeter Lauf leert den toten Platz im Gem-Inventar (" + late.StashRaws + ")");
    }

    // Zweites Laden: PoV schreibt den Stand, die Umstellung laeuft wieder, Gem Rows laedt. Rueckgabe: Zahl der Aenderungen
    // (Umstellung geaendert + von Gem Rows herausgeraeumte Gems).
    static int SecondLogin(Dictionary<string, string> p, object state)
    {
        p["pt.gb"] = p["senfdeckel.gemrows.board"] = Pov.SerializeBoard(state);
        var snap = Copy(p);
        MsMigrateResult r = MsMigrate.Run(p, new List<MsItem>(), Role);
        int n = r.Changed || !Same(snap, p) ? 1 : 0;
        Migration.SaveBlocked = false; Migration.Waiting = false;
        Migration.BeforeLoad(p);
        object st = Pov.ParseBoard(p["pt.gb"]);
        int before = Pov.CellsOf(st).Count;
        Migration.AfterLoad(p, st);
        if (p.ContainsKey("senfdeckel.gemrows.pending")) n++;
        n += before - Pov.CellsOf(st).Count;
        return n;
    }

    static object MakeDef(string id, int role, long tags, int provides, long accepts, bool meta)
    {
        Type t = Pov.GemDefType;
        object d = Activator.CreateInstance(t, true);
        t.GetField("Id").SetValue(d, id);
        t.GetField("Name").SetValue(d, id);
        t.GetField("Role").SetValue(d, Enum.ToObject(t.GetField("Role").FieldType, role));
        FieldInfo ft = t.GetField("Tags") ?? t.GetField("OwnTags");
        ft.SetValue(d, Enum.ToObject(ft.FieldType, tags));
        t.GetField("Provides").SetValue(d, Enum.ToObject(t.GetField("Provides").FieldType, provides));
        t.GetField("Accepts").SetValue(d, Enum.ToObject(t.GetField("Accepts").FieldType, accepts));
        t.GetField("Meta").SetValue(d, meta);
        Defs[id] = d;
        return d;
    }

    // wie Tools\PoVGemRows\test-2.1.3\GemRowsTest.cs (Offline): Ersatz fuer PoV-Teile, die ausserhalb des Spiels nicht laden
    static class Offline
    {
        internal static void Prepare(Harmony h)
        {
            h.Patch(AccessTools.Method(Pov.GemDefType, "P", new[] { typeof(string) }), new HarmonyMethod(typeof(Offline).GetMethod("PPrefix", S)));
            h.Patch(AccessTools.Method(Pov.GemInstanceType, "Parse", new[] { typeof(string) }), new HarmonyMethod(typeof(Offline).GetMethod("ParsePrefix", S)));
        }

        internal static object Instance(string def, string iid, int rank)
        {
            object gi = Activator.CreateInstance(Pov.GemInstanceType, true);
            Pov.GemInstanceType.GetField("Def").SetValue(gi, Defs[def]);
            Pov.GemInstanceType.GetField("Iid").SetValue(gi, iid);
            Pov.GemInstanceType.GetField("Rank").SetValue(gi, rank);
            Pov.GemInstanceType.GetField("Rev").SetValue(gi, 2);
            return gi;
        }

        static bool ParsePrefix(string __0, ref object __result)
        {
            __result = null;
            string[] p = __0 == null ? new string[0] : __0.Split('~');
            object d;
            int rank, rev = 0;
            if (p.Length < 3 || !Defs.TryGetValue(p[0], out d) || !int.TryParse(p[2], out rank)) return false;
            if (p.Length > 3) int.TryParse(p[3], out rev);
            object gi = Activator.CreateInstance(Pov.GemInstanceType, true);
            Pov.GemInstanceType.GetField("Def").SetValue(gi, d);
            Pov.GemInstanceType.GetField("Iid").SetValue(gi, p[1]);
            Pov.GemInstanceType.GetField("Rank").SetValue(gi, rank);
            Pov.GemInstanceType.GetField("Rev").SetValue(gi, rev);
            __result = gi;
            return false;
        }

        static bool PPrefix(object __instance, string name, ref float __result)
        {
            var ps = (List<KeyValuePair<string, float>>)Pov.GemDefType.GetField("Params").GetValue(__instance);
            __result = 0f;
            foreach (var kv in ps) if (kv.Key == name) __result = kv.Value;
            return false;
        }
    }
}

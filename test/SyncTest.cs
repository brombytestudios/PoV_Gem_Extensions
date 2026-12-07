// Offline-Pruefung des Config-Syncs (PoVGemLevels 1.4.2, Zahlen Stand 1.6.0): bindet die Config des Plugins in eine Wegwerf-Datei, prueft mit Jotunns
// eigener Pruefung (ConfigEntryBaseExtension.IsSyncable), welche Eintraege der Server schickt, und setzt Werte wie Jotunn beim
// Empfang (BoxedValue), um die Reaktion des Plugins zu pruefen. Startet nichts vom Spiel.
// Bauen: csc /target:exe /platform:x64 /r:<BepInEx.dll> SyncTest.cs
// Aufruf: SyncTest.exe <Plugin-DLL> <Jotunn-DLL> <Suchordner...>
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;

static class SyncTest
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static int bad, cases;

    static int Main(string[] args)
    {
        for (int i = 2; i < args.Length; i++) dirs.Add(args[i]);
        AppDomain.CurrentDomain.AssemblyResolve += Resolve; // vor dem ersten Zugriff auf BepInEx-Typen (Body)
        return Body(args);
    }

    static void Ok(bool ok, string what)
    {
        cases++;
        if (!ok) bad++;
        Console.WriteLine((ok ? "  ok   " : "  FALSCH ") + what);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string[] args)
    {
        Assembly pl = Assembly.LoadFrom(args[0]);
        Assembly jot = Assembly.LoadFrom(args[1]);
        Type p = pl.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin", true);
        p.GetField("log", S).SetValue(null, new BepInEx.Logging.ManualLogSource("test"));
        MethodInfo isSyncable = jot.GetType("Jotunn.ConfigEntryBaseExtension", true).GetMethod("IsSyncable", S);
        Console.WriteLine("Jotunn: " + jot.GetName().Version + ", IsSyncable: " + (isSyncable != null));

        string path = Path.Combine(Path.GetTempPath(), "povgemlevels-synctest.cfg");
        if (File.Exists(path)) File.Delete(path);
        var cfg = new ConfigFile(path, false);
        p.GetMethod("BindConfig", S).Invoke(null, new object[] { cfg });
        bool syncOn = (bool)p.GetField("syncOn", S).GetValue(null);
        Console.WriteLine("syncOn: " + syncOn + ", syncError: " + (p.GetField("syncError", S).GetValue(null) ?? "-") +
                          ", syncedEntries: " + p.GetField("syncedEntries", S).GetValue(null));

        // Erwartung: alles synchron ausser Anzeigename und Level-up-Meldungen
        var localOnly = new HashSet<string> { "2 - Gem levels/Level-up messages", "10 - Cut window/Compact cut window" }; // 2.0.7: Fenster je Spieler // 2.0.0: Kapazitaets-Gem und Migrations-Marker weg
        int synced = 0, local = 0, wrong = 0;
        var perSection = new SortedDictionary<string, int>();
        foreach (ConfigDefinition d in cfg.Keys)
        {
            ConfigEntryBase e = cfg[d];
            bool s = (bool)isSyncable.Invoke(null, new object[] { e });
            string id = d.Section + "/" + d.Key;
            bool want = !localOnly.Contains(id);
            if (s) { synced++; int n; perSection.TryGetValue(d.Section, out n); perSection[d.Section] = n + 1; } else local++;
            if (s != want) { wrong++; Console.WriteLine("    " + (s ? "synchron, sollte lokal sein: " : "lokal, sollte synchron sein: ") + id); }
        }
        foreach (KeyValuePair<string, int> kv in perSection) Console.WriteLine("    synchron in '" + kv.Key + "': " + kv.Value);
        Ok(wrong == 0 && synced == 77 && local == 2, "Jotunn IsSyncable: " + synced + " synchron (erwartet 77 = 5 Skill-Gems 2.3 (vier Stufen, Uncut-Faktor) + 3 Reserven der Herolde (2.3 Stufe B) + 1 Reserve Rime Mantle + 1 Projektile (2.0.12) + 1 Uncut Gem (2.0.7) + 1 Spell-Gems (2.0.6) + 42 (2.0.0: 3 Boss-Schalter und 3 Kapazitaets-Gem-Werte raus, Cut levels dazu) + 9 Reserven + 2 Uncut Aura Gem + 3 Quiet Mind/Tempered Facet + 1 Beyond + 8 Geisterwaffen (2.0.2: 2 Obergrenzen dazu)), " + local + " lokal (erwartet 2: Level-up-Meldungen, Schleiffenster)");
        bool tagsOk = true;
        foreach (ConfigDefinition d in cfg.Keys) if (cfg[d].Description.Tags == null) tagsOk = false;
        Ok(tagsOk, "keine Beschreibung mit Tags = null (Jotunn ruft Tags.FirstOrDefault auf)");

        // Werte setzen wie Jotunn beim Empfang (ConfigEntryBase.BoxedValue) und Reaktion pruefen
        var reserve = (System.Collections.IDictionary)p.GetField("reserveById", S).GetValue(null);
        var upkeep = (System.Collections.IDictionary)p.GetField("upkeepById", S).GetValue(null);
        Ok(reserve.Count == 46 && upkeep.Count == 3, "Eitr-Reserve: " + reserve.Count + " Auren, " + upkeep.Count + " Support-Aufschlaege");
        ConfigEntryBase rune = (ConfigEntryBase)reserve["rune-aura"];
        rune.BoxedValue = 40f;
        Ok(Math.Abs((float)((ConfigEntry<float>)rune).Value - 40f) < 0.001f, "Rune Veil per BoxedValue auf 40 (wie Jotunn), Plugin liest 40");
        // 2.0.5: Schluessel "Max XP level" mit Standard 15 (wie PoVs Skill-Gems; "Max level" = 20 gibt es nicht mehr)
        ConfigEntryBase gemMax = cfg[new ConfigDefinition("2 - Gem levels", "Max XP level")];
        Ok((int)gemMax.BoxedValue == 15 && (int)p.GetField("gemMax", S).GetValue(null) == 15 &&
           !cfg.ContainsKey(new ConfigDefinition("2 - Gem levels", "Max level")), "Gem-Level: 'Max XP level' Standard 15, alter Schluessel 'Max level' nicht mehr gebunden");
        gemMax.BoxedValue = 30;
        Ok((int)p.GetField("gemMax", S).GetValue(null) == 30, "Gem-Level 'Max XP level' per BoxedValue auf 30: ApplyConfig lief (gemMax = " + p.GetField("gemMax", S).GetValue(null) + ")");
        ConfigEntryBase all = cfg[new ConfigDefinition("0 - Unlock", "Cut levels")]; // 2.0.0: Schneiden nach Charakterlevel
        all.BoxedValue = false;
        Ok(!(bool)all.BoxedValue, "Schneide-Level per BoxedValue aus, ApplyUnlocks ohne Fehler (offline ohne Gems)");
        string summary = (string)p.GetMethod("SyncSummary", S).Invoke(null, null);
        Console.WriteLine("  SyncSummary: " + summary);
        Ok(summary.Contains("Summe 1715") && summary.Contains("Supports +10/+5/+5") && summary.Contains("Gem-Level bis 30"),
           "SyncSummary zeigt die gesetzten Werte (Summe 1625 + 15 fuer Rune Veil 40; 2.3.0: + 25 Rime Mantle, Stufe B: + 75 fuer die drei Herolde = 1715)");

        // 2.0.0: Kapazitaets-Gem entfernt (Entscheidung des Nutzers 04.12.2026): kein Abschnitt "1 - Capacity gem", kein Marker
        bool capLeft = false;
        foreach (ConfigDefinition d in cfg.Keys) if (d.Section == "1 - Capacity gem" || d.Section == "9 - Intern") capLeft = true;
        Ok(!capLeft && !summary.Contains("Kapazitaets-Gem"), "kein Kapazitaets-Gem mehr in Config und SyncSummary");

        // Was auf der Platte landet: ohne Jotunn-Patches (offline) der aktuelle Wert; im Spiel schreibt Jotunn die lokalen Werte.
        Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle)" : "FEHLER: " + bad + " von " + cases);
        return bad;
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
}

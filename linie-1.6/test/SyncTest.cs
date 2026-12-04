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
        var localOnly = new HashSet<string> { "1 - Capacity gem/Name", "2 - Gem levels/Level-up messages", "9 - Intern/Config version" };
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
        Ok(wrong == 0 && synced == 70 && local == 3, "Jotunn IsSyncable: " + synced + " synchron (erwartet 70 = 47 + 9 Reserven + 2 Uncut Aura Gem + 3 Quiet Mind/Tempered Facet + 1 Beyond + 8 Geisterwaffen (1.6.2: 2 Obergrenzen dazu)), " + local + " lokal (erwartet 3)");
        bool tagsOk = true;
        foreach (ConfigDefinition d in cfg.Keys) if (cfg[d].Description.Tags == null) tagsOk = false;
        Ok(tagsOk, "keine Beschreibung mit Tags = null (Jotunn ruft Tags.FirstOrDefault auf)");

        // Werte setzen wie Jotunn beim Empfang (ConfigEntryBase.BoxedValue) und Reaktion pruefen
        var reserve = (System.Collections.IDictionary)p.GetField("reserveById", S).GetValue(null);
        var upkeep = (System.Collections.IDictionary)p.GetField("upkeepById", S).GetValue(null);
        Ok(reserve.Count == 42 && upkeep.Count == 3, "Eitr-Reserve: " + reserve.Count + " Auren, " + upkeep.Count + " Support-Aufschlaege");
        ConfigEntryBase rune = (ConfigEntryBase)reserve["rune-aura"];
        rune.BoxedValue = 40f;
        Ok(Math.Abs((float)((ConfigEntry<float>)rune).Value - 40f) < 0.001f, "Rune Veil per BoxedValue auf 40 (wie Jotunn), Plugin liest 40");
        ConfigEntryBase gemMax = cfg[new ConfigDefinition("2 - Gem levels", "Max level")];
        gemMax.BoxedValue = 30;
        Ok((int)p.GetField("gemMax", S).GetValue(null) == 30, "Gem-Level 'Max level' per BoxedValue auf 30: ApplyConfig lief (gemMax = " + p.GetField("gemMax", S).GetValue(null) + ")");
        ConfigEntryBase all = cfg[new ConfigDefinition("0 - Unlock", "Unlock all after Eikthyr")];
        all.BoxedValue = false;
        Ok(!(bool)all.BoxedValue, "Freischaltung per BoxedValue umgestellt, ApplyUnlocks ohne Fehler (offline ohne Gems)");
        string summary = (string)p.GetMethod("SyncSummary", S).Invoke(null, null);
        Console.WriteLine("  SyncSummary: " + summary);
        Ok(summary.Contains("Summe 1615") && summary.Contains("Supports +10/+5/+5") && summary.Contains("Gem-Level bis 30"),
           "SyncSummary zeigt die gesetzten Werte (Summe 1600 + 15 fuer Rune Veil 40)");

        Ok(summary.Contains("Kapazitaets-Gem bis Level 200"), "neue Config: Azure Expanse bis Level 200");

        // 1.5.0: einmalige Anpassung 100 -> 200 (Marker "9 - Intern / Config version")
        Migrate(p, "alte Config mit Standard 100", "[1 - Capacity gem]\nMax level = 100\n", 200, true);
        Migrate(p, "alte Config mit eigenem Wert 150", "[1 - Capacity gem]\nMax level = 150\n", 150, false);
        Migrate(p, "schon angepasste Config, danach bewusst 100", "[1 - Capacity gem]\nMax level = 100\n\n[9 - Intern]\nConfig version = 150\n", 100, false);

        // Was auf der Platte landet: ohne Jotunn-Patches (offline) der aktuelle Wert; im Spiel schreibt Jotunn die lokalen Werte.
        Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle)" : "FEHLER: " + bad + " von " + cases);
        return bad;
    }

    static void Migrate(Type p, string what, string fileText, int want, bool wantNote)
    {
        string path = Path.Combine(Path.GetTempPath(), "povgemlevels-migrate.cfg");
        File.WriteAllText(path, fileText);
        p.GetField("configMigration", S).SetValue(null, null);
        var cfg = new ConfigFile(path, false);
        p.GetMethod("BindConfig", S).Invoke(null, new object[] { cfg });
        int got = (int)cfg[new ConfigDefinition("1 - Capacity gem", "Max level")].BoxedValue;
        int marker = (int)cfg[new ConfigDefinition("9 - Intern", "Config version")].BoxedValue;
        object note = p.GetField("configMigration", S).GetValue(null);
        string disk = File.ReadAllText(path);
        bool onDisk = disk.Contains("Max level = " + want) && disk.Contains("Config version = 150");
        Ok(got == want && marker == 150 && (note != null) == wantNote && onDisk,
           "Migration, " + what + ": Max level " + got + " (erwartet " + want + "), Marker " + marker + ", Datei " + (onDisk ? "passt" : "PASST NICHT") +
           (note != null ? ", Log: " + note : ""));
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

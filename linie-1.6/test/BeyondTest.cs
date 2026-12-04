// Offline-Pruefung: Uncut Aura Gem im Beyond-Haendler (PoVGemLevels.Beyond.cs) gegen die echte Beyond-DLL.
// Bauen: csc /target:exe /platform:x64 /r:<BepInEx.dll> /r:<0Harmony.dll> BeyondTest.cs
// Aufruf: BeyondTest.exe <Plugin-DLL> <Suchordner...> (BepInEx\core, Managed, PoV, Beyond, Jotunn)
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;

public static class BeyondTest
{
    static readonly List<string> dirs = new List<string>();
    const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    const BindingFlags I = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static int bad, cases;

    static int Main(string[] args)
    {
        for (int i = 1; i < args.Length; i++) dirs.Add(args[i]);
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        return Body(args);
    }

    static void Ok(bool ok, string what) { cases++; if (!ok) bad++; Console.WriteLine((ok ? "  ok   " : "  FALSCH ") + what); }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static int Body(string[] args)
    {
        Assembly pl = Assembly.LoadFrom(args[0]);
        Type p = pl.GetType("Senfdeckel.PoVGemLevels.PoVGemLevelsPlugin", true);
        p.GetField("log", S).SetValue(null, new BepInEx.Logging.ManualLogSource("test"));
        string path = Path.Combine(Path.GetTempPath(), "povgemlevels-beyondtest.cfg");
        if (File.Exists(path)) File.Delete(path);
        var cfg = new ConfigFile(path, false);
        p.GetMethod("BindConfig", S).Invoke(null, new object[] { cfg });

        Type tCat = Type.GetType("Beyond.Plugin.Integration.ShopCatalogue, Beyond");
        Type tDefs = Type.GetType("Beyond.Core.Pov6SupplyDefinitions, Beyond.Core");
        Ok(tCat != null && tDefs != null, "Beyond.dll und Beyond.Core.dll geladen");
        if (tCat == null || tDefs == null) return 1;
        var offers = (IList)null;
        try { offers = (IList)tCat.GetField("Offers", S).GetValue(null); }
        catch (Exception e) { Console.WriteLine("    ShopCatalogue laesst sich offline nicht aufbauen: " + (e.InnerException ?? e).Message); }
        if (offers == null) { Console.WriteLine("ABBRUCH (offline nicht pruefbar)"); return 2; }
        int before = offers.Count;
        var failed = new List<string>();
        var harmony = new Harmony("test.beyond");
        string state = (string)p.GetMethod("InitBeyond", S).Invoke(null, new object[] { harmony, failed });
        Console.WriteLine("    InitBeyond: " + state + (failed.Count > 0 ? " | " + string.Join("; ", failed.ToArray()) : ""));
        Ok(failed.Count == 0 && state.StartsWith("Beyond 0."), "Einbau ohne Fehler (" + state + ")");

        offers = (IList)tCat.GetField("Offers", S).GetValue(null);
        object eff = null, aura = null; int ie = -1, ia = -1;
        for (int i = 0; i < offers.Count; i++)
        {
            string pf = (string)Prop(offers[i], "Prefab");
            if (pf == "PT_GemUncutEffect") { eff = offers[i]; ie = i; }
            if (pf == "PT_GemUncutAura") { aura = offers[i]; ia = i; }
        }
        Ok(offers.Count == before + 1 && eff != null && aura != null && ia == ie + 1, "Offers: " + before + " -> " + offers.Count + ", Uncut Aura Gem direkt hinter dem Uncut Effect Gem");
        if (aura == null) return 1;
        Ok((int)Prop(aura, "PriceIndex") == (int)Prop(eff, "PriceIndex") && Prop(aura, "Category").Equals(Prop(eff, "Category")) &&
           (int)Prop(aura, "Quantity") == (int)Prop(eff, "Quantity") && (int)Prop(aura, "Tab") == (int)Prop(eff, "Tab"),
           "gleicher Preis-Index (" + Prop(aura, "PriceIndex") + "), Kategorie " + Prop(aura, "Category") + ", Menge, Tab wie der Uncut Effect Gem");
        Ok((string)Prop(aura, "DisplayName") == "Uncut Aura Gem" && (string)Prop(aura, "StockId") != (string)Prop(eff, "StockId"),
           "Name '" + Prop(aura, "DisplayName") + "', eigene Lager-Id '" + Prop(aura, "StockId") + "', Anfrage '" + Prop(aura, "Request") + "'");
        object ext = tCat.GetField("ExtendedOffers", S).GetValue(null);
        bool inExt = false;
        foreach (object o in (IEnumerable)ext) if ((string)Prop(o, "Prefab") == "PT_GemUncutAura") inExt = true;
        Ok(!inExt, "ExtendedOffers unveraendert (Preis-Schnappschuss passt weiter)");
        MethodInfo forRequest = tCat.GetMethod("ForRequest", S);
        Ok((string)Prop(aura, "Request") != (string)Prop(eff, "Request") && ReferenceEquals(forRequest.Invoke(null, new object[] { Prop(aura, "Request") }), aura) &&
           ReferenceEquals(forRequest.Invoke(null, new object[] { Prop(eff, "Request") }), eff), "eigene Kauf-Kennung: " + Prop(aura, "Request") + " liefert den Aura-, " + Prop(eff, "Request") + " weiter den Effect-Gem");
        MethodInfo forPrefab = tCat.GetMethod("ForPrefab", S);
        Ok(forPrefab != null && ReferenceEquals(forPrefab.Invoke(null, new object[] { "PT_GemUncutAura", null }), aura), "ShopCatalogue.ForPrefab findet das Angebot (Kauf-Pruefung des Servers)");
        MethodInfo cat = tDefs.GetMethod("CategoryForPrefab", S), floor = tDefs.GetMethod("SupplyProgressionFloor", S);
        Ok((string)cat.Invoke(null, new object[] { "PT_GemUncutAura" }) == "uncut_gems", "Kategorie: uncut_gems");
        int fA = (int)floor.Invoke(null, new object[] { "PT_GemUncutAura" }), fE = (int)floor.Invoke(null, new object[] { "PT_GemUncutEffect" });
        Ok(fA == fE, "Freischaltung (SupplyProgressionFloor) wie Uncut Effect Gem: " + fA + " = " + fE);

        var sw = (ConfigEntry<bool>)p.GetField("cfgBeyondAura", S).GetValue(null);
        sw.Value = false;
        offers = (IList)tCat.GetField("Offers", S).GetValue(null);
        bool gone = true;
        foreach (object o in offers) if ((string)Prop(o, "Prefab") == "PT_GemUncutAura") gone = false;
        Ok(gone && offers.Count == before && (string)cat.Invoke(null, new object[] { "PT_GemUncutAura" }) == "", "Schalter aus (z. B. vom Server): Angebot wieder weg, Kategorie leer");
        sw.Value = true;
        offers = (IList)tCat.GetField("Offers", S).GetValue(null);
        Ok(offers.Count == before + 1, "Schalter wieder an: Angebot zurueck (" + offers.Count + ")");
        harmony.UnpatchSelf();

        Console.WriteLine(bad == 0 ? "ALLES OK (" + cases + " Faelle)" : "FEHLER: " + bad + " von " + cases);
        return bad;
    }

    static object Prop(object o, string name) { return o.GetType().GetProperty(name, I).GetValue(o, null); }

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

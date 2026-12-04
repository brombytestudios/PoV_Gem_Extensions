// Offline-Pruefung von StaticFieldReaders.Find (PoVGemLevels 1.2.2) gegen PoV und die Client-Mods. Startet nichts vom Spiel.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

static class ReaderTest
{
    static readonly List<string> dirs = new List<string>();

    static int Main(string[] args)
    {
        string plugin = args[0], pov = args[1];
        for (int i = 2; i < args.Length; i++) dirs.Add(args[i]);
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;

        Assembly povAsm = Assembly.LoadFrom(pov);
        int loaded = 0;
        // Client-Mods, die PoV referenzieren (nur laden, nichts ausfuehren)
        foreach (string d in dirs)
            if (d.IndexOf("BepInEx\\plugins", StringComparison.OrdinalIgnoreCase) >= 0)
                foreach (string f in Directory.GetFiles(d, "*.dll", SearchOption.AllDirectories))
                {
                    if (f.IndexOf("Senfdeckel", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    if (Path.GetFileName(f).Equals(Path.GetFileName(pov), StringComparison.OrdinalIgnoreCase)) continue;
                    try
                    {
                        AssemblyName n = AssemblyName.GetAssemblyName(f);
                        bool refs = false;
                        Assembly a = Assembly.LoadFrom(f);
                        foreach (AssemblyName r in a.GetReferencedAssemblies()) if (r.Name == povAsm.GetName().Name) refs = true;
                        if (refs) { loaded++; Console.WriteLine("  Mod mit PoV-Referenz: " + n.Name); }
                    }
                    catch (Exception) { }
                }

        Assembly pl = Assembly.LoadFrom(plugin);
        Type finder = pl.GetType("Senfdeckel.PoVGemLevels.StaticFieldReaders", true);
        FieldInfo all = povAsm.GetType("PassiveTree.Gems.GemCatalog", true).GetField("All", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        Console.WriteLine("Feld: " + all.DeclaringType.FullName + "." + all.Name + " initonly=" + all.IsInitOnly + " Typ=" + all.FieldType.Name);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var found = (List<MethodBase>)finder.GetMethod("Find").Invoke(null, new object[] { all, pl });
        sw.Stop();
        Console.WriteLine("Leser: " + found.Count + " in " + sw.ElapsedMilliseconds + " ms");
        foreach (MethodBase m in found)
            Console.WriteLine("  " + m.DeclaringType.Assembly.GetName().Name + " : " + m.DeclaringType.FullName + "." + m.Name);
        return 0;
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
